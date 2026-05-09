from __future__ import annotations

import re
from dataclasses import dataclass
from pathlib import Path
from time import perf_counter

import yaml
from pydantic import ValidationError

from Schemas.inference_audit_event_schema import InferenceAuditEvent
from Schemas.medical_code_suggestion_schema import (
    ClinicalCodeCandidate,
    ClinicalCodeSuggestionRequest,
    ClinicalCodeSuggestionResponse,
    MedicalCodeSuggestionItem,
)
from Services.audit_logger import AuditLogger


@dataclass(slots=True)
class ClinicalCodeClassifierGuardrails:
    token_budget: int
    low_confidence_threshold: float
    minimum_confidence_threshold: float
    model_name: str
    model_version: str
    max_candidates: int
    retry_safe_message: str
    manual_review_message: str


class ClinicalCodeClassifierService:
    ICD10_RULES: tuple[tuple[re.Pattern[str], str, str, float], ...] = (
        (re.compile(r"\\bhypertension|high blood pressure\\b", re.IGNORECASE), "I10", "Essential (primary) hypertension", 0.91),
        (re.compile(r"\\bdiabetes\\b", re.IGNORECASE), "E11.9", "Type 2 diabetes mellitus without complications", 0.88),
        (re.compile(r"\\basthma\\b", re.IGNORECASE), "J45.909", "Unspecified asthma, uncomplicated", 0.84),
        (re.compile(r"\\bchest pain\\b", re.IGNORECASE), "R07.9", "Chest pain, unspecified", 0.73),
        (re.compile(r"\\brule ?out\\b", re.IGNORECASE), "Z03.89", "Encounter for observation for other suspected diseases and conditions ruled out", 0.46),
    )
    CPT_RULES: tuple[tuple[re.Pattern[str], str, str, float], ...] = (
        (re.compile(r"\\bconsultation|office visit\\b", re.IGNORECASE), "99213", "Office or other outpatient visit for established patient", 0.86),
        (re.compile(r"\\bblood pressure check\\b", re.IGNORECASE), "93784", "Ambulatory blood pressure monitoring", 0.74),
        (re.compile(r"\\bimmunization|vaccin", re.IGNORECASE), "90471", "Immunization administration", 0.79),
        (re.compile(r"\\belectrocardiogram|ekg|ecg\\b", re.IGNORECASE), "93000", "Electrocardiogram with interpretation and report", 0.82),
        (re.compile(r"\\bprocedure planned\\b", re.IGNORECASE), "99499", "Unlisted evaluation and management service", 0.45),
    )

    def __init__(
        self,
        guardrails: ClinicalCodeClassifierGuardrails,
        prompt_template: str,
        audit_logger: AuditLogger,
    ) -> None:
        self._guardrails = guardrails
        self._prompt_template = prompt_template
        self._audit_logger = audit_logger

    @staticmethod
    def from_disk(base_path: Path) -> "ClinicalCodeClassifierService":
        guardrails_path = base_path / "Configuration" / "clinical_code_classifier_guardrails.yaml"
        prompt_path = base_path / "Prompts" / "clinical_code_suggestion_prompt.md"
        audit_guardrails_path = base_path / "Configuration" / "inference_audit_guardrails.yaml"

        config = yaml.safe_load(guardrails_path.read_text(encoding="utf-8"))
        prompt_template = prompt_path.read_text(encoding="utf-8")
        audit_config = yaml.safe_load(audit_guardrails_path.read_text(encoding="utf-8")) if audit_guardrails_path.exists() else {}
        audit_settings = audit_config.get("audit", {})
        publisher_settings = audit_config.get("publisher", {})
        model_settings = audit_config.get("model", {})

        guardrails = ClinicalCodeClassifierGuardrails(
            token_budget=int(config["limits"]["token_budget"]),
            low_confidence_threshold=float(config["confidence"]["low_confidence_threshold"]),
            minimum_confidence_threshold=float(config["confidence"]["minimum_confidence_threshold"]),
            model_name=str(config["classifier"].get("model_name") or model_settings.get("name") or "clinical-bert-local"),
            model_version=str(config["classifier"].get("model_version") or model_settings.get("version") or "pinned"),
            max_candidates=int(config["classifier"].get("max_candidates", 500)),
            retry_safe_message=str(config["fallback"]["retry_safe_message"]),
            manual_review_message=str(config["fallback"]["manual_review_message"]),
        )

        return ClinicalCodeClassifierService(
            guardrails=guardrails,
            prompt_template=prompt_template,
            audit_logger=AuditLogger(
                redact_patterns=list(config["audit"]["redact_patterns"]),
                phi_fields=list(audit_settings.get("phi_fields", [])),
                logger_name=str(publisher_settings.get("logger_name", "propeliq.ai.audit")),
                sink_endpoint=str(publisher_settings.get("sink_endpoint", "")).strip() or None,
                sink_timeout_seconds=int(publisher_settings.get("sink_timeout_seconds", 2)),
            ),
        )

    def _estimate_tokens(self, text: str) -> int:
        words = text.split()
        return max(1, int(len(words) * 1.3))

    def _bounded_candidates(self, candidates: list[ClinicalCodeCandidate]) -> tuple[list[ClinicalCodeCandidate], int]:
        bounded: list[ClinicalCodeCandidate] = []
        remaining = self._guardrails.token_budget
        total_tokens = 0

        for candidate in candidates[: self._guardrails.max_candidates]:
            context = f"{candidate.field_name} {candidate.field_value} {candidate.extracted_text_snippet}"
            estimate = self._estimate_tokens(context)
            if remaining <= 0:
                break
            if estimate > remaining:
                break

            bounded.append(candidate)
            remaining -= estimate
            total_tokens += estimate

        return bounded, total_tokens

    @staticmethod
    def _code_type_for(candidate: ClinicalCodeCandidate) -> str:
        return "ICD10" if candidate.category == "Diagnosis" else "CPT"

    def _classify(self, candidate: ClinicalCodeCandidate) -> tuple[str, str, float] | None:
        value = candidate.field_value
        rules = self.ICD10_RULES if candidate.category == "Diagnosis" else self.CPT_RULES

        for pattern, code, description, confidence in rules:
            if pattern.search(value):
                return code, description, confidence

        return None

    async def generate(self, request: ClinicalCodeSuggestionRequest) -> ClinicalCodeSuggestionResponse:
        started_at = perf_counter()
        processing_run_id = request.processing_run_id or request.request_id
        discarded_schema_invalid = 0
        discarded_below_threshold = 0

        try:
            bounded_candidates, token_usage = self._bounded_candidates(request.candidates)
            if token_usage >= self._guardrails.token_budget:
                self._audit_logger.log_error(
                    event_name="ai.code_classifier.token_budget_applied",
                    message="Code classifier candidates truncated to token budget.",
                    metadata={
                        "request_id": request.request_id,
                        "patient_id": request.patient_id,
                        "token_budget": self._guardrails.token_budget,
                    },
                )

            raw_items: list[dict[str, object]] = []
            for candidate in bounded_candidates:
                classified = self._classify(candidate)
                if classified is None:
                    continue

                code_value, code_description, confidence = classified
                if confidence < self._guardrails.minimum_confidence_threshold:
                    discarded_below_threshold += 1
                    continue

                raw_items.append(
                    {
                        "code_type": self._code_type_for(candidate),
                        "code_value": code_value,
                        "code_description": code_description,
                        "confidence_score": confidence,
                        "source_document_id": candidate.source_document_id,
                        "extracted_text_snippet": candidate.extracted_text_snippet,
                        "low_confidence_review_required": confidence < self._guardrails.low_confidence_threshold,
                        "data_point_id": candidate.data_point_id,
                    }
                )

            validated_items: list[MedicalCodeSuggestionItem] = []
            for raw_item in raw_items:
                try:
                    validated_items.append(MedicalCodeSuggestionItem.model_validate(raw_item))
                except ValidationError:
                    discarded_schema_invalid += 1
                    self._audit_logger.log_code_suggestion_schema_failure(
                        model_name=self._guardrails.model_name,
                        model_version=self._guardrails.model_version,
                        request_id=request.request_id,
                        patient_id=request.patient_id,
                        raw_output=raw_item,
                        metadata={
                            "request_id": request.request_id,
                            "processing_run_id": processing_run_id,
                        },
                    )

            deduped: dict[tuple[str, str], MedicalCodeSuggestionItem] = {}
            deduplicated_count = 0
            for item in validated_items:
                key = (item.code_type, item.code_value)
                existing = deduped.get(key)
                if existing is None or item.confidence_score > existing.confidence_score:
                    if existing is not None:
                        deduplicated_count += 1
                    deduped[key] = item
                else:
                    deduplicated_count += 1

            suggestions = list(deduped.values())
            status = "completed" if suggestions else "manual_review_required"
            code = "CODE_SUGGESTIONS_COMPLETED" if suggestions else "CODE_SUGGESTIONS_EMPTY"
            message = (
                "Code suggestions generated successfully."
                if suggestions
                else self._guardrails.manual_review_message
            )

            response = ClinicalCodeSuggestionResponse(
                status=status,
                code=code,
                message=message,
                patient_id=request.patient_id,
                request_id=request.request_id,
                processing_run_id=processing_run_id,
                validation_passed=True,
                fallback_applied=False,
                token_usage=token_usage,
                low_confidence_threshold=self._guardrails.low_confidence_threshold,
                minimum_confidence_threshold=self._guardrails.minimum_confidence_threshold,
                discarded_schema_invalid_count=discarded_schema_invalid,
                discarded_below_threshold_count=discarded_below_threshold,
                deduplicated_count=deduplicated_count,
                suggestions=suggestions,
            )

            latency_ms = round((perf_counter() - started_at) * 1000, 2)
            self._audit_logger.log_inference_event(
                InferenceAuditEvent(
                    event_name="ai.code_classifier.completed",
                    model_name=self._guardrails.model_name,
                    model_version=self._guardrails.model_version,
                    schema_validation_result="pass",
                    token_counts={
                        "input_tokens": token_usage,
                        "output_tokens": 0,
                        "total_tokens": token_usage,
                    },
                    field_mappings={
                        "candidate_count": len(bounded_candidates),
                        "suggestion_count": len(response.suggestions),
                        "discarded_schema_invalid": discarded_schema_invalid,
                        "discarded_below_threshold": discarded_below_threshold,
                        "deduplicated_count": deduplicated_count,
                    },
                    confidence_scores={
                        "max": max((item.confidence_score for item in response.suggestions), default=0.0),
                        "min": min((item.confidence_score for item in response.suggestions), default=0.0),
                        "avg": round(
                            sum(item.confidence_score for item in response.suggestions) / max(1, len(response.suggestions)),
                            4,
                        ),
                    },
                    redacted_prompt_representation=self._prompt_template[:240],
                    redacted_output_representation={
                        "status": response.status,
                        "code": response.code,
                        "suggestion_count": len(response.suggestions),
                    },
                    correlation_id=request.request_id,
                    patient_reference=request.patient_id,
                    metadata={
                        "request_id": request.request_id,
                        "processing_run_id": processing_run_id,
                        "classifier_stage_latency_ms": latency_ms,
                    },
                )
            )

            return response
        except Exception as exc:  # noqa: BLE001
            latency_ms = round((perf_counter() - started_at) * 1000, 2)
            self._audit_logger.log_error(
                event_name="ai.code_classifier.failed",
                message="Code suggestion generation failed",
                metadata={
                    "request_id": request.request_id,
                    "patient_id": request.patient_id,
                    "reason": str(exc),
                    "classifier_stage_latency_ms": latency_ms,
                },
            )
            return ClinicalCodeSuggestionResponse(
                status="retry_safe_failure",
                code="CODE_CLASSIFIER_RETRY_SAFE_FAILURE",
                message=self._guardrails.retry_safe_message,
                patient_id=request.patient_id,
                request_id=request.request_id,
                processing_run_id=processing_run_id,
                validation_passed=False,
                fallback_applied=True,
                token_usage=0,
                low_confidence_threshold=self._guardrails.low_confidence_threshold,
                minimum_confidence_threshold=self._guardrails.minimum_confidence_threshold,
                discarded_schema_invalid_count=0,
                discarded_below_threshold_count=0,
                deduplicated_count=0,
                suggestions=[],
            )
