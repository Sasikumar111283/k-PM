from __future__ import annotations

import base64
from typing import Literal

from pydantic import BaseModel, Field, field_validator


class ClinicalDataPointCandidate(BaseModel):
    category: Literal["Vital", "Medication", "Diagnosis", "Allergy"]
    field_name: str = Field(min_length=1, max_length=120)
    field_value: str = Field(min_length=1, max_length=500)
    confidence: float = Field(ge=0.0, le=1.0)
    source_excerpt: str = Field(min_length=1, max_length=1000)

    @field_validator("field_name", "field_value", "source_excerpt")
    @classmethod
    def sanitize_text(cls, value: str) -> str:
        cleaned = " ".join(value.strip().split())
        if not cleaned:
            raise ValueError("Field cannot be empty")
        return cleaned


class ClinicalNlpExtractionPayload(BaseModel):
    vitals: list[ClinicalDataPointCandidate] = Field(default_factory=list)
    medications: list[ClinicalDataPointCandidate] = Field(default_factory=list)
    diagnoses: list[ClinicalDataPointCandidate] = Field(default_factory=list)
    allergies: list[ClinicalDataPointCandidate] = Field(default_factory=list)


class ClinicalDocumentProcessingRequest(BaseModel):
    request_id: str = Field(min_length=1, max_length=100)
    document_id: str = Field(min_length=1, max_length=100)
    patient_id: str = Field(min_length=1, max_length=100)
    file_name: str = Field(min_length=1, max_length=260)
    mime_type: str = Field(default="application/pdf", min_length=1, max_length=80)
    document_base64: str = Field(min_length=16)

    @field_validator("mime_type")
    @classmethod
    def validate_pdf_mime_type(cls, raw: str) -> str:
        value = raw.strip().lower()
        if value not in {"application/pdf", "application/octet-stream"}:
            raise ValueError("Only PDF mime types are supported")
        return value

    @field_validator("document_base64")
    @classmethod
    def validate_document_content(cls, raw: str) -> str:
        try:
            decoded = base64.b64decode(raw, validate=True)
        except Exception as exc:
            raise ValueError("document_base64 must be valid base64") from exc

        if not decoded.startswith(b"%PDF"):
            raise ValueError("document_base64 content must be a PDF")

        return raw


class ClinicalDocumentProcessingResponse(BaseModel):
    status: Literal["completed", "manual_review_required", "retry_safe_failure"]
    code: str = Field(min_length=1, max_length=80)
    message: str = Field(min_length=1, max_length=500)
    processing_status: Literal["Completed", "Failed"]
    extraction_method: Literal["tika", "ocr", "none"]
    fallback_applied: bool
    validation_passed: bool
    manual_review_required: bool
    fields: list[ClinicalDataPointCandidate] = Field(default_factory=list)
    token_usage: int = Field(ge=0)
    dropped_low_confidence: int = Field(ge=0)
    schema_errors: int = Field(ge=0)
    processing_time_ms: int = Field(ge=0)
