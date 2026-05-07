---
title: "Task 001 – PDF OCR/NLP Extraction and Schema Guardrails"
task_id: "task_001"
story_id: "us_035"
epic: "EP-006"
layer: "AI"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_035 — AI Document Processing Pipeline (OCR + NLP Extraction)
- **Story Location:** .propel/context/tasks/EP-006/us_035/us_035.md
- **Acceptance Criteria:**
  - AC-1: Pipeline attempts Apache Tika 2.x first for text-extractable PDFs.
  - AC-2: If text extraction fails, Tesseract OCR 5.x is applied; double-failure returns pipeline-safe failed output for manual review.
  - AC-3: FastAPI NLP sidecar extracts vitals, diagnoses, medications, and allergies with field-level confidence scores.
  - AC-5: Schema-invalid NLP output is discarded, logged at ERROR level with raw model output for debugging, and no corrupt data is persisted.
- **Requirement Tags:** FR-035, AIR-002, TR-005, TR-006, NFR-004
- **Edge Cases:**
  - If the FastAPI NLP sidecar process dependencies fail to load or the service is unavailable, callers receive a retry-safe failure response instead of partial extraction output.
  - If a PDF contains content for multiple patients, Phase 1 extraction still returns data points for the uploading patient only and does not attempt cross-patient attribution.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | No |
| **Figma URL** | N/A |
| **Wireframe Status** | N/A |
| **Wireframe Type** | N/A |
| **Wireframe Path/URL** | N/A |
| **Screen Spec** | N/A |
| **UXR Requirements** | N/A |
| **Design Tokens** | N/A |

> AI extraction task only. Status rendering and patient-facing messaging are handled by adjacent stories.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| AI Service | FastAPI NLP sidecar | Python 3.11+ |
| OCR | Tesseract | 5.x |
| PDF Text Extraction | Apache Tika | 2.x |
| NLP | medspaCy + spaCy `en_core_sci_lg` | Current compatible release |
| API Contract | HTTP JSON + schema validation | Project standard |
| Observability | Redacted AI error and extraction logging | Project standard |
| Backend Consumer | ASP.NET Core + Hangfire | .NET 8 LTS |
| Mobile | N/A | N/A |

> The extraction flow should remain deterministic and non-generative: identify structured fields from document text rather than synthesizing narrative responses.

## AI References (AI Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **AI Impact** | Yes |
| **AIR Requirements** | AIR-002 |
| **AI Pattern** | Hybrid |
| **Prompt Template Path** | src/PropelIQ.Ai/Prompts/clinical_document_extraction.md |
| **Guardrails Config** | src/PropelIQ.Ai/Configuration/document_processing_guardrails.yaml |
| **Model Provider** | N/A |

> This task uses deterministic OCR and NLP extraction with schema validation; any auxiliary model-driven scoring must remain internal and fully validated before response emission.

### **CRITICAL: AI Implementation Requirement (AI Tasks Only)**
**IF AI Impact = Yes:**
- **MUST** reference prompt templates from Prompt Template Path during implementation
- **MUST** implement guardrails for input sanitization and output validation
- **MUST** enforce token budget limits per AIR-O01 requirements
- **MUST** implement fallback logic for low-confidence responses
- **MUST** log all prompts/responses for audit (redact PII)
- **MUST** handle model failures gracefully (timeout, rate limit, 5xx errors)

## Mobile References (Mobile Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **Mobile Impact** | No |
| **Platform Target** | N/A |
| **Min OS Version** | N/A |
| **Mobile Framework** | N/A |

## Task Overview
Implement the AI-side document extraction pipeline so queued clinical PDFs can be converted into validated structured medical facts for backend persistence. The pipeline must attempt Apache Tika text extraction first, fall back to Tesseract OCR for scanned PDFs, run clinical NLP over extracted text, attach confidence scores per field, and reject schema-invalid output without crashing downstream workers.

This task owns extraction orchestration inside the FastAPI sidecar, schema validation, OCR fallback behavior, and extraction-grade AI telemetry.

