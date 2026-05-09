from __future__ import annotations

from Schemas.document_extraction_schema import ClinicalDataPointCandidate


def build_processing_run_context(
    *,
    request_id: str,
    document_id: str,
    patient_id: str,
    fields: list[ClinicalDataPointCandidate],
) -> dict[str, object]:
    citations = [
        {
            "category": field.category,
            "field_name": field.field_name,
            "source_document_id": document_id,
            "extracted_text_snippet": field.source_excerpt,
        }
        for field in fields
        if field.category in {"Diagnosis"}
    ]

    return {
        "processing_run_id": request_id,
        "document_id": document_id,
        "patient_id": patient_id,
        "source_citation_count": len(citations),
        "source_citations": citations,
    }
