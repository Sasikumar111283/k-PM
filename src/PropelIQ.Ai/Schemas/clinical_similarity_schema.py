from __future__ import annotations

from datetime import datetime
from typing import Literal

from pydantic import BaseModel, Field, field_validator


SimilarityCategory = Literal["Vital", "Medication", "Diagnosis", "Allergy"]
SimilarityClass = Literal["duplicate", "possible_duplicate", "distinct"]


class ClinicalSimilarityCandidate(BaseModel):
    data_point_id: str = Field(min_length=1, max_length=100)
    source_document_id: str = Field(min_length=1, max_length=100)
    category: SimilarityCategory
    field_name: str = Field(min_length=1, max_length=120)
    field_value: str = Field(min_length=1, max_length=500)
    observed_at_utc: datetime | None = None

    @field_validator("data_point_id", "source_document_id", "field_name", "field_value")
    @classmethod
    def normalize_strings(cls, value: str) -> str:
        cleaned = " ".join(value.strip().split())
        if not cleaned:
            raise ValueError("Field cannot be empty")
        return cleaned


class ClinicalSimilarityScoringRequest(BaseModel):
    request_id: str = Field(min_length=1, max_length=120)
    patient_id: str = Field(min_length=1, max_length=120)
    candidates: list[ClinicalSimilarityCandidate] = Field(min_length=2, max_length=2000)

    @field_validator("request_id", "patient_id")
    @classmethod
    def normalize_request_fields(cls, value: str) -> str:
        cleaned = value.strip()
        if not cleaned:
            raise ValueError("Field cannot be empty")
        return cleaned


class ClinicalSimilarityPairResult(BaseModel):
    category: SimilarityCategory
    left_data_point_id: str = Field(min_length=1, max_length=100)
    right_data_point_id: str = Field(min_length=1, max_length=100)
    left_source_document_id: str = Field(min_length=1, max_length=100)
    right_source_document_id: str = Field(min_length=1, max_length=100)
    cosine_similarity: float = Field(ge=-1.0, le=1.0)
    classification: SimilarityClass
    canonical_data_point_id: str | None = Field(default=None, max_length=100)
    duplicate_data_point_id: str | None = Field(default=None, max_length=100)
    compared_in_chunk: int = Field(ge=1)


class ClinicalSimilarityScoringResponse(BaseModel):
    status: Literal["completed", "manual_review_required", "retry_safe_failure"]
    code: str = Field(min_length=1, max_length=80)
    message: str = Field(min_length=1, max_length=500)
    patient_id: str = Field(min_length=1, max_length=120)
    validation_passed: bool
    fallback_applied: bool
    embedding_model: str = Field(min_length=1, max_length=120)
    token_usage: int = Field(ge=0)
    chunk_size: int = Field(ge=1)
    chunks_processed: int = Field(ge=0)
    duplicate_threshold: float = Field(ge=0.0, le=1.0)
    possible_duplicate_min_threshold: float = Field(ge=0.0, le=1.0)
    possible_duplicate_max_threshold: float = Field(ge=0.0, le=1.0)
    duplicate_count: int = Field(ge=0)
    possible_duplicate_count: int = Field(ge=0)
    distinct_count: int = Field(ge=0)
    results: list[ClinicalSimilarityPairResult] = Field(default_factory=list)
