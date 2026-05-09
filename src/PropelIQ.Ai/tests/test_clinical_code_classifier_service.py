from __future__ import annotations

import pytest
from fastapi.testclient import TestClient

from Schemas.medical_code_suggestion_schema import ClinicalCodeSuggestionRequest
from Services.audit_logger import AuditLogger
from Services.clinical_code_classifier_service import (
    ClinicalCodeClassifierGuardrails,
    ClinicalCodeClassifierService,
)
from app import app


def build_service() -> ClinicalCodeClassifierService:
    return ClinicalCodeClassifierService(
        guardrails=ClinicalCodeClassifierGuardrails(
            token_budget=4096,
            low_confidence_threshold=0.70,
            minimum_confidence_threshold=0.50,
            model_name="clinical-bert-local",
            model_version="1.0.0-pinned",
            max_candidates=500,
            retry_safe_message="retry",
            manual_review_message="manual",
        ),
        prompt_template="prompt",
        audit_logger=AuditLogger([]),
    )


@pytest.mark.asyncio
async def test_classifier_deduplicates_and_keeps_highest_confidence() -> None:
    service = build_service()
    request = ClinicalCodeSuggestionRequest.model_validate(
        {
            "request_id": "req-1",
            "patient_id": "patient-1",
            "processing_run_id": "run-1",
            "candidates": [
                {
                    "data_point_id": "dp-1",
                    "category": "Diagnosis",
                    "field_name": "Diagnosis",
                    "field_value": "Hypertension",
                    "source_document_id": "doc-1",
                    "extracted_text_snippet": "Patient has hypertension",
                },
                {
                    "data_point_id": "dp-2",
                    "category": "Diagnosis",
                    "field_name": "Diagnosis",
                    "field_value": "High blood pressure",
                    "source_document_id": "doc-2",
                    "extracted_text_snippet": "History of high blood pressure",
                },
            ],
        }
    )

    response = await service.generate(request)

    assert response.status == "completed"
    assert len(response.suggestions) == 1
    assert response.suggestions[0].code_type == "ICD10"
    assert response.suggestions[0].code_value == "I10"
    assert response.deduplicated_count >= 1


@pytest.mark.asyncio
async def test_classifier_marks_low_confidence_and_discards_below_floor() -> None:
    service = build_service()
    request = ClinicalCodeSuggestionRequest.model_validate(
        {
            "request_id": "req-2",
            "patient_id": "patient-1",
            "processing_run_id": "run-2",
            "candidates": [
                {
                    "data_point_id": "dp-3",
                    "category": "Diagnosis",
                    "field_name": "Diagnosis",
                    "field_value": "Chest pain",
                    "source_document_id": "doc-1",
                    "extracted_text_snippet": "Chief complaint chest pain",
                },
                {
                    "data_point_id": "dp-4",
                    "category": "Procedure",
                    "field_name": "Procedure",
                    "field_value": "Procedure planned",
                    "source_document_id": "doc-1",
                    "extracted_text_snippet": "Procedure planned for later",
                },
            ],
        }
    )

    response = await service.generate(request)

    assert response.status == "completed"
    assert len(response.suggestions) == 1
    assert response.suggestions[0].code_value == "R07.9"
    assert response.suggestions[0].low_confidence_review_required is True
    assert response.discarded_below_threshold_count == 1


@pytest.mark.asyncio
async def test_classifier_returns_manual_mode_when_no_candidates_above_floor() -> None:
    service = build_service()
    request = ClinicalCodeSuggestionRequest.model_validate(
        {
            "request_id": "req-3",
            "patient_id": "patient-1",
            "processing_run_id": "run-3",
            "candidates": [
                {
                    "data_point_id": "dp-5",
                    "category": "Procedure",
                    "field_name": "Procedure",
                    "field_value": "Procedure planned",
                    "source_document_id": "doc-1",
                    "extracted_text_snippet": "Procedure planned",
                }
            ],
        }
    )

    response = await service.generate(request)

    assert response.status == "manual_review_required"
    assert response.code == "CODE_SUGGESTIONS_EMPTY"
    assert response.suggestions == []


def test_clinical_code_suggestion_route_is_registered() -> None:
    client = TestClient(app)
    schema = client.get("/openapi.json")
    assert schema.status_code == 200
    assert "/api/v1/coding/medical-code-suggestions" in schema.json()["paths"]
