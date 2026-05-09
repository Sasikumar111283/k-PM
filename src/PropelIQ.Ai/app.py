from __future__ import annotations

import logging
from contextlib import asynccontextmanager
from pathlib import Path

from fastapi import FastAPI

from Routes.clinical_code_suggestions import router as clinical_code_suggestions_router
from Routes.clinical_data_aggregation import router as clinical_data_aggregation_router
from Routes.clinical_document_processing import router as clinical_document_processing_router
from Routes.conversational_intake import router as conversational_intake_router
from Services.model_artifact_integrity_validator import ModelArtifactIntegrityValidator


_startup_logger = logging.getLogger("propeliq.ai.startup")


@asynccontextmanager
async def lifespan(app: FastAPI):
    base_path = Path(__file__).resolve().parent
    validator = ModelArtifactIntegrityValidator.from_guardrails(base_path)
    validation_result = validator.validate_or_manual_mode()

    app.state.ai_manual_mode = validation_result.manual_mode
    app.state.ai_manual_mode_reason = validation_result.reason

    if validation_result.manual_mode:
        _startup_logger.critical(
            "AI sidecar started in manual mode due to model integrity check failure. reason=%s",
            validation_result.reason,
        )
    else:
        _startup_logger.info("AI sidecar model integrity validation passed.")

    yield


app = FastAPI(
    title="PropelIQ AI Sidecar",
    version="0.1.0",
    lifespan=lifespan,
)

app.include_router(conversational_intake_router)
app.include_router(clinical_document_processing_router)
app.include_router(clinical_data_aggregation_router)
app.include_router(clinical_code_suggestions_router)


@app.get("/health")
async def health() -> dict[str, str]:
    return {"status": "ok"}
