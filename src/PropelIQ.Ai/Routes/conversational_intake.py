from __future__ import annotations

from pathlib import Path

from fastapi import APIRouter, HTTPException, status

from Schemas.intake_extraction_schema import (
    ConversationalIntakeRequest,
    ConversationalIntakeResponse,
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
    request: ConversationalIntakeRequest,
) -> ConversationalIntakeResponse:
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
