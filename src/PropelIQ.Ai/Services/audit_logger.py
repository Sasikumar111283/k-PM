from __future__ import annotations

import logging
from typing import Any

from Schemas.inference_audit_event_schema import InferenceAuditEvent, SchemaFailureDebugEvent
from Services.inference_audit_publisher import InferenceAuditPublisher
from Services.inference_audit_redactor import InferenceAuditRedactor

class AuditLogger:
    def __init__(
        self,
        redact_patterns: list[str],
        phi_fields: list[str] | None = None,
        logger_name: str = "propeliq.ai.audit",
        sink_endpoint: str | None = None,
        sink_timeout_seconds: int = 2,
    ) -> None:
        self._logger = logging.getLogger(logger_name)
        self._redactor = InferenceAuditRedactor(
            redact_patterns=redact_patterns,
            phi_fields=phi_fields or [],
        )
        self._publisher = InferenceAuditPublisher(
            logger_name=logger_name,
            sink_endpoint=sink_endpoint,
            sink_timeout_seconds=sink_timeout_seconds,
        )

    def redact_text(self, raw: str) -> str:
        return self._redactor.redact_text(raw)

    def _redact_any(self, value: Any) -> Any:
        return self._redactor.redact_any(value)

    def log_inference_event(self, event: InferenceAuditEvent) -> None:
        try:
            normalized = event.model_copy(
                update={
                    "redacted_prompt_representation": self._redactor.redact_preview(event.redacted_prompt_representation),
                    "redacted_output_representation": self._redact_any(event.redacted_output_representation),
                    "metadata": self._redact_any(event.metadata),
                }
            )
            self._publisher.publish_event(normalized)
        except Exception as exc:  # noqa: BLE001
            self._logger.error("ai.audit.log_inference_event.failed reason=%s", str(exc))

    def log_error(self, event_name: str, message: str, metadata: dict[str, Any]) -> None:
        try:
            self._logger.error(
                "event_name=%s message=%s metadata=%s",
                event_name,
                self.redact_text(message),
                self._redact_any(metadata),
            )
        except Exception as exc:  # noqa: BLE001
            self._logger.error("ai.audit.log_error.failed reason=%s", str(exc))

    def log_schema_failure_debug(
        self,
        *,
        model_name: str,
        model_version: str,
        correlation_id: str | None,
        patient_reference: str | None,
        redacted_output_representation: Any,
        metadata: dict[str, Any],
    ) -> None:
        try:
            event = SchemaFailureDebugEvent(
                model_name=model_name,
                model_version=model_version,
                correlation_id=correlation_id,
                patient_reference=patient_reference,
                redacted_output_representation=self._redact_any(redacted_output_representation),
                metadata=self._redact_any(metadata),
            )
            self._publisher.publish_schema_failure_debug(event)
        except Exception as exc:  # noqa: BLE001
            self._logger.error("ai.audit.log_schema_failure_debug.failed reason=%s", str(exc))

    def log_code_suggestion_schema_failure(
        self,
        *,
        model_name: str,
        model_version: str,
        request_id: str | None,
        patient_id: str | None,
        raw_output: Any,
        metadata: dict[str, Any],
    ) -> None:
        self.log_schema_failure_debug(
            model_name=model_name,
            model_version=model_version,
            correlation_id=request_id,
            patient_reference=patient_id,
            redacted_output_representation=raw_output,
            metadata={
                **metadata,
                "reason": "Schema-invalid code suggestion discarded",
            },
        )

    def log_similarity_scoring(
        self,
        event_name: str,
        model: str,
        model_version: str,
        input_tokens: int,
        output_tokens: int,
        schema_valid: bool,
        confidence_summary: dict[str, float],
        prompt_preview: str,
        field_mappings: dict[str, int],
        metadata: dict[str, Any],
    ) -> None:
        event = InferenceAuditEvent(
            event_name=event_name,
            model_name=model,
            model_version=model_version,
            schema_validation_result="pass" if schema_valid else "fail",
            token_counts={
                "input_tokens": max(0, input_tokens),
                "output_tokens": max(0, output_tokens),
                "total_tokens": max(0, input_tokens + output_tokens),
            },
            field_mappings=field_mappings,
            confidence_scores=confidence_summary,
            redacted_prompt_representation=prompt_preview,
            redacted_output_representation=None,
            correlation_id=str(metadata.get("request_id", "")) or None,
            patient_reference=str(metadata.get("patient_id", "")) or None,
            metadata=metadata,
        )
        self.log_inference_event(event)
