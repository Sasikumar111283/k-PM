from __future__ import annotations

import hashlib
import math
import re
from dataclasses import dataclass
from datetime import datetime

from Schemas.clinical_similarity_schema import ClinicalSimilarityCandidate


@dataclass(slots=True)
class EmbeddingConfig:
    model_name: str
    vector_size: int
    max_text_chars: int


class ClinicalEmbeddingService:
    _TOKEN_PATTERN = re.compile(r"[a-z0-9]+", re.IGNORECASE)

    def __init__(self, config: EmbeddingConfig) -> None:
        self._config = config
        self._nlp = None

    def normalize_candidate_text(self, candidate: ClinicalSimilarityCandidate) -> str:
        observed_at = ""
        if candidate.observed_at_utc is not None:
            observed_at = candidate.observed_at_utc.date().isoformat()

        normalized = (
            f"category={candidate.category};"
            f"field={candidate.field_name.strip().lower()};"
            f"value={candidate.field_value.strip().lower()};"
            f"observed_at={observed_at}"
        )
        return normalized[: self._config.max_text_chars]

    def _ensure_nlp(self):
        if self._nlp is not None:
            return self._nlp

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

    def _normalize_vector(self, vector: list[float]) -> list[float]:
        norm = math.sqrt(sum(value * value for value in vector))
        if norm <= 0.0:
            return vector
        return [value / norm for value in vector]

    def _hash_embedding(self, text: str) -> list[float]:
        vector = [0.0] * self._config.vector_size
        tokens = self._TOKEN_PATTERN.findall(text.lower())

        if not tokens:
            return vector

        for token in tokens:
            digest = hashlib.sha256(token.encode("utf-8")).digest()
            index = int.from_bytes(digest[0:4], byteorder="big", signed=False) % self._config.vector_size
            direction = 1.0 if digest[4] % 2 == 0 else -1.0
            weight = 1.0 + (digest[5] / 255.0)
            vector[index] += direction * weight

        return self._normalize_vector(vector)

    def _spacy_embedding(self, text: str) -> list[float] | None:
        nlp = self._ensure_nlp()
        if nlp is None:
            return None

        try:
            doc = nlp(text)
        except Exception:
            return None

        if doc.vector_norm == 0 or len(doc.vector) == 0:
            return None

        values = [float(entry) for entry in doc.vector]
        if len(values) >= self._config.vector_size:
            return self._normalize_vector(values[: self._config.vector_size])

        padded = values + ([0.0] * (self._config.vector_size - len(values)))
        return self._normalize_vector(padded)

    def embed_texts(self, texts: list[str]) -> tuple[list[list[float]], bool]:
        vectors: list[list[float]] = []
        fallback_applied = False

        for text in texts:
            vector = self._spacy_embedding(text)
            if vector is None:
                vector = self._hash_embedding(text)
                fallback_applied = True
            vectors.append(vector)

        return vectors, fallback_applied

    @staticmethod
    def cosine_similarity(left: list[float], right: list[float]) -> float:
        if not left or not right:
            return 0.0

        length = min(len(left), len(right))
        dot = 0.0
        left_norm = 0.0
        right_norm = 0.0
        for index in range(length):
            lv = left[index]
            rv = right[index]
            dot += lv * rv
            left_norm += lv * lv
            right_norm += rv * rv

        if left_norm <= 0.0 or right_norm <= 0.0:
            return 0.0

        return dot / (math.sqrt(left_norm) * math.sqrt(right_norm))

    @staticmethod
    def most_recent_data_point(left: ClinicalSimilarityCandidate, right: ClinicalSimilarityCandidate) -> tuple[str, str]:
        left_at = left.observed_at_utc or datetime.min
        right_at = right.observed_at_utc or datetime.min

        if left_at > right_at:
            return left.data_point_id, right.data_point_id

        if right_at > left_at:
            return right.data_point_id, left.data_point_id

        if left.data_point_id <= right.data_point_id:
            return left.data_point_id, right.data_point_id

        return right.data_point_id, left.data_point_id
