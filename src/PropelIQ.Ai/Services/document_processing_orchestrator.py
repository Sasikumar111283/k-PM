from __future__ import annotations

import base64
import hashlib
import time
from dataclasses import dataclass
from pathlib import Path
from typing import Protocol

import yaml
from pydantic import ValidationError

from Schemas.inference_audit_event_schema import InferenceAuditEvent
from Schemas.document_extraction_schema import (
    ClinicalDataPointCandidate,
    ClinicalDocumentProcessingRequest,
    ClinicalDocumentProcessingResponse,
    ClinicalNlpExtractionPayload,
)
from Services.audit_logger import AuditLogger
from Services.clinical_document_pipeline import build_processing_run_context
from Services.clinical_nlp_mapper import ClinicalNlpConfig, ClinicalNlpMapper
from Services.tesseract_ocr_service import OcrConfig, OcrExtractionError, TesseractOcrService
from Services.tika_text_extractor import TikaExtractionError, TikaExtractorConfig, TikaTextExtractor


class TextExtractor(Protocol):
    def extract_text(self, pdf_bytes: bytes) -> str:
        pass


class NlpMapper(Protocol):
    def map(self, text: str) -> dict[str, list[dict[str, object]]]:
        pass


@dataclass(slots=True)
class DocumentProcessingGuardrails:
    token_budget: int
    minimum_confidence: float
    min_source_text_chars: int
    manual_review_message: str
    retry_safe_message: str
    model_name: str
    model_version: str