## Dependent Tasks
- **EP-006/us_034/task_001** — Mandatory — uploaded `ClinicalDocument` records and queued state.
- **EP-DATA-I/us_009** — Mandatory — `PatientClinicalDataPoint` schema.
- **EP-TECH/us_005** — Recommended — FastAPI sidecar hosting baseline.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Ai/Routes/clinical_document_processing.py | FastAPI endpoint for document extraction requests |
| CREATE | src/PropelIQ.Ai/Services/document_processing_orchestrator.py | Tika-first, OCR-fallback, NLP orchestration |
| CREATE | src/PropelIQ.Ai/Services/tika_text_extractor.py | Apache Tika wrapper for text-extractable PDFs |
| CREATE | src/PropelIQ.Ai/Services/tesseract_ocr_service.py | OCR fallback for scanned documents |
| CREATE | src/PropelIQ.Ai/Services/clinical_nlp_mapper.py | medspaCy/spaCy entity extraction and category mapping |
| CREATE | src/PropelIQ.Ai/Schemas/document_extraction_schema.py | Strict extraction output schema with confidence fields |
| CREATE | src/PropelIQ.Ai/Prompts/clinical_document_extraction.md | Extraction prompt/config reference for structured mapping |
| CREATE | src/PropelIQ.Ai/Configuration/document_processing_guardrails.yaml | Validation, timeout, confidence, and failure thresholds |
| MODIFY | src/PropelIQ.Ai/Services/audit_logger.py | Add redacted extraction failure and schema validation logs |
| MODIFY | src/PropelIQ.Ai/app.py | Register clinical document processing route and middleware |

## Implementation Plan
1. Add a FastAPI extraction route that accepts document metadata and storage access context from the backend worker.
2. Attempt Apache Tika extraction first and detect empty or unusable text output as OCR-fallback condition.
3. Run Tesseract OCR when Tika cannot produce usable text and normalize OCR text before NLP.
4. Extract clinical entities with medspaCy + spaCy and map them into categories `Vital`, `Medication`, `Diagnosis`, and `Allergy`.
5. Attach field-level confidence scores and source text evidence to each extracted item.
6. Validate the response against a strict schema and discard non-conforming output with ERROR logging of raw extraction output for debugging.
7. Return manual-review-required state when both Tika and OCR fail or when extraction output cannot be trusted.
8. Keep failures explicit and retry-safe so the backend worker can decide status transitions without unhandled exceptions.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── design.md
│       │   ├── models.md
│       │   └── spec.md
│       └── tasks/
│           └── EP-006/
│               └── us_035/
│                   └── us_035.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes the AI sidecar reads document bytes or a secured storage stream provided by the backend and does not directly manage user authorization.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Ai/Routes/clinical_document_processing.py | Add document extraction API endpoint |
| CREATE | src/PropelIQ.Ai/Services/document_processing_orchestrator.py | Coordinate Tika, OCR, NLP, and validation flow |
| CREATE | src/PropelIQ.Ai/Services/tika_text_extractor.py | Add Apache Tika extraction adapter |
| CREATE | src/PropelIQ.Ai/Services/tesseract_ocr_service.py | Add OCR fallback service |
| CREATE | src/PropelIQ.Ai/Services/clinical_nlp_mapper.py | Map extracted entities into structured data-point candidates |
| CREATE | src/PropelIQ.Ai/Schemas/document_extraction_schema.py | Define validated extraction schema |
| CREATE | src/PropelIQ.Ai/Prompts/clinical_document_extraction.md | Add extraction prompt/config reference |
| CREATE | src/PropelIQ.Ai/Configuration/document_processing_guardrails.yaml | Configure timeout, confidence, and failure thresholds |
| MODIFY | src/PropelIQ.Ai/Services/audit_logger.py | Add redacted extraction audit and error logging |
| MODIFY | src/PropelIQ.Ai/app.py | Register document extraction route |

## External References
- https://fastapi.tiangolo.com/
- https://tika.apache.org/2.0.0/index.html
- https://tesseract-ocr.github.io/

## Build Commands
```bash
cd src/PropelIQ.Ai
pip install -r requirements.txt
pytest
```

## Implementation Validation Strategy
- [ ] FastAPI document-processing endpoint starts successfully
- [ ] Apache Tika extracts text from text-based PDFs before OCR fallback is attempted
- [ ] Tesseract OCR handles scanned PDFs when Tika output is unusable
- [ ] medspaCy/spaCy output maps into valid categories with field-level confidence scores
- [ ] Schema-invalid extraction output is discarded and logged without unhandled exceptions
- [ ] Double-failure extraction returns manual-review-required response state
- [ ] No corrupt `PatientClinicalDataPoint` candidate is returned on validation failure
- [ ] Extraction behavior stays within downstream 10-minute SLA assumptions for standard PDFs

## Implementation Checklist
- [ ] Add FastAPI document extraction route
- [ ] Implement Tika-first text extraction
- [ ] Implement Tesseract OCR fallback flow
- [ ] Implement clinical NLP category mapping with confidence scores
- [ ] Add strict extraction schema validation
- [ ] Add manual-review-required failure response path
- [ ] Add redacted extraction audit and error logging
- [ ] Validate deterministic extraction behavior end to end
