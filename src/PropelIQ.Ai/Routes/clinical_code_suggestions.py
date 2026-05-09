from __future__ import annotations

from pathlib import Path

from fastapi import APIRouter, HTTPException, Request, status

from Schemas.medical_code_suggestion_schema import (
    ClinicalCodeSuggestionRequest,
    ClinicalCodeSuggestionResponse,
)
from Services.patient360_pipeline_orchestrator import Patient360PipelineOrchestrator

router = APIRouter(prefix="/api/v1/coding", tags=["clinical-code-suggestions"])
_orchestrator = Patient360PipelineOrchestrator.from_disk(Path(__file__).resolve().parents[1])


@router.post(
    "/medical-code-suggestions",
    response_model=ClinicalCodeSuggestionResponse,
    status_code=status.HTTP_200_OK,
)
async def medical_code_suggestions(
    request_context: Request,
    request: ClinicalCodeSuggestionRequest,
) -> ClinicalCodeSuggestionResponse:
    if bool(getattr(request_context.app.state, "ai_manual_mode", False)):
        return ClinicalCodeSuggestionResponse(
            status="manual_review_required",
            code="MODEL_INTEGRITY_MANUAL_MODE",
            message="AI code classification is temporarily unavailable. Manual coding mode is active.",
            patient_id=request.patient_id,
            request_id=request.request_id,
            processing_run_id=request.processing_run_id or request.request_id,
            validation_passed=False,
            fallback_applied=True,
            token_usage=0,
            low_confidence_threshold=0.70,
            minimum_confidence_threshold=0.50,
            discarded_schema_invalid_count=0,
            discarded_below_threshold_count=0,
            deduplicated_count=0,
            suggestions=[],
        )

    try:
        return await _orchestrator.generate_code_suggestions(request)
    except ValueError as exc:
        raise HTTPException(
            status_code=status.HTTP_422_UNPROCESSABLE_ENTITY,
            detail=str(exc),
        ) from exc
