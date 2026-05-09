from __future__ import annotations

import json
import logging
import sys
from typing import Any

import httpx

from Schemas.inference_audit_event_schema import InferenceAuditEvent, SchemaFailureDebugEvent


class InferenceAuditPublisher:
    def __init__(
        self,
        logger_name: str = "propeliq.ai.audit",
        sink_endpoint: str | None = None,
        sink_timeout_seconds: int = 2,
    ) -> None:
        self._logger = logging.getLogger(logger_name)
        self._sink_endpoint = sink_endpoint.strip() if sink_endpoint else None
        self._sink_timeout_seconds = max(1, sink_timeout_seconds)

    def publish_event(self, event: InferenceAuditEvent) -> None:
        payload = event.model_dump(mode="json")
        self._publish_payload(payload, level="info")

    def publish_schema_failure_debug(self, event: SchemaFailureDebugEvent) -> None:
        payload = event.model_dump(mode="json")
        self._publish_payload(payload, level="debug")

    def _publish_payload(self, payload: dict[str, Any], level: str) -> None:
        try:
            line = json.dumps(payload, ensure_ascii=True)
            if level == "debug":
                self._logger.debug(line)
            elif level == "error":
                self._logger.error(line)
            else:
                self._logger.info(line)

            if self._sink_endpoint:
                with httpx.Client(timeout=self._sink_timeout_seconds) as client:
                    response = client.post(self._sink_endpoint, json=payload)
                    response.raise_for_status()
        except Exception as exc:  # noqa: BLE001
            fallback = {
                "event": "ai.audit.publish_failed",
                "reason": str(exc),
                "payload": payload,
            }
            print(json.dumps(fallback, ensure_ascii=True), file=sys.stderr)
