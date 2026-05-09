from __future__ import annotations

from pathlib import Path

from fastapi import APIRouter, HTTPException, Request, status

from Schemas.intake_extraction_schema import (
    ConversationalIntakeRequest,
    ConversationalIntakeResponse,
    IntakeExtractionResult,
)
from Services.conversational_intake_orchestrator import ConversationalIntakeOrchestrator

router = APIRouter(prefix="/api/v1/intake", tags=["conversational-intake"])
_orchestrator = ConversationalIntakeOrchestrator.from_disk(Path(__file__).resolve().parents[1])


@router.post(
    "/conversational-extraction",
    response_model=ConversationalIntakeResponse,
    status_code=status.HTTP_200_OK,
)
async def conversational_extraction(
    request_context: Request,
    request: ConversationalIntakeRequest,
) -> ConversationalIntakeResponse:
    if bool(getattr(request_context.app.state, "ai_manual_mode", False)):
        return ConversationalIntakeResponse(
            status="manual_fallback",
            suggestions=IntakeExtractionResult(),
            manual_form_cta="Use Manual Form",
            message="AI inference is temporarily unavailable. Please continue in manual mode.",
            token_usage=0,
            chunks_processed=0,
            validation_passed=False,
            low_confidence_items_dropped=0,
        )

    try:
        return await _orchestrator.extract(
            appointment_id=request.appointment_id,
            conversation_id=request.conversation_id,
            patient_messages=request.patient_messages,
        )
    except ValueError as exc:
        raise HTTPException(
            status_code=status.HTTP_422_UNPROCESSABLE_ENTITY,
            detail=str(exc),
        ) from exc
