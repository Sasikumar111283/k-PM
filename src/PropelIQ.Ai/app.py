from __future__ import annotations

from contextlib import asynccontextmanager

from fastapi import FastAPI

from Routes.conversational_intake import router as conversational_intake_router


@asynccontextmanager
async def lifespan(_: FastAPI):
    # Reserved for future warm-up (model checks, health probes).
    yield


app = FastAPI(
    title="PropelIQ AI Sidecar",
    version="0.1.0",
    lifespan=lifespan,
)

app.include_router(conversational_intake_router)


@app.get("/health")
async def health() -> dict[str, str]:
    return {"status": "ok"}
