from __future__ import annotations

import json
import logging
import re
from dataclasses import dataclass
from datetime import UTC, datetime
from typing import Any


@dataclass(slots=True)
class InferenceAuditEvent:
    event_name: str
    model: str
    token_usage: int
    schema_valid: bool
    confidence_summary: dict[str, float]
    prompt_preview: str
    metadata: dict[str, Any]


class AuditLogger:
    def __init__(self, redact_patterns: list[str]) -> None:
        self._logger = logging.getLogger("propeliq.ai.audit")
        self._patterns = [re.compile(pattern, re.IGNORECASE) for pattern in redact_patterns]

    def redact_text(self, raw: str) -> str:
        redacted = raw
        for pattern in self._patterns:
            redacted = pattern.sub("[REDACTED]", redacted)
        return redacted

    def log_inference_event(self, event: InferenceAuditEvent) -> None:
        payload = {
            "timestamp_utc": datetime.now(UTC).isoformat(),
            "event_name": event.event_name,
            "model": event.model,
            "token_usage": event.token_usage,
            "schema_valid": event.schema_valid,
            "confidence_summary": event.confidence_summary,
            "prompt_preview": self.redact_text(event.prompt_preview),
            "metadata": event.metadata,
        }
        self._logger.info(json.dumps(payload, ensure_ascii=True))

    def log_error(self, event_name: str, message: str, metadata: dict[str, Any]) -> None:
        payload = {
            "timestamp_utc": datetime.now(UTC).isoformat(),
            "event_name": event_name,
            "message": message,
            "metadata": metadata,
        }
        self._logger.error(json.dumps(payload, ensure_ascii=True))
