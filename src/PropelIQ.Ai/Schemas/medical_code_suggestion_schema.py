from __future__ import annotations

from datetime import UTC, datetime
from typing import Literal

from pydantic import BaseModel, Field, field_validator


CodeType = Literal["ICD10", "CPT"]
ClinicalCategory = Literal["Diagnosis", "Procedure"]


class ClinicalCodeCandidate(BaseModel):
    data_point_id: str = Field(min_length=1, max_length=120)
    category: ClinicalCategory
    field_name: str = Field(min_length=1, max_length=120)
    field_value: str = Field(min_length=1, max_length=500)
    source_document_id: str = Field(min_length=1, max_length=120)
    extracted_text_snippet: str = Field(min_length=1, max_length=1000)

    @field_validator(
        "data_point_id",
        "field_name",
        "field_value",
        "source_document_id",
        "extracted_text_snippet",
    )
    @classmethod
    def sanitize_text(cls, value: str) -> str:
        cleaned = " ".join(value.strip().split())
        if not cleaned:
            raise ValueError("Field cannot be empty")
        return cleaned


class ClinicalCodeSuggestionRequest(BaseModel):
    request_id: str = Field(min_length=1, max_length=120)
    processing_run_id: str | None = Field(default=None, max_length=120)
    patient_id: str = Field(min_length=1, max_length=120)
    candidates: list[ClinicalCodeCandidate] = Field(min_length=1, max_length=500)

    @field_validator("request_id", "patient_id")
    @classmethod
    def normalize_ids(cls, value: str) -> str:
        cleaned = value.strip()
        if not cleaned:
            raise ValueError("Field cannot be empty")
        return cleaned


class MedicalCodeSuggestionItem(BaseModel):
    code_type: CodeType
    code_value: str = Field(min_length=1, max_length=64)
    code_description: str = Field(min_length=1, max_length=512)
    confidence_score: float = Field(ge=0.0, le=1.0)
    source_document_id: str = Field(min_length=1, max_length=120)
    extracted_text_snippet: str = Field(min_length=1, max_length=1000)
    low_confidence_review_required: bool
    data_point_id: str = Field(min_length=1, max_length=120)

    @field_validator(
        "code_value",
        "code_description",
        "source_document_id",
        "extracted_text_snippet",
        "data_point_id",
    )
    @classmethod
    def normalize_fields(cls, value: str) -> str:
        cleaned = " ".join(value.strip().split())
        if not cleaned:
            raise ValueError("Field cannot be empty")
        return cleaned


class ClinicalCodeSuggestionResponse(BaseModel):
    status: Literal["completed", "manual_review_required", "retry_safe_failure"]
    code: str = Field(min_length=1, max_length=80)
    message: str = Field(min_length=1, max_length=500)
    patient_id: str = Field(min_length=1, max_length=120)
    request_id: str = Field(min_length=1, max_length=120)
    processing_run_id: str = Field(min_length=1, max_length=120)
    generated_at_utc: str = Field(default_factory=lambda: datetime.now(UTC).isoformat())
    validation_passed: bool
    fallback_applied: bool
    token_usage: int = Field(ge=0)
    low_confidence_threshold: float = Field(ge=0.0, le=1.0)
    minimum_confidence_threshold: float = Field(ge=0.0, le=1.0)
    discarded_schema_invalid_count: int = Field(ge=0)
    discarded_below_threshold_count: int = Field(ge=0)
    deduplicated_count: int = Field(ge=0)
    suggestions: list[MedicalCodeSuggestionItem] = Field(default_factory=list)
