from __future__ import annotations

from datetime import UTC, datetime
from typing import Any, Literal

from pydantic import BaseModel, Field, field_validator, model_validator


class TokenCounts(BaseModel):
    input_tokens: int = Field(ge=0)
    output_tokens: int = Field(ge=0)
    total_tokens: int = Field(ge=0)

    @model_validator(mode="after")
    def normalize_total(self) -> "TokenCounts":
        computed = self.input_tokens + self.output_tokens
        if self.total_tokens == 0:
            self.total_tokens = computed
        elif self.total_tokens < computed:
            self.total_tokens = computed
        return self


class InferenceAuditEvent(BaseModel):
    timestamp_utc: str = Field(default_factory=lambda: datetime.now(UTC).isoformat())
    event_name: str = Field(min_length=1, max_length=120)
    model_name: str = Field(min_length=1, max_length=120)
    model_version: str = Field(min_length=1, max_length=80)
    schema_validation_result: Literal["pass", "fail"]
    token_counts: TokenCounts
    field_mappings: dict[str, int] = Field(default_factory=dict)
    confidence_scores: dict[str, float] = Field(default_factory=dict)
    redacted_prompt_representation: str = Field(min_length=1, max_length=4000)
    redacted_output_representation: Any | None = None
    correlation_id: str | None = Field(default=None, max_length=120)
    patient_reference: str | None = Field(default=None, max_length=120)
    metadata: dict[str, Any] = Field(default_factory=dict)

    @field_validator("event_name", "model_name", "model_version", "redacted_prompt_representation")
    @classmethod
    def normalize_text(cls, value: str) -> str:
        cleaned = " ".join(value.strip().split())
        if not cleaned:
            raise ValueError("Field cannot be empty")
        return cleaned


class SchemaFailureDebugEvent(BaseModel):
    timestamp_utc: str = Field(default_factory=lambda: datetime.now(UTC).isoformat())
    event_name: str = "ai.inference.schema_validation_failed"
    model_name: str = Field(min_length=1, max_length=120)
    model_version: str = Field(min_length=1, max_length=80)
    correlation_id: str | None = Field(default=None, max_length=120)
    patient_reference: str | None = Field(default=None, max_length=120)
    schema_validation_result: Literal["fail"] = "fail"
    redacted_output_representation: Any | None = None
    metadata: dict[str, Any] = Field(default_factory=dict)
