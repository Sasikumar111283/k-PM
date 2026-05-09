from __future__ import annotations

from dataclasses import dataclass

import pytest

from Schemas.intake_extraction_schema import IntakeExtractionResult
from Services.audit_logger import AuditLogger
from Services.conversational_intake_orchestrator import (
    ConversationalIntakeOrchestrator,
    Guardrails,
)
from Services.ollama_chat_client import OllamaTimeoutError


@dataclass(slots=True)
class FakeClient:
    responses: list[tuple[dict, int]]

    async def chat_structured(self, messages: list[dict[str, str]], schema: dict) -> tuple[dict, int]:
        if not self.responses:
            return ({"symptoms": [], "medications": [], "allergies": [], "history": []}, 10)
        return self.responses.pop(0)


class TimeoutClient:
    async def chat_structured(self, messages: list[dict[str, str]], schema: dict) -> tuple[dict, int]:
        raise OllamaTimeoutError("timeout")


@pytest.fixture
def guardrails() -> Guardrails:
    return Guardrails(
        model_name="llama3.1:8b",
        model_version="1.0.0-pinned",
        base_url="http://localhost:11434",
        token_budget=4096,
        chunk_token_size=20,
        timeout_seconds=10,
        minimum_confidence=0.7,
        timeout_message="The AI assistant is taking longer than expected.",
        unavailable_message="The AI assistant is currently unavailable.",
        rephrase_message="I could not confidently understand that. Please rephrase or use the manual form.",
        manual_form_cta="Use Manual Form",
        redact_patterns=[],
        failure_threshold=3,
        window_seconds=300,
        open_seconds=120,
    )


def test_chunking_splits_large_messages(guardrails: Guardrails) -> None:
    orchestrator = ConversationalIntakeOrchestrator(
        guardrails=guardrails,
        prompt_template="prompt",
        audit_logger=AuditLogger([]),
        chat_client=FakeClient(responses=[]),
    )

    chunks = orchestrator._chunk_messages(["word " * 100])
    assert len(chunks) > 1


@pytest.mark.asyncio
async def test_merge_dedupes_and_keeps_highest_confidence(guardrails: Guardrails) -> None:
    responses = [
        (
            {
                "symptoms": [
                    {
                        "value": "headache",
                        "confidence": 0.8,
                        "source_excerpt": "I have a headache",
                    }
                ],
                "medications": [],
                "allergies": [],
                "history": [],
            },
            100,
        ),
        (
            {
                "symptoms": [
                    {
                        "value": "Headache",
                        "confidence": 0.9,
                        "source_excerpt": "still headache",
                    }
                ],
                "medications": [],
                "allergies": [],
                "history": [],
            },
            100,
        ),
    ]

    orchestrator = ConversationalIntakeOrchestrator(
        guardrails=guardrails,
        prompt_template="prompt",
        audit_logger=AuditLogger([]),
        chat_client=FakeClient(responses=responses),
    )

    result = await orchestrator.extract(
        appointment_id="apt-1",
        conversation_id="conv-1",
        patient_messages=["I have headache", "Still headache today"],
    )

    assert result.status == "ok"
    assert len(result.suggestions.symptoms) == 1
    assert result.suggestions.symptoms[0].confidence == 0.9


@pytest.mark.asyncio
async def test_timeout_returns_fallback_state(guardrails: Guardrails) -> None:
    orchestrator = ConversationalIntakeOrchestrator(
        guardrails=guardrails,
        prompt_template="prompt",
        audit_logger=AuditLogger([]),
        chat_client=TimeoutClient(),
    )

    result = await orchestrator.extract(
        appointment_id="apt-1",
        conversation_id="conv-1",
        patient_messages=["message"],
    )

    assert result.status == "timeout"
    assert result.manual_form_cta == "Use Manual Form"


@pytest.mark.asyncio
async def test_schema_invalid_output_returns_rephrase(guardrails: Guardrails) -> None:
    bad_payload = ({"unexpected": []}, 100)
    orchestrator = ConversationalIntakeOrchestrator(
        guardrails=guardrails,
        prompt_template="prompt",
        audit_logger=AuditLogger([]),
        chat_client=FakeClient(responses=[bad_payload]),
    )

    result = await orchestrator.extract(
        appointment_id="apt-1",
        conversation_id="conv-1",
        patient_messages=["message"],
    )

    assert result.status == "needs_rephrase"
    assert result.suggestions == IntakeExtractionResult()
