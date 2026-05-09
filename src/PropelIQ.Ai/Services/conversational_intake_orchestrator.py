from __future__ import annotations

from dataclasses import dataclass
from pathlib import Path
from typing import Protocol

import yaml
from pydantic import ValidationError

from Schemas.inference_audit_event_schema import InferenceAuditEvent
from Schemas.intake_extraction_schema import (
    ConversationalIntakeResponse,
    IntakeExtractionResult,
    IntakeItemCandidate,
)
from Services.audit_logger import AuditLogger
from Services.ollama_chat_client import (
    CircuitBreakerConfig,
    OllamaChatClient,
    OllamaClientError,
    OllamaTimeoutError,
    OllamaUnavailableError,
)


class ChatClient(Protocol):
    async def chat_structured(self, messages: list[dict[str, str]], schema: dict) -> tuple[dict, int]:
        pass


@dataclass(slots=True)
class Guardrails:
    model_name: str
    model_version: str
    base_url: str
    token_budget: int
    chunk_token_size: int
    timeout_seconds: int
    minimum_confidence: float
    timeout_message: str
    unavailable_message: str
    rephrase_message: str
    manual_form_cta: str
    redact_patterns: list[str]
    failure_threshold: int
    window_seconds: int
    open_seconds: int


class ConversationalIntakeOrchestrator:
    def __init__(
        self,
        guardrails: Guardrails,
        prompt_template: str,
        audit_logger: AuditLogger,
        chat_client: ChatClient | None = None,
    ) -> None:
        self._guardrails = guardrails
        self._prompt_template = prompt_template
        self._audit_logger = audit_logger
        self._chat_client = chat_client or OllamaChatClient(
            base_url=guardrails.base_url,
            model_name=guardrails.model_name,
            timeout_seconds=guardrails.timeout_seconds,
            breaker_config=CircuitBreakerConfig(
                failure_threshold=guardrails.failure_threshold,
                window_seconds=guardrails.window_seconds,
                open_seconds=guardrails.open_seconds,
            ),
        )

    @staticmethod
    def from_disk(base_path: Path) -> "ConversationalIntakeOrchestrator":
        guardrails_path = base_path / "Configuration" / "intake_guardrails.yaml"
        prompt_path = base_path / "Prompts" / "conversational_intake_extraction.md"
        audit_guardrails_path = base_path / "Configuration" / "inference_audit_guardrails.yaml"

        config = yaml.safe_load(guardrails_path.read_text(encoding="utf-8"))
        audit_config = yaml.safe_load(audit_guardrails_path.read_text(encoding="utf-8")) if audit_guardrails_path.exists() else {}
        prompt_template = prompt_path.read_text(encoding="utf-8")

        audit_settings = audit_config.get("audit", {})
        publisher_settings = audit_config.get("publisher", {})
        model_settings = audit_config.get("model", {})

        guardrails = Guardrails(
            model_name=config["model"]["name"],
            model_version=str(config["model"].get("version") or model_settings.get("version") or "pinned"),
            base_url=config["model"]["base_url"],
            token_budget=int(config["limits"]["token_budget"]),
            chunk_token_size=int(config["limits"]["chunk_token_size"]),
            timeout_seconds=int(config["limits"]["timeout_seconds"]),
            minimum_confidence=float(config["confidence"]["minimum_threshold"]),
            timeout_message=config["fallback"]["timeout_message"],
            unavailable_message=config["fallback"]["unavailable_message"],
            rephrase_message=config["fallback"]["rephrase_message"],
            manual_form_cta=config["fallback"]["manual_form_cta"],
            redact_patterns=list(config["audit"]["redact_patterns"]),
            failure_threshold=int(config["circuit_breaker"]["failure_threshold"]),
            window_seconds=int(config["circuit_breaker"]["window_seconds"]),
            open_seconds=int(config["circuit_breaker"]["open_seconds"]),
        )

        return ConversationalIntakeOrchestrator(
            guardrails=guardrails,
            prompt_template=prompt_template,
            audit_logger=AuditLogger(
                redact_patterns=guardrails.redact_patterns,
                phi_fields=list(audit_settings.get("phi_fields", [])),
                logger_name=str(publisher_settings.get("logger_name", "propeliq.ai.audit")),
                sink_endpoint=str(publisher_settings.get("sink_endpoint", "")).strip() or None,
                sink_timeout_seconds=int(publisher_settings.get("sink_timeout_seconds", 2)),
            ),
        )

    def _estimate_tokens(self, text: str) -> int:
        # Keep estimation intentionally simple and deterministic for chunk planning.
        words = text.split()
        return max(1, int(len(words) * 1.3))

    def _chunk_messages(self, messages: list[str]) -> list[str]:
        chunks: list[str] = []
        current: list[str] = []
        current_tokens = 0

        for message in messages:
            estimated = self._estimate_tokens(message)
            if estimated > self._guardrails.token_budget:
                words = message.split()
                stride = max(1, int(self._guardrails.chunk_token_size / 2))
                for start in range(0, len(words), stride):
                    chunk_words = words[start : start + stride]
                    chunk_text = " ".join(chunk_words)
                    chunks.append(chunk_text)
                continue

            if current_tokens + estimated > self._guardrails.chunk_token_size and current:
                chunks.append("\n".join(current))
                current = [message]
                current_tokens = estimated
            else:
                current.append(message)
                current_tokens += estimated

        if current:
            chunks.append("\n".join(current))

        return chunks or [""]

    def _confidence_summary(self, extraction: IntakeExtractionResult) -> dict[str, float]:
        flattened = (
            extraction.symptoms
            + extraction.medications
            + extraction.allergies
            + extraction.history
        )
        if not flattened:
            return {"min": 0.0, "max": 0.0, "avg": 0.0}

        values = [item.confidence for item in flattened]
        return {
            "min": min(values),
            "max": max(values),
            "avg": round(sum(values) / len(values), 4),
        }

    def _dedupe_items(self, items: list[IntakeItemCandidate]) -> list[IntakeItemCandidate]:
        bucket: dict[str, IntakeItemCandidate] = {}
        for item in items:
            key = item.value.lower().strip()
            existing = bucket.get(key)
            if existing is None or item.confidence > existing.confidence:
                bucket[key] = item
        return list(bucket.values())

    async def extract(self, appointment_id: str, conversation_id: str, patient_messages: list[str]) -> ConversationalIntakeResponse:
        chunks = self._chunk_messages(patient_messages)
        merged = IntakeExtractionResult()
        token_usage = 0
        low_confidence_dropped = 0
        schema_failures = 0

        for chunk in chunks:
            messages = [
                {"role": "system", "content": self._prompt_template},
                {
                    "role": "user",
                    "content": (
                        "Extract intake candidates from this patient text. "
                        "Return strict JSON only.\n\n"
                        f"Conversation chunk:\n{chunk}"
                    ),
                },
            ]

            schema = IntakeExtractionResult.model_json_schema()

            try:
                raw, prompt_tokens = await self._chat_client.chat_structured(messages, schema)
                token_usage += prompt_tokens
                candidate = IntakeExtractionResult.model_validate(raw)
            except ValidationError:
                schema_failures += 1
                self._audit_logger.log_schema_failure_debug(
                    model_name=self._guardrails.model_name,
                    model_version=self._guardrails.model_version,
                    correlation_id=conversation_id,
                    patient_reference=appointment_id,
                    redacted_output_representation=raw if "raw" in locals() else None,
                    metadata={
                        "appointment_id": appointment_id,
                        "conversation_id": conversation_id,
                        "reason": "Schema-invalid model output discarded",
                    },
                )
                continue
            except OllamaTimeoutError:
                return ConversationalIntakeResponse(
                    status="timeout",
                    suggestions=IntakeExtractionResult(),
                    manual_form_cta=self._guardrails.manual_form_cta,
                    message=self._guardrails.timeout_message,
                    token_usage=token_usage,
                    chunks_processed=0,
                    validation_passed=False,
                    low_confidence_items_dropped=0,
                )
            except OllamaUnavailableError:
                return ConversationalIntakeResponse(
                    status="ai_unavailable",
                    suggestions=IntakeExtractionResult(),
                    manual_form_cta=self._guardrails.manual_form_cta,
                    message=self._guardrails.unavailable_message,
                    token_usage=token_usage,
                    chunks_processed=0,
                    validation_passed=False,
                    low_confidence_items_dropped=0,
                )
            except OllamaClientError:
                return ConversationalIntakeResponse(
                    status="manual_fallback",
                    suggestions=IntakeExtractionResult(),
                    manual_form_cta=self._guardrails.manual_form_cta,
                    message=self._guardrails.unavailable_message,
                    token_usage=token_usage,
                    chunks_processed=0,
                    validation_passed=False,
                    low_confidence_items_dropped=0,
                )

            def keep_confident(items: list[IntakeItemCandidate]) -> list[IntakeItemCandidate]:
                nonlocal low_confidence_dropped
                kept: list[IntakeItemCandidate] = []
                for item in items:
                    if item.confidence >= self._guardrails.minimum_confidence:
                        kept.append(item)
                    else:
                        low_confidence_dropped += 1
                return kept

            merged.symptoms.extend(keep_confident(candidate.symptoms))
            merged.medications.extend(keep_confident(candidate.medications))
            merged.allergies.extend(keep_confident(candidate.allergies))
            merged.history.extend(keep_confident(candidate.history))

        merged.symptoms = self._dedupe_items(merged.symptoms)
        merged.medications = self._dedupe_items(merged.medications)
        merged.allergies = self._dedupe_items(merged.allergies)
        merged.history = self._dedupe_items(merged.history)

        has_suggestions = any(
            [merged.symptoms, merged.medications, merged.allergies, merged.history]
        )

        if token_usage > self._guardrails.token_budget:
            self._audit_logger.log_error(
                event_name="ai.inference.token_budget_exceeded",
                message="Merged execution token usage exceeded configured budget",
                metadata={
                    "appointment_id": appointment_id,
                    "conversation_id": conversation_id,
                    "token_usage": token_usage,
                    "budget": self._guardrails.token_budget,
                },
            )

        self._audit_logger.log_inference_event(
            InferenceAuditEvent(
                event_name="ai.inference.completed",
                model_name=self._guardrails.model_name,
                model_version=self._guardrails.model_version,
                schema_validation_result="pass" if schema_failures == 0 else "fail",
                token_counts={
                    "input_tokens": token_usage,
                    "output_tokens": 0,
                    "total_tokens": token_usage,
                },
                field_mappings={
                    "symptoms": len(merged.symptoms),
                    "medications": len(merged.medications),
                    "allergies": len(merged.allergies),
                    "history": len(merged.history),
                },
                confidence_scores=self._confidence_summary(merged),
                redacted_prompt_representation="\n".join(patient_messages)[:500],
                redacted_output_representation=merged.model_dump(),
                correlation_id=conversation_id,
                patient_reference=appointment_id,
                metadata={
                    "appointment_id": appointment_id,
                    "conversation_id": conversation_id,
                    "chunks_processed": len(chunks),
                    "schema_failures": schema_failures,
                    "low_confidence_items_dropped": low_confidence_dropped,
                },
            )
        )

        if not has_suggestions:
            return ConversationalIntakeResponse(
                status="needs_rephrase",
                suggestions=IntakeExtractionResult(),
                manual_form_cta=self._guardrails.manual_form_cta,
                message=self._guardrails.rephrase_message,
                token_usage=token_usage,
                chunks_processed=len(chunks),
                validation_passed=schema_failures == 0,
                low_confidence_items_dropped=low_confidence_dropped,
            )

        return ConversationalIntakeResponse(
            status="ok",
            suggestions=merged,
            manual_form_cta=self._guardrails.manual_form_cta,
            message="Extraction candidates ready for patient confirmation.",
            token_usage=token_usage,
            chunks_processed=len(chunks),
            validation_passed=schema_failures == 0,
            low_confidence_items_dropped=low_confidence_dropped,
        )
