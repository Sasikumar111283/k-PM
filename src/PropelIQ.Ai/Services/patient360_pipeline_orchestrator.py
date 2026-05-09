from __future__ import annotations

from pathlib import Path

from Schemas.medical_code_suggestion_schema import (
    ClinicalCodeSuggestionRequest,
    ClinicalCodeSuggestionResponse,
)
from Services.clinical_code_classifier_service import ClinicalCodeClassifierService


class Patient360PipelineOrchestrator:
    def __init__(self, classifier: ClinicalCodeClassifierService) -> None:
        self._classifier = classifier

    @staticmethod
    def from_disk(base_path: Path) -> "Patient360PipelineOrchestrator":
        classifier = ClinicalCodeClassifierService.from_disk(base_path)
        return Patient360PipelineOrchestrator(classifier=classifier)

    async def generate_code_suggestions(
        self,
        request: ClinicalCodeSuggestionRequest,
    ) -> ClinicalCodeSuggestionResponse:
        return await self._classifier.generate(request)
