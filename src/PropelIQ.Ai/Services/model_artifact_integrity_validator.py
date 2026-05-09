from __future__ import annotations

import hashlib
import logging
from dataclasses import dataclass
from pathlib import Path

import yaml


@dataclass(slots=True)
class ModelIntegrityValidationResult:
    manual_mode: bool
    reason: str | None = None


class ModelArtifactIntegrityValidator:
    def __init__(
        self,
        base_path: Path,
        manifest_relative_path: str = "Configuration/model_artifact_manifest.yaml",
    ) -> None:
        self._base_path = base_path
        self._manifest_path = base_path / manifest_relative_path
        self._logger = logging.getLogger("propeliq.ai.integrity")

    @classmethod
    def from_guardrails(cls, base_path: Path) -> "ModelArtifactIntegrityValidator":
        guardrails_path = base_path / "Configuration" / "inference_audit_guardrails.yaml"
        if not guardrails_path.exists():
            return cls(base_path=base_path)

        config = yaml.safe_load(guardrails_path.read_text(encoding="utf-8"))
        integrity = config.get("integrity", {})
        manifest_relative_path = str(integrity.get("manifest_path", "Configuration/model_artifact_manifest.yaml"))
        return cls(base_path=base_path, manifest_relative_path=manifest_relative_path)

    def validate_or_manual_mode(self) -> ModelIntegrityValidationResult:
        try:
            if not self._manifest_path.exists():
                reason = f"Model artifact manifest missing: {self._manifest_path}"
                self._logger.critical(reason)
                return ModelIntegrityValidationResult(manual_mode=True, reason=reason)

            manifest = yaml.safe_load(self._manifest_path.read_text(encoding="utf-8"))
            artifacts = manifest.get("artifacts", [])

            if not artifacts:
                reason = "Model artifact manifest contains no artifacts to validate"
                self._logger.critical(reason)
                return ModelIntegrityValidationResult(manual_mode=True, reason=reason)

            for entry in artifacts:
                relative_path = str(entry.get("path", "")).strip()
                expected_hash = str(entry.get("sha256", "")).strip().lower()
                if not relative_path or not expected_hash:
                    reason = f"Malformed manifest entry: {entry}"
                    self._logger.critical(reason)
                    return ModelIntegrityValidationResult(manual_mode=True, reason=reason)

                target = self._base_path / relative_path
                if not target.exists():
                    reason = f"Model artifact missing: {target}"
                    self._logger.critical(reason)
                    return ModelIntegrityValidationResult(manual_mode=True, reason=reason)

                actual_hash = hashlib.sha256(target.read_bytes()).hexdigest().lower()
                if actual_hash != expected_hash:
                    reason = f"Model artifact hash mismatch: {relative_path}"
                    self._logger.critical(reason)
                    return ModelIntegrityValidationResult(manual_mode=True, reason=reason)

            return ModelIntegrityValidationResult(manual_mode=False, reason=None)
        except Exception as exc:  # noqa: BLE001
            reason = f"Model integrity validation failure: {exc}"
            self._logger.critical(reason)
            return ModelIntegrityValidationResult(manual_mode=True, reason=reason)
