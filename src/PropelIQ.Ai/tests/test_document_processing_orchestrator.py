from __future__ import annotations

import base64
from dataclasses import dataclass

import pytest
from fastapi.testclient import TestClient

from Schemas.document_extraction_schema import ClinicalDocumentProcessingRequest
from Services.audit_logger import AuditLogger
from Services.document_processing_orchestrator import (
    DocumentProcessingGuardrails,
    DocumentProcessingOrchestrator,
)
from Services.tesseract_ocr_service import OcrExtractionError
from Services.tika_text_extractor import TikaExtractionError
from app import app


@dataclass(slots=True)
class FakeExtractor:
    text: str = ""
    error: Exception | None = None
    calls: int = 0

    def extract_text(self, pdf_bytes: bytes) -> str:
        self.calls += 1
        if self.error is not None:
            raise self.error
        return self.text


@dataclass(slots=True)
class FakeMapper:
    payload: dict[str, list[dict[str, object]]]

    def map(self, text: str) -> dict[str, list[dict[str, object]]]:
        return self.payload


def build_request() -> ClinicalDocumentProcessingRequest:
    payload = base64.b64encode(b"%PDF-1.7 example").decode("ascii")
    return ClinicalDocumentProcessingRequest(
        request_id="req-1",
        document_id="doc-1",
        patient_id="patient-1",
        file_name="clinical.pdf",
        mime_type="application/pdf",
        document_base64=payload,
    )


def build_guardrails() -> DocumentProcessingGuardrails:
    return DocumentProcessingGuardrails(
        token_budget=4096,
        minimum_confidence=0.70,
        min_source_text_chars=20,
        manual_review_message="Manual review required",
        retry_safe_message="Retry processing later",
        model_name="deterministic-nlp",
        model_version="1.0.0-pinned",
    )


def build_payload(confidence: float = 0.91) -> dict[str, list[dict[str, object]]]:
    return {
        "vitals": [
            {
                "category": "Vital",
                "field_name": "BloodPressure",
                "field_value": "120/80",
                "confidence": confidence,
                "source_excerpt": "Blood pressure: 120/80",
            }
        ],
        "medications": [],
        "diagnoses": [],
        "allergies": [],
    }


@pytest.mark.asyncio
async def test_tika_path_is_used_before_ocr() -> None:
    tika = FakeExtractor(text="Blood pressure: 120/80 and stable for this patient.")
    ocr = FakeExtractor(text="")
    orchestrator = DocumentProcessingOrchestrator(
        guardrails=build_guardrails(),
        prompt_template="prompt",
        audit_logger=AuditLogger([]),
        tika_extractor=tika,
        ocr_service=ocr,
        nlp_mapper=FakeMapper(build_payload()),
    )

    response = await orchestrator.process(build_request())

    assert response.status == "completed"
    assert response.extraction_method == "tika"
    assert response.fallback_applied is False
    assert tika.calls == 1
    assert ocr.calls == 0


@pytest.mark.asyncio
async def test_ocr_fallback_runs_when_tika_text_is_empty() -> None:
    tika = FakeExtractor(text="")
    ocr = FakeExtractor(text="Allergies: penicillin and severe rash reaction")
    orchestrator = DocumentProcessingOrchestrator(
        guardrails=build_guardrails(),
        prompt_template="prompt",
        audit_logger=AuditLogger([]),
        tika_extractor=tika,
        ocr_service=ocr,
        nlp_mapper=FakeMapper(build_payload()),
    )

    response = await orchestrator.process(build_request())

    assert response.status == "completed"
    assert response.extraction_method == "ocr"
    assert response.fallback_applied is True
    assert tika.calls == 1
    assert ocr.calls == 1


@pytest.mark.asyncio
async def test_double_empty_extraction_returns_manual_review() -> None:
    orchestrator = DocumentProcessingOrchestrator(
        guardrails=build_guardrails(),
        prompt_template="prompt",
        audit_logger=AuditLogger([]),
        tika_extractor=FakeExtractor(text=""),
        ocr_service=FakeExtractor(text=""),
        nlp_mapper=FakeMapper(build_payload()),
    )

    response = await orchestrator.process(build_request())

    assert response.status == "manual_review_required"
    assert response.code == "EXTRACTION_TEXT_UNAVAILABLE"
    assert response.manual_review_required is True


@pytest.mark.asyncio
async def test_schema_invalid_output_is_discarded() -> None:
    orchestrator = DocumentProcessingOrchestrator(
        guardrails=build_guardrails(),
        prompt_template="prompt",
        audit_logger=AuditLogger([]),
        tika_extractor=FakeExtractor(text="Diagnosis: hypertension and follow-up scheduled"),
        ocr_service=FakeExtractor(text=""),
        nlp_mapper=FakeMapper({"unexpected": []}),
    )

    response = await orchestrator.process(build_request())

    assert response.status == "manual_review_required"
    assert response.code == "SCHEMA_VALIDATION_FAILED"
    assert response.schema_errors == 1
    assert response.fields == []


@pytest.mark.asyncio
async def test_retry_safe_failure_when_dependencies_are_unavailable() -> None:
    orchestrator = DocumentProcessingOrchestrator(
        guardrails=build_guardrails(),
        prompt_template="prompt",
        audit_logger=AuditLogger([]),
        tika_extractor=FakeExtractor(error=TikaExtractionError("tika down", retryable=True)),
        ocr_service=FakeExtractor(error=OcrExtractionError("ocr down", retryable=True)),
        nlp_mapper=FakeMapper(build_payload()),
    )

    response = await orchestrator.process(build_request())

    assert response.status == "retry_safe_failure"
    assert response.code == "EXTRACTION_RETRY_SAFE_FAILURE"
    assert response.processing_status == "Failed"


def test_clinical_processing_route_is_registered() -> None:
    client = TestClient(app)
    schema = client.get("/openapi.json")
    assert schema.status_code == 200
    assert "/api/v1/documents/clinical-processing" in schema.json()["paths"]