class DocumentProcessingOrchestrator:
    def __init__(
        self,
        guardrails: DocumentProcessingGuardrails,
        prompt_template: str,
        audit_logger: AuditLogger,
        tika_extractor: TextExtractor,
        ocr_service: TextExtractor,
        nlp_mapper: NlpMapper,
    ) -> None:
        self._guardrails = guardrails
        self._prompt_template = prompt_template
        self._audit_logger = audit_logger
        self._tika_extractor = tika_extractor
        self._ocr_service = ocr_service
        self._nlp_mapper = nlp_mapper

    @staticmethod
    def from_disk(base_path: Path) -> "DocumentProcessingOrchestrator":
        guardrails_path = base_path / "Configuration" / "document_processing_guardrails.yaml"
        prompt_path = base_path / "Prompts" / "clinical_document_extraction.md"
        audit_guardrails_path = base_path / "Configuration" / "inference_audit_guardrails.yaml"

        config = yaml.safe_load(guardrails_path.read_text(encoding="utf-8"))
        audit_config = yaml.safe_load(audit_guardrails_path.read_text(encoding="utf-8")) if audit_guardrails_path.exists() else {}
        prompt_template = prompt_path.read_text(encoding="utf-8")

        audit_settings = audit_config.get("audit", {})
        publisher_settings = audit_config.get("publisher", {})
        model_settings = audit_config.get("model", {})

        guardrails = DocumentProcessingGuardrails(
            token_budget=int(config["limits"]["token_budget"]),
            minimum_confidence=float(config["confidence"]["minimum_threshold"]),
            min_source_text_chars=int(config["limits"]["min_source_text_chars"]),
            manual_review_message=config["fallback"]["manual_review_message"],
            retry_safe_message=config["fallback"]["retry_safe_message"],
            model_name=config["nlp"]["model_name"],
            model_version=str(config["nlp"].get("model_version") or model_settings.get("version") or "pinned"),
        )

        tika_extractor = TikaTextExtractor(
            TikaExtractorConfig(
                server_endpoint=config["tika"]["server_endpoint"],
                timeout_seconds=int(config["tika"]["timeout_seconds"]),
                min_usable_text_length=int(config["limits"]["min_source_text_chars"]),
            )
        )
        ocr_service = TesseractOcrService(
            OcrConfig(
                max_pages=int(config["ocr"]["max_pages"]),
                timeout_seconds=int(config["ocr"]["timeout_seconds"]),
                min_usable_text_length=int(config["limits"]["min_source_text_chars"]),
            )
        )
        nlp_mapper = ClinicalNlpMapper(
            config=ClinicalNlpConfig(
                model_name=config["nlp"]["model_name"],
                max_items_per_category=int(config["nlp"]["max_items_per_category"]),
            ),
            prompt_template=prompt_template,
        )

        return DocumentProcessingOrchestrator(
            guardrails=guardrails,
            prompt_template=prompt_template,
            audit_logger=AuditLogger(
                redact_patterns=list(config["audit"]["redact_patterns"]),
                phi_fields=list(audit_settings.get("phi_fields", [])),
                logger_name=str(publisher_settings.get("logger_name", "propeliq.ai.audit")),
                sink_endpoint=str(publisher_settings.get("sink_endpoint", "")).strip() or None,
                sink_timeout_seconds=int(publisher_settings.get("sink_timeout_seconds", 2)),
            ),
            tika_extractor=tika_extractor,
            ocr_service=ocr_service,
            nlp_mapper=nlp_mapper,
        )

    def _estimate_tokens(self, text: str) -> int:
        words = text.split()
        return max(1, int(len(words) * 1.3))

    def _truncate_to_budget(self, text: str) -> tuple[str, int]:
        estimated = self._estimate_tokens(text)
        if estimated <= self._guardrails.token_budget:
            return (text, estimated)

        max_words = max(1, int(self._guardrails.token_budget / 1.3))
        truncated = " ".join(text.split()[:max_words])
        return (truncated, self._guardrails.token_budget)

    def _response(
        self,
        *,
        status: str,
        code: str,
        message: str,
        processing_status: str,
        extraction_method: str,
        fallback_applied: bool,
        validation_passed: bool,
        manual_review_required: bool,
        fields: list[ClinicalDataPointCandidate],
        token_usage: int,
        dropped_low_confidence: int,
        schema_errors: int,
        processing_time_ms: int,
    ) -> ClinicalDocumentProcessingResponse:
        return ClinicalDocumentProcessingResponse(
            status=status,
            code=code,
            message=message,
            processing_status=processing_status,
            extraction_method=extraction_method,
            fallback_applied=fallback_applied,
            validation_passed=validation_passed,
            manual_review_required=manual_review_required,
            fields=fields,
            token_usage=token_usage,
            dropped_low_confidence=dropped_low_confidence,
            schema_errors=schema_errors,
            processing_time_ms=max(0, processing_time_ms),
        )

    async def process(
        self,
        request: ClinicalDocumentProcessingRequest,
    ) -> ClinicalDocumentProcessingResponse:
        started = time.perf_counter()
        schema_errors = 0
        dropped_low_confidence = 0
        extraction_method = "none"
        fallback_applied = False

        document_bytes = base64.b64decode(request.document_base64)

        text = ""
        tika_error: TikaExtractionError | None = None
        ocr_error: OcrExtractionError | None = None

        try:
            text = self._tika_extractor.extract_text(document_bytes)
            if text:
                extraction_method = "tika"
        except TikaExtractionError as exc:
            tika_error = exc

        if not text:
            fallback_applied = True
            try:
                text = self._ocr_service.extract_text(document_bytes)
                if text:
                    extraction_method = "ocr"
            except OcrExtractionError as exc:
                ocr_error = exc

        if not text:
            elapsed = int((time.perf_counter() - started) * 1000)
            if (tika_error and tika_error.retryable) or (ocr_error and ocr_error.retryable):
                self._audit_logger.log_error(
                    event_name="ai.document_processing.retry_safe_failure",
                    message="Document extraction dependencies unavailable",
                    metadata={
                        "document_id": request.document_id,
                        "patient_id": request.patient_id,
                        "tika_error": str(tika_error) if tika_error else None,
                        "ocr_error": str(ocr_error) if ocr_error else None,
                    },
                )
                return self._response(
                    status="retry_safe_failure",
                    code="EXTRACTION_RETRY_SAFE_FAILURE",
                    message=self._guardrails.retry_safe_message,
                    processing_status="Failed",
                    extraction_method="none",
                    fallback_applied=fallback_applied,
                    validation_passed=False,
                    manual_review_required=True,
                    fields=[],
                    token_usage=0,
                    dropped_low_confidence=0,
                    schema_errors=0,
                    processing_time_ms=elapsed,
                )

            return self._response(
                status="manual_review_required",
                code="EXTRACTION_TEXT_UNAVAILABLE",
                message=self._guardrails.manual_review_message,
                processing_status="Failed",
                extraction_method="none",
                fallback_applied=fallback_applied,
                validation_passed=False,
                manual_review_required=True,
                fields=[],
                token_usage=0,
                dropped_low_confidence=0,
                schema_errors=0,
                processing_time_ms=elapsed,
            )

        text, token_usage = self._truncate_to_budget(text)
        if token_usage >= self._guardrails.token_budget:
            self._audit_logger.log_error(
                event_name="ai.document_processing.token_budget_applied",
                message="Source document text truncated to token budget",
                metadata={
                    "document_id": request.document_id,
                    "patient_id": request.patient_id,
                    "token_budget": self._guardrails.token_budget,
                },
            )

        raw_output = self._nlp_mapper.map(text)

        try:
            mapped = ClinicalNlpExtractionPayload.model_validate(raw_output)
        except ValidationError:
            schema_errors += 1
            self._audit_logger.log_schema_failure_debug(
                model_name=self._guardrails.model_name,
                model_version=self._guardrails.model_version,
                correlation_id=request.request_id,
                patient_reference=request.patient_id,
                redacted_output_representation=raw_output,
                metadata={
                    "document_id": request.document_id,
                    "patient_id": request.patient_id,
                    "reason": "Schema-invalid extraction output discarded",
                },
            )
            elapsed = int((time.perf_counter() - started) * 1000)
            return self._response(
                status="manual_review_required",
                code="SCHEMA_VALIDATION_FAILED",
                message=self._guardrails.manual_review_message,
                processing_status="Failed",
                extraction_method=extraction_method,
                fallback_applied=fallback_applied,
                validation_passed=False,
                manual_review_required=True,
                fields=[],
                token_usage=token_usage,
                dropped_low_confidence=0,
                schema_errors=schema_errors,
                processing_time_ms=elapsed,
            )

        filtered_fields: list[ClinicalDataPointCandidate] = []
        for item in (
            mapped.vitals
            + mapped.medications
            + mapped.diagnoses
            + mapped.allergies
        ):
            if item.confidence < self._guardrails.minimum_confidence:
                dropped_low_confidence += 1
                continue
            filtered_fields.append(item)

        elapsed = int((time.perf_counter() - started) * 1000)

        processing_run_context = build_processing_run_context(
            request_id=request.request_id,
            document_id=request.document_id,
            patient_id=request.patient_id,
            fields=filtered_fields,
        )

        field_mappings = {
            "Vital": 0,
            "Medication": 0,
            "Diagnosis": 0,
            "Allergy": 0,
        }
        for item in filtered_fields:
            field_mappings[item.category] = field_mappings.get(item.category, 0) + 1

        self._audit_logger.log_inference_event(
            InferenceAuditEvent(
                event_name="ai.document_processing.completed",
                model_name=self._guardrails.model_name,
                model_version=self._guardrails.model_version,
                schema_validation_result="pass" if schema_errors == 0 else "fail",
                token_counts={
                    "input_tokens": token_usage,
                    "output_tokens": 0,
                    "total_tokens": token_usage,
                },
                field_mappings=field_mappings,
                confidence_scores={
                    "min": min((item.confidence for item in filtered_fields), default=0.0),
                    "max": max((item.confidence for item in filtered_fields), default=0.0),
                    "avg": round(
                        sum(item.confidence for item in filtered_fields) / max(1, len(filtered_fields)),
                        4,
                    ),
                },
                redacted_prompt_representation=(
                    f"{self._prompt_template[:240]}\n"
                    f"content_hash={hashlib.sha256(text.encode('utf-8')).hexdigest()[:16]}"
                ),
                redacted_output_representation={"fields": [item.model_dump() for item in filtered_fields]},
                correlation_id=request.request_id,
                patient_reference=request.patient_id,
                metadata={
                    "request_id": request.request_id,
                    "document_id": request.document_id,
                    "patient_id": request.patient_id,
                    "extraction_method": extraction_method,
                    "fallback_applied": fallback_applied,
                    "fields_count": len(filtered_fields),
                    "dropped_low_confidence": dropped_low_confidence,
                    "processing_time_ms": elapsed,
                    **processing_run_context,
                },
            )
        )

        if not filtered_fields:
            return self._response(
                status="manual_review_required",
                code="LOW_CONFIDENCE_OR_EMPTY",
                message=self._guardrails.manual_review_message,
                processing_status="Failed",
                extraction_method=extraction_method,
                fallback_applied=fallback_applied,
                validation_passed=True,
                manual_review_required=True,
                fields=[],
                token_usage=token_usage,
                dropped_low_confidence=dropped_low_confidence,
                schema_errors=schema_errors,
                processing_time_ms=elapsed,
            )

        return self._response(
            status="completed",
            code="DOCUMENT_EXTRACTED",
            message="Clinical fields extracted and validated.",
            processing_status="Completed",
            extraction_method=extraction_method,
            fallback_applied=fallback_applied,
            validation_passed=True,
            manual_review_required=False,
            fields=filtered_fields,
            token_usage=token_usage,
            dropped_low_confidence=dropped_low_confidence,
            schema_errors=schema_errors,
            processing_time_ms=elapsed,
        )
