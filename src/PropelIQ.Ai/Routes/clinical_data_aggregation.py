from __future__ import annotations

from pathlib import Path

from fastapi import APIRouter, HTTPException, Request, status

from Schemas.clinical_similarity_schema import (
    ClinicalSimilarityScoringRequest,
    ClinicalSimilarityScoringResponse,
)
from Services.clinical_similarity_orchestrator import ClinicalSimilarityOrchestrator

router = APIRouter(prefix="/api/v1/aggregation", tags=["clinical-data-aggregation"])
_orchestrator = ClinicalSimilarityOrchestrator.from_disk(Path(__file__).resolve().parents[1])


@router.post(
    "/semantic-duplicate-scoring",
    response_model=ClinicalSimilarityScoringResponse,
    status_code=status.HTTP_200_OK,
)
async def semantic_duplicate_scoring(
    request_context: Request,
    request: ClinicalSimilarityScoringRequest,
) -> ClinicalSimilarityScoringResponse:
    if bool(getattr(request_context.app.state, "ai_manual_mode", False)):
        return ClinicalSimilarityScoringResponse(
            status="manual_review_required",
            code="MODEL_INTEGRITY_MANUAL_MODE",
            message="AI similarity scoring is temporarily unavailable. Manual mode is active.",
            patient_id=request.patient_id,
            validation_passed=False,
            fallback_applied=True,
            embedding_model="manual-mode",
            token_usage=0,
            chunk_size=1,
            chunks_processed=0,
            duplicate_threshold=0.0,
            possible_duplicate_min_threshold=0.0,
            possible_duplicate_max_threshold=0.0,
            duplicate_count=0,
            possible_duplicate_count=0,
            distinct_count=0,
            results=[],
        )

    try:
        return await _orchestrator.score_duplicates(request)
    except ValueError as exc:
        raise HTTPException(
            status_code=status.HTTP_422_UNPROCESSABLE_ENTITY,
            detail=str(exc),
        ) from exc
