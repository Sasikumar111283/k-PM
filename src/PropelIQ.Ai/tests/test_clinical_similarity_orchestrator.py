from __future__ import annotations

from datetime import UTC, datetime

import pytest
from fastapi.testclient import TestClient

from Schemas.clinical_similarity_schema import (
    ClinicalSimilarityCandidate,
    ClinicalSimilarityScoringRequest,
)
from Services.audit_logger import AuditLogger
from Services.clinical_similarity_orchestrator import (
    ClinicalSimilarityOrchestrator,
    SimilarityGuardrails,
)
from app import app


class FakeEmbeddingService:
    def __init__(self, vectors_by_text: dict[str, list[float]], fallback_applied: bool = False) -> None:
        self._vectors_by_text = vectors_by_text
        self._fallback_applied = fallback_applied

    def normalize_candidate_text(self, candidate: ClinicalSimilarityCandidate) -> str:
        observed = candidate.observed_at_utc.date().isoformat() if candidate.observed_at_utc else "none"
        return f"{candidate.category}|{candidate.field_name}|{candidate.field_value}|{observed}"

    def embed_texts(self, texts: list[str]) -> tuple[list[list[float]], bool]:
        return [self._vectors_by_text[text] for text in texts], self._fallback_applied


def build_guardrails(chunk_size: int = 2) -> SimilarityGuardrails:
    return SimilarityGuardrails(
        token_budget=4096,
        chunk_size=chunk_size,
        duplicate_threshold=0.92,
        possible_duplicate_min_threshold=0.85,
        possible_duplicate_max_threshold=0.91,
        model_name="deterministic-embedding",
        model_version="1.0.0-pinned",
        vector_size=3,
        max_text_chars=500,
        retry_safe_message="retry",
        manual_review_message="manual",
    )


def build_candidate(
    data_point_id: str,
    category: str,
    field_name: str,
    field_value: str,
    observed_at_utc: datetime,
    source_document_id: str,
) -> ClinicalSimilarityCandidate:
    return ClinicalSimilarityCandidate(
        data_point_id=data_point_id,
        source_document_id=source_document_id,
        category=category,
        field_name=field_name,
        field_value=field_value,
        observed_at_utc=observed_at_utc,
    )


def build_request(candidates: list[ClinicalSimilarityCandidate]) -> ClinicalSimilarityScoringRequest:
    return ClinicalSimilarityScoringRequest(
        request_id="req-1",
        patient_id="patient-1",
        candidates=candidates,
    )


@pytest.mark.asyncio
async def test_duplicate_and_possible_duplicate_thresholds() -> None:
    recent = build_candidate(
        data_point_id="dp-001",
        category="Medication",
        field_name="Medication",
        field_value="Atorvastatin 10mg",
        observed_at_utc=datetime(2026, 1, 10, tzinfo=UTC),
        source_document_id="doc-a",
    )
    old_duplicate = build_candidate(
        data_point_id="dp-002",
        category="Medication",
        field_name="Medication",
        field_value="Atorvastatin 10 mg",
        observed_at_utc=datetime(2026, 1, 1, tzinfo=UTC),
        source_document_id="doc-b",
    )
    borderline = build_candidate(
        data_point_id="dp-003",
        category="Medication",
        field_name="Medication",
        field_value="Atorvastatin",
        observed_at_utc=datetime(2025, 12, 15, tzinfo=UTC),
        source_document_id="doc-c",
    )

    fake_vectors = {
        "Medication|Medication|Atorvastatin 10mg|2026-01-10": [1.0, 0.0, 0.0],
        "Medication|Medication|Atorvastatin 10 mg|2026-01-01": [0.95, -0.1, 0.0],
        "Medication|Medication|Atorvastatin|2025-12-15": [0.85, 0.52, 0.0],
    }

    orchestrator = ClinicalSimilarityOrchestrator(
        guardrails=build_guardrails(chunk_size=2),
        prompt_template="prompt",
        audit_logger=AuditLogger([]),
        embedding_service=FakeEmbeddingService(fake_vectors),
    )

    response = await orchestrator.score_duplicates(build_request([recent, old_duplicate, borderline]))

    assert response.status == "completed"
    assert response.duplicate_count == 1
    assert response.possible_duplicate_count == 1

    duplicate_pairs = [entry for entry in response.results if entry.classification == "duplicate"]
    assert len(duplicate_pairs) == 1
    assert duplicate_pairs[0].canonical_data_point_id == "dp-001"
    assert duplicate_pairs[0].duplicate_data_point_id == "dp-002"


@pytest.mark.asyncio
async def test_chunking_processes_large_candidate_sets() -> None:
    candidates = [
        build_candidate(
            data_point_id=f"dp-{index:03d}",
            category="Diagnosis",
            field_name="Diagnosis",
            field_value=f"Condition-{index}",
            observed_at_utc=datetime(2026, 1, 1, tzinfo=UTC),
            source_document_id=f"doc-{index:03d}",
        )
        for index in range(6)
    ]

    fake_vectors = {
        f"Diagnosis|Diagnosis|Condition-{index}|2026-01-01": [1.0, float(index) / 10.0, 0.0]
        for index in range(6)
    }

    orchestrator = ClinicalSimilarityOrchestrator(
        guardrails=build_guardrails(chunk_size=2),
        prompt_template="prompt",
        audit_logger=AuditLogger([]),
        embedding_service=FakeEmbeddingService(fake_vectors, fallback_applied=True),
    )

    response = await orchestrator.score_duplicates(build_request(candidates))

    assert response.status == "completed"
    assert response.chunks_processed == 3
    assert response.fallback_applied is True
    assert len(response.results) == 15


def test_clinical_similarity_route_is_registered() -> None:
    client = TestClient(app)
    schema = client.get("/openapi.json")
    assert schema.status_code == 200
    assert "/api/v1/aggregation/semantic-duplicate-scoring" in schema.json()["paths"]
