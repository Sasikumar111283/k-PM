from __future__ import annotations

from typing import Literal

from pydantic import BaseModel, Field, field_validator


class IntakeItemCandidate(BaseModel):
    value: str = Field(min_length=1, max_length=500)
    confidence: float = Field(ge=0.0, le=1.0)
    source_excerpt: str = Field(min_length=1, max_length=1000)

    @field_validator("value", "source_excerpt")
    @classmethod
    def strip_and_validate(cls, raw: str) -> str:
        cleaned = raw.strip()
        if not cleaned:
            raise ValueError("Field cannot be empty")
        return cleaned


class IntakeExtractionResult(BaseModel):
    symptoms: list[IntakeItemCandidate] = Field(default_factory=list)
    medications: list[IntakeItemCandidate] = Field(default_factory=list)
    allergies: list[IntakeItemCandidate] = Field(default_factory=list)
    history: list[IntakeItemCandidate] = Field(default_factory=list)


class ConversationalIntakeRequest(BaseModel):
    appointment_id: str = Field(min_length=1, max_length=100)
    conversation_id: str = Field(min_length=1, max_length=100)
    patient_messages: list[str] = Field(min_length=1)


class ConversationalIntakeResponse(BaseModel):
    status: Literal[
        "ok",
        "needs_rephrase",
        "manual_fallback",
        "ai_unavailable",
        "timeout",
    ]
    suggestions: IntakeExtractionResult
    manual_form_cta: str = Field(min_length=1, max_length=240)
    message: str = Field(min_length=1, max_length=500)
    token_usage: int = Field(ge=0)
    chunks_processed: int = Field(ge=0)
    validation_passed: bool
    low_confidence_items_dropped: int = Field(ge=0)
