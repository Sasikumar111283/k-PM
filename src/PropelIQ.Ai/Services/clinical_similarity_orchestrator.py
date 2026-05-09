from __future__ import annotations

import hashlib
from dataclasses import dataclass
from pathlib import Path

import yaml
from pydantic import ValidationError

from Schemas.inference_audit_event_schema import InferenceAuditEvent
from Schemas.clinical_similarity_schema import (
    ClinicalSimilarityCandidate,
    ClinicalSimilarityPairResult,
    ClinicalSimilarityScoringRequest,
    ClinicalSimilarityScoringResponse,
)
from Services.audit_logger import AuditLogger
from Services.clinical_embedding_service import ClinicalEmbeddingService, EmbeddingConfig


@dataclass(slots=True)
class SimilarityGuardrails:
    token_budget: int
    chunk_size: int
    duplicate_threshold: float
    possible_duplicate_min_threshold: float
    possible_duplicate_max_threshold: float
    model_name: str
    model_version: str
    vector_size: int
    max_text_chars: int
    retry_safe_message: str
    manual_review_message: str


class ClinicalSimilarityOrchestrator:
    def __init__(
        self,
        guardrails: SimilarityGuardrails,
        prompt_template: str,
        audit_logger: AuditLogger,
        embedding_service: ClinicalEmbeddingService,
    ) -> None:
        self._guardrails = guardrails
        self._prompt_template = prompt_template
        self._audit_logger = audit_logger
        self._embedding_service = embedding_service

    @staticmethod
    def from_disk(base_path: Path) -> "ClinicalSimilarityOrchestrator":
        guardrails_path = base_path / "Configuration" / "aggregation_similarity_guardrails.yaml"
        prompt_path = base_path / "Prompts" / "clinical_similarity_scoring.md"
        audit_guardrails_path = base_path / "Configuration" / "inference_audit_guardrails.yaml"

        config = yaml.safe_load(guardrails_path.read_text(encoding="utf-8"))
        audit_config = yaml.safe_load(audit_guardrails_path.read_text(encoding="utf-8")) if audit_guardrails_path.exists() else {}
        prompt_template = prompt_path.read_text(encoding="utf-8")

        audit_settings = audit_config.get("audit", {})
        publisher_settings = audit_config.get("publisher", {})
        model_settings = audit_config.get("model", {})

        guardrails = SimilarityGuardrails(
            token_budget=int(config["limits"]["token_budget"]),
            chunk_size=int(config["limits"]["chunk_size"]),
            duplicate_threshold=float(config["thresholds"]["duplicate_min"]),
            possible_duplicate_min_threshold=float(config["thresholds"]["possible_duplicate_min"]),
            possible_duplicate_max_threshold=float(config["thresholds"]["possible_duplicate_max"]),
            model_name=str(config["embedding"]["model_name"]),
            model_version=str(config["embedding"].get("model_version") or model_settings.get("version") or "pinned"),
            vector_size=int(config["embedding"]["vector_size"]),
            max_text_chars=int(config["embedding"]["max_text_chars"]),
            retry_safe_message=str(config["fallback"]["retry_safe_message"]),
            manual_review_message=str(config["fallback"]["manual_review_message"]),
        )

        return ClinicalSimilarityOrchestrator(
            guardrails=guardrails,
            prompt_template=prompt_template,
            audit_logger=AuditLogger(
                redact_patterns=list(config["audit"]["redact_patterns"]),
                phi_fields=list(audit_settings.get("phi_fields", [])),
                logger_name=str(publisher_settings.get("logger_name", "propeliq.ai.audit")),
                sink_endpoint=str(publisher_settings.get("sink_endpoint", "")).strip() or None,
                sink_timeout_seconds=int(publisher_settings.get("sink_timeout_seconds", 2)),
            ),
            embedding_service=ClinicalEmbeddingService(
                EmbeddingConfig(
                    model_name=guardrails.model_name,
                    vector_size=guardrails.vector_size,
                    max_text_chars=guardrails.max_text_chars,
                )
            ),
        )

    def _estimate_tokens(self, text: str) -> int:
        words = text.split()
        return max(1, int(len(words) * 1.3))

    def _truncate_texts_to_budget(self, texts: list[str]) -> tuple[list[str], int]:
        remaining = self._guardrails.token_budget
        total_tokens = 0
        bounded: list[str] = []

        for text in texts:
            estimated = self._estimate_tokens(text)
            if remaining > 0 and estimated <= remaining:
                bounded.append(text)
                remaining -= estimated
                total_tokens += estimated
                continue

            if remaining <= 0:
                bounded.append("")
                continue

            max_words = max(1, int(remaining / 1.3))
            truncated = " ".join(text.split()[:max_words])
            bounded.append(truncated)
            total_tokens += remaining
            remaining = 0

        return bounded, total_tokens

    def _classify(self, score: float) -> str:
        if score >= self._guardrails.duplicate_threshold:
            return "duplicate"

        if self._guardrails.possible_duplicate_min_threshold <= score <= self._guardrails.possible_duplicate_max_threshold:
            return "possible_duplicate"

        return "distinct"

    def _pairs_for_category(
        self,
        category_items: list[ClinicalSimilarityCandidate],
        vectors_by_id: dict[str, list[float]],
    ) -> tuple[list[ClinicalSimilarityPairResult], int, int, int, int]:
        sorted_items = sorted(
            category_items,
            key=lambda item: (
                item.observed_at_utc.isoformat() if item.observed_at_utc else "0001-01-01T00:00:00",
                item.data_point_id,
            ),
            reverse=True,
        )
        if len(sorted_items) < 2:
            return ([], 0, 0, 0, 0)

        pairs: list[ClinicalSimilarityPairResult] = []
        duplicate_count = 0
        possible_count = 0
        distinct_count = 0
        chunks_processed = 0

        for start in range(0, len(sorted_items), self._guardrails.chunk_size):
            left_chunk = sorted_items[start : start + self._guardrails.chunk_size]
            chunks_processed += 1

            for right_start in range(start, len(sorted_items), self._guardrails.chunk_size):
                right_chunk = sorted_items[right_start : right_start + self._guardrails.chunk_size]

                for left_index, left in enumerate(left_chunk):
                    right_begin = left_index + 1 if right_start == start else 0
                    for right in right_chunk[right_begin:]:
                        left_vector = vectors_by_id.get(left.data_point_id, [])
                        right_vector = vectors_by_id.get(right.data_point_id, [])
                        score = ClinicalEmbeddingService.cosine_similarity(left_vector, right_vector)
                        classification = self._classify(score)

                        canonical = None
                        duplicate = None
                        if classification == "duplicate":
                            canonical, duplicate = ClinicalEmbeddingService.most_recent_data_point(left, right)
                            duplicate_count += 1
                        elif classification == "possible_duplicate":
                            possible_count += 1
                        else:
                            distinct_count += 1

                        pairs.append(
                            ClinicalSimilarityPairResult(
                                category=left.category,
                                left_data_point_id=left.data_point_id,
                                right_data_point_id=right.data_point_id,
                                left_source_document_id=left.source_document_id,
                                right_source_document_id=right.source_document_id,
                                cosine_similarity=round(score, 6),
                                classification=classification,
                                canonical_data_point_id=canonical,
                                duplicate_data_point_id=duplicate,
                                compared_in_chunk=(start // self._guardrails.chunk_size) + 1,
                            )
                        )

        return (pairs, duplicate_count, possible_count, distinct_count, chunks_processed)

    async def score_duplicates(
        self,
        request: ClinicalSimilarityScoringRequest,
    ) -> ClinicalSimilarityScoringResponse:
        normalized_text_by_id: dict[str, str] = {}
        for candidate in request.candidates:
            normalized_text_by_id[candidate.data_point_id] = self._embedding_service.normalize_candidate_text(candidate)

        bounded_texts, token_usage = self._truncate_texts_to_budget(list(normalized_text_by_id.values()))
        if token_usage >= self._guardrails.token_budget:
            self._audit_logger.log_error(
                event_name="ai.similarity.token_budget_applied",
                message="Similarity input text truncated to token budget.",
                metadata={
                    "request_id": request.request_id,
                    "patient_id": request.patient_id,
                    "token_budget": self._guardrails.token_budget,
                },
            )

        candidate_ids = list(normalized_text_by_id.keys())
        vectors, fallback_applied = self._embedding_service.embed_texts(bounded_texts)
        vectors_by_id = {candidate_ids[index]: vector for index, vector in enumerate(vectors)}

        by_category: dict[str, list[ClinicalSimilarityCandidate]] = {}
        for candidate in request.candidates:
            by_category.setdefault(candidate.category, []).append(candidate)

        results: list[ClinicalSimilarityPairResult] = []
        duplicate_count = 0
        possible_count = 0
        distinct_count = 0
        chunks_processed = 0

        for category in ["Vital", "Medication", "Diagnosis", "Allergy"]:
            items = by_category.get(category, [])
            category_results, category_dup, category_possible, category_distinct, category_chunks = self._pairs_for_category(
                items,
                vectors_by_id,
            )
            results.extend(category_results)
            duplicate_count += category_dup
            possible_count += category_possible
            distinct_count += category_distinct
            chunks_processed += category_chunks

        raw_response = {
            "status": "completed",
            "code": "SIMILARITY_SCORING_COMPLETED",
            "message": "Similarity scoring completed for provided candidates.",
            "patient_id": request.patient_id,
            "validation_passed": True,
            "fallback_applied": fallback_applied,
            "embedding_model": self._guardrails.model_name,
            "token_usage": token_usage,
            "chunk_size": self._guardrails.chunk_size,
            "chunks_processed": chunks_processed,
            "duplicate_threshold": self._guardrails.duplicate_threshold,
            "possible_duplicate_min_threshold": self._guardrails.possible_duplicate_min_threshold,
            "possible_duplicate_max_threshold": self._guardrails.possible_duplicate_max_threshold,
            "duplicate_count": duplicate_count,
            "possible_duplicate_count": possible_count,
            "distinct_count": distinct_count,
            "results": [item.model_dump() for item in results],
        }

        try:
            response = ClinicalSimilarityScoringResponse.model_validate(raw_response)
        except ValidationError:
            self._audit_logger.log_schema_failure_debug(
                model_name=self._guardrails.model_name,
                model_version=self._guardrails.model_version,
                correlation_id=request.request_id,
                patient_reference=request.patient_id,
                redacted_output_representation=raw_response,
                metadata={
                    "request_id": request.request_id,
                    "patient_id": request.patient_id,
                    "reason": "Schema-invalid similarity output discarded.",
                },
            )
            return ClinicalSimilarityScoringResponse(
                status="manual_review_required",
                code="SIMILARITY_SCHEMA_VALIDATION_FAILED",
                message=self._guardrails.manual_review_message,
                patient_id=request.patient_id,
                validation_passed=False,
                fallback_applied=fallback_applied,
                embedding_model=self._guardrails.model_name,
                token_usage=token_usage,
                chunk_size=self._guardrails.chunk_size,
                chunks_processed=chunks_processed,
                duplicate_threshold=self._guardrails.duplicate_threshold,
                possible_duplicate_min_threshold=self._guardrails.possible_duplicate_min_threshold,
                possible_duplicate_max_threshold=self._guardrails.possible_duplicate_max_threshold,
                duplicate_count=0,
                possible_duplicate_count=0,
                distinct_count=0,
                results=[],
            )

        confidence_scores = {
            "duplicate_ratio": round(duplicate_count / max(1, len(results)), 4),
            "possible_duplicate_ratio": round(possible_count / max(1, len(results)), 4),
            "distinct_ratio": round(distinct_count / max(1, len(results)), 4),
        }

        self._audit_logger.log_inference_event(
            InferenceAuditEvent(
                event_name="ai.similarity.completed",
                model_name=self._guardrails.model_name,
                model_version=self._guardrails.model_version,
                schema_validation_result="pass",
                token_counts={
                    "input_tokens": token_usage,
                    "output_tokens": 0,
                    "total_tokens": token_usage,
                },
                field_mappings={
                    "candidate_count": len(request.candidates),
                    "pair_count": len(results),
                    "duplicate_count": duplicate_count,
                    "possible_duplicate_count": possible_count,
                    "distinct_count": distinct_count,
                },
                confidence_scores=confidence_scores,
                redacted_prompt_representation=self._prompt_template[:200],
                redacted_output_representation={
                    "status": response.status,
                    "results_count": len(response.results),
                },
                correlation_id=request.request_id,
                patient_reference=request.patient_id,
                metadata={
                    "request_id": request.request_id,
                    "patient_id": request.patient_id,
                    "candidate_count": len(request.candidates),
                    "chunks_processed": chunks_processed,
                    "duplicate_count": duplicate_count,
                    "possible_duplicate_count": possible_count,
                    "distinct_count": distinct_count,
                    "payload_hash": hashlib.sha256(
                        "|".join(sorted(normalized_text_by_id.values())).encode("utf-8")
                    ).hexdigest()[:16],
                },
            )
        )

        return response
