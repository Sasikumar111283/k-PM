from __future__ import annotations

import re
from pathlib import Path
from typing import Any

import yaml


class InferenceAuditRedactor:
    REDACTED_PLACEHOLDER = "[REDACTED]"

    def __init__(
        self,
        redact_patterns: list[str] | None = None,
        phi_fields: list[str] | None = None,
        max_preview_chars: int = 500,
    ) -> None:
        self._patterns = [re.compile(pattern, re.IGNORECASE) for pattern in (redact_patterns or [])]
        self._phi_fields = {field.lower() for field in (phi_fields or [])}
        self._max_preview_chars = max(120, max_preview_chars)

    @classmethod
    def from_guardrails(cls, base_path: Path) -> "InferenceAuditRedactor":
        guardrails_path = base_path / "Configuration" / "inference_audit_guardrails.yaml"
        if not guardrails_path.exists():
            return cls(
                redact_patterns=[
                    r"\\b[A-Z0-9._%+-]+@[A-Z0-9.-]+\\.[A-Z]{2,}\\b",
                    r"\\b(?:\\+?1[-. ]?)?(?:\\(?\\d{3}\\)?[-. ]?)\\d{3}[-. ]?\\d{4}\\b",
                    r"\\b\\d{3}-\\d{2}-\\d{4}\\b",
                ],
                phi_fields=["patient_id", "patient_name", "source_excerpt", "field_value", "value"],
            )

        config = yaml.safe_load(guardrails_path.read_text(encoding="utf-8"))
        audit = config.get("audit", {})
        return cls(
            redact_patterns=list(audit.get("redact_patterns", [])),
            phi_fields=list(audit.get("phi_fields", [])),
            max_preview_chars=int(audit.get("max_preview_chars", 500)),
        )

    def redact_text(self, raw: str) -> str:
        redacted = raw
        for pattern in self._patterns:
            redacted = pattern.sub(self.REDACTED_PLACEHOLDER, redacted)
        return redacted

    def redact_any(self, value: Any, parent_key: str | None = None) -> Any:
        if parent_key and parent_key.lower() in self._phi_fields:
            return self.REDACTED_PLACEHOLDER

        if isinstance(value, str):
            return self.redact_text(value)

        if isinstance(value, dict):
            return {
                str(key): self.redact_any(inner, parent_key=str(key))
                for key, inner in value.items()
            }

        if isinstance(value, list):
            return [self.redact_any(item, parent_key=parent_key) for item in value]

        if isinstance(value, tuple):
            return [self.redact_any(item, parent_key=parent_key) for item in value]

        return value

    def redact_preview(self, raw: str) -> str:
        clipped = raw if len(raw) <= self._max_preview_chars else raw[: self._max_preview_chars]
        return self.redact_text(clipped)
