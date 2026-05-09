from __future__ import annotations

import re
from dataclasses import dataclass


@dataclass(slots=True)
class ClinicalNlpConfig:
    model_name: str
    max_items_per_category: int


class ClinicalNlpMapper:
    _BP_PATTERN = re.compile(r"\b(?:blood pressure|bp)\s*[:\-]?\s*(\d{2,3}/\d{2,3})\b", re.IGNORECASE)
    _WEIGHT_PATTERN = re.compile(r"\bweight\s*[:\-]?\s*(\d{2,3}(?:\.\d+)?)\s*(kg|lb|lbs)\b", re.IGNORECASE)
    _HEIGHT_PATTERN = re.compile(r"\bheight\s*[:\-]?\s*(\d{2,3}(?:\.\d+)?)\s*(cm|in|inch|inches)\b", re.IGNORECASE)
    _TEMP_PATTERN = re.compile(r"\b(?:temperature|temp)\s*[:\-]?\s*(\d{2,3}(?:\.\d+)?)\s*(f|c|\u00b0f|\u00b0c)\b", re.IGNORECASE)
    _MEDICATION_PATTERN = re.compile(r"\bmedications?\s*[:\-]\s*([^\n\.]+)", re.IGNORECASE)
    _DIAGNOSIS_PATTERN = re.compile(r"\bdiagnos(?:is|es)\s*[:\-]\s*([^\n\.]+)", re.IGNORECASE)
    _ALLERGY_PATTERN = re.compile(r"\ballerg(?:y|ies)\s*[:\-]\s*([^\n\.]+)", re.IGNORECASE)

    def __init__(self, config: ClinicalNlpConfig, prompt_template: str) -> None:
        self._config = config
        self._prompt_template = prompt_template
        self._nlp = None

    def _ensure_nlp(self):
        if self._nlp is not None:
            return self._nlp

        try:
            import medspacy
            self._nlp = medspacy.load()
            return self._nlp
        except Exception:
            self._nlp = None

        try:
            import spacy
        except Exception:
            self._nlp = None
            return None

        try:
            self._nlp = spacy.load(self._config.model_name)
        except Exception:
            self._nlp = None

        return self._nlp

    def _append_candidate(
        self,
        bucket: list[dict[str, object]],
        category: str,
        field_name: str,
        field_value: str,
        confidence: float,
        source_excerpt: str,
    ) -> None:
        if len(bucket) >= self._config.max_items_per_category:
            return

        bucket.append(
            {
                "category": category,
                "field_name": field_name,
                "field_value": field_value.strip(),
                "confidence": confidence,
                "source_excerpt": source_excerpt.strip()[:1000],
            }
        )

    def _extract_vitals(self, text: str) -> list[dict[str, object]]:
        items: list[dict[str, object]] = []

        for match in self._BP_PATTERN.finditer(text):
            self._append_candidate(items, "Vital", "BloodPressure", match.group(1), 0.92, match.group(0))

        for match in self._WEIGHT_PATTERN.finditer(text):
            value = f"{match.group(1)} {match.group(2)}"
            self._append_candidate(items, "Vital", "Weight", value, 0.9, match.group(0))

        for match in self._HEIGHT_PATTERN.finditer(text):
            value = f"{match.group(1)} {match.group(2)}"
            self._append_candidate(items, "Vital", "Height", value, 0.9, match.group(0))

        for match in self._TEMP_PATTERN.finditer(text):
            value = f"{match.group(1)} {match.group(2)}"
            self._append_candidate(items, "Vital", "Temperature", value, 0.88, match.group(0))

        return items

    def _extract_line_values(
        self,
        pattern: re.Pattern[str],
        category: str,
        field_name: str,
        text: str,
        confidence: float,
    ) -> list[dict[str, object]]:
        items: list[dict[str, object]] = []
        for match in pattern.finditer(text):
            for raw_value in match.group(1).split(","):
                value = raw_value.strip()
                if not value:
                    continue
                self._append_candidate(items, category, field_name, value, confidence, match.group(0))
        return items

    def _extract_with_spacy(self, text: str) -> tuple[list[dict[str, object]], list[dict[str, object]], list[dict[str, object]]]:
        nlp = self._ensure_nlp()
        if nlp is None:
            return ([], [], [])

        doc = nlp(text)
        diagnoses: list[dict[str, object]] = []
        medications: list[dict[str, object]] = []
        allergies: list[dict[str, object]] = []

        for ent in doc.ents:
            label = ent.label_.upper()
            snippet = ent.sent.text if ent.sent is not None else ent.text
            if label in {"DISEASE", "PROBLEM", "CONDITION", "DX"}:
                self._append_candidate(diagnoses, "Diagnosis", "Diagnosis", ent.text, 0.8, snippet)
            elif label in {"DRUG", "MEDICATION", "CHEMICAL"}:
                self._append_candidate(medications, "Medication", "Medication", ent.text, 0.8, snippet)
            elif label in {"ALLERGY", "ALLERGEN"}:
                self._append_candidate(allergies, "Allergy", "Allergy", ent.text, 0.8, snippet)

        return (diagnoses, medications, allergies)

    def _dedupe(self, items: list[dict[str, object]]) -> list[dict[str, object]]:
        best_by_key: dict[str, dict[str, object]] = {}
        for item in items:
            key = f"{item['category']}|{item['field_name']}|{str(item['field_value']).lower()}"
            existing = best_by_key.get(key)
            if existing is None or float(item["confidence"]) > float(existing["confidence"]):
                best_by_key[key] = item
        return list(best_by_key.values())

    def map(self, text: str) -> dict[str, list[dict[str, object]]]:
        vitals = self._extract_vitals(text)
        medications = self._extract_line_values(
            self._MEDICATION_PATTERN,
            "Medication",
            "Medication",
            text,
            0.78,
        )
        diagnoses = self._extract_line_values(
            self._DIAGNOSIS_PATTERN,
            "Diagnosis",
            "Diagnosis",
            text,
            0.78,
        )
        allergies = self._extract_line_values(
            self._ALLERGY_PATTERN,
            "Allergy",
            "Allergy",
            text,
            0.78,
        )

        spacy_diagnoses, spacy_medications, spacy_allergies = self._extract_with_spacy(text)
        diagnoses.extend(spacy_diagnoses)
        medications.extend(spacy_medications)
        allergies.extend(spacy_allergies)

        return {
            "vitals": self._dedupe(vitals),
            "medications": self._dedupe(medications),
            "diagnoses": self._dedupe(diagnoses),
            "allergies": self._dedupe(allergies),
        }
