from __future__ import annotations

from pathlib import Path

from fastapi import APIRouter, HTTPException, Request, status

from Schemas.document_extraction_schema import (
    ClinicalDocumentProcessingRequest,
    ClinicalDocumentProcessingResponse,
)
from Services.document_processing_orchestrator import DocumentProcessingOrchestrator

router = APIRouter(prefix="/api/v1/documents", tags=["clinical-document-processing"])
_orchestrator = DocumentProcessingOrchestrator.from_disk(Path(__file__).resolve().parents[1])


@router.post(
    "/clinical-processing",
    response_model=ClinicalDocumentProcessingResponse,
    status_code=status.HTTP_200_OK,
)
async def clinical_document_processing(
    request_context: Request,
    request: ClinicalDocumentProcessingRequest,
) -> ClinicalDocumentProcessingResponse:
    if bool(getattr(request_context.app.state, "ai_manual_mode", False)):
        return ClinicalDocumentProcessingResponse(
            status="manual_review_required",
            code="MODEL_INTEGRITY_MANUAL_MODE",
            message="AI processing is temporarily unavailable. Manual coding mode is active.",
            processing_status="Failed",
            extraction_method="none",
            fallback_applied=True,
            validation_passed=False,
            manual_review_required=True,
            fields=[],
            token_usage=0,
            dropped_low_confidence=0,
            schema_errors=0,
            processing_time_ms=0,
        )

    try:
        return await _orchestrator.process(request)
    except ValueError as exc:
        raise HTTPException(
            status_code=status.HTTP_422_UNPROCESSABLE_ENTITY,
            detail=str(exc),
        ) from exc
