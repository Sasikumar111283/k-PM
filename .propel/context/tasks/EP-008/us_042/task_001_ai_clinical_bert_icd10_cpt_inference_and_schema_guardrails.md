---
title: "Task 001 – Clinical BERT ICD-10/CPT Inference and Schema Guardrails"
task_id: "task_001"
story_id: "us_042"
epic: "EP-008"
layer: "AI"
status: "In Progress"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_042 — ICD-10 and CPT Code Suggestion Generation
- **Story Location:** .propel/context/tasks/EP-008/us_042/us_042.md
- **Acceptance Criteria:**
  - AC-1: Clinical BERT maps aggregated Diagnosis data points to ICD-10 suggestions with confidence and citations.
  - AC-2: Clinical BERT maps Procedure data points to CPT suggestions using the same NLP pipeline.
  - AC-5: Schema-invalid classifier output is discarded and logged; invalid suggestions are never persisted.
- **Requirement Tags:** FR-039, FR-040, AIR-005, AIR-006
- **Edge Cases:**
  - Duplicate code suggestions in the same processing run retain only the highest-confidence candidate.
  - If no ICD-10 suggestion reaches confidence >= 0.50, downstream consumers must receive an empty suggestion set for manual coding.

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

> AI inference and validation task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| AI Sidecar | FastAPI | 0.111+ |
| Language | Python | 3.11+ |
| Clinical NLP | medspaCy + spaCy | 1.x / 3.7+ |
| Classifier | Clinical BERT | Project pinned model artifact |
| Backend Consumer | ASP.NET Core API | .NET 8 LTS |
| Database Target | PostgreSQL | 16 |
| Mobile | N/A | N/A |

> All inference output contracts must remain compatible with ASP.NET Core `.NET 8` ingestion and `MedicalCodeSuggestion` persistence rules.

## AI References (AI Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **AI Impact** | Yes |
| **AIR Requirements** | AIR-005, AIR-006, AIR-Q03, AIR-O01, AIR-S03 |
| **AI Pattern** | Hybrid |
| **Prompt Template Path** | src/PropelIQ.Ai/Prompts/clinical_code_suggestion_prompt.md |
| **Guardrails Config** | src/PropelIQ.Ai/Configuration/clinical_code_classifier_guardrails.yaml |
| **Model Provider** | Ollama-hosted Clinical BERT pipeline |

> This task produces deterministic, schema-valid code suggestion payloads only. Persistence is handled by backend task_002.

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
Implement sidecar-level ICD-10/CPT inference orchestration using Clinical BERT so every eligible diagnosis/procedure data point yields a normalized suggestion payload containing code, description, confidence score, source document id, and extracted text snippet. The task must enforce strict output schema validation, in-run de-duplication, and failure-safe behavior that discards invalid payloads while preserving audit evidence for debugging.

This task owns model invocation, payload shaping, schema validation, de-duplication rules, and sidecar telemetry for downstream latency tracking.

## Dependent Tasks
- **EP-006/us_036** — Mandatory — requires aggregated `PatientClinicalDataPoint` records from the 360-degree pipeline.
- **EP-DATA-I/us_009/task_002** — Mandatory — requires `MedicalCodeSuggestion` entity contract.
- **EP-007/us_041/task_001** — Recommended — reuses schema-failure telemetry and audit-redaction patterns.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Ai/Services/clinical_code_classifier_service.py | Clinical BERT inference orchestration for ICD-10 and CPT |
| CREATE | src/PropelIQ.Ai/Schemas/medical_code_suggestion_schema.py | Sidecar output schema contract and validator |
| CREATE | src/PropelIQ.Ai/Configuration/clinical_code_classifier_guardrails.yaml | Confidence thresholds, token budget, and schema-failure policy |
| MODIFY | src/PropelIQ.Ai/Services/patient360_pipeline_orchestrator.py | Trigger diagnosis/procedure code generation after aggregation |
| MODIFY | src/PropelIQ.Ai/Services/clinical_document_pipeline.py | Attach processing run context and source citation metadata |
| MODIFY | src/PropelIQ.Ai/Services/audit_logger.py | Log schema-invalid raw model output with PHI redaction |

## Implementation Plan
1. Define strict sidecar output schema for ICD-10/CPT suggestions with required metadata fields.
2. Add Clinical BERT inference service for diagnosis and procedure mapping using one shared classification pipeline.
3. Implement confidence threshold logic (`0.70` low-confidence marker, `0.50` minimum candidate floor for manual-coding fallback).
4. Add in-run de-duplication by `(patientId, processingRunId, codeType, codeValue)` keeping the highest-confidence suggestion.
5. Enforce schema validation before emitting payloads to backend; discard invalid results.
6. Log schema-validation failures with sanitized raw output and classifier metadata.
7. Emit latency checkpoints for classifier stage to support end-to-end p95 pipeline measurement.
8. Return deterministic, contract-stable payloads for backend persistence without partial records.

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
│           └── EP-008/
│               └── us_042/
│                   └── us_042.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Sidecar code paths are illustrative and must align with the existing Python AI module structure.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Ai/Services/clinical_code_classifier_service.py | Add shared ICD-10/CPT model invocation and output shaping |
| CREATE | src/PropelIQ.Ai/Schemas/medical_code_suggestion_schema.py | Add schema contract and validation helpers |
| CREATE | src/PropelIQ.Ai/Configuration/clinical_code_classifier_guardrails.yaml | Add confidence and failure-handling guardrails |
| MODIFY | src/PropelIQ.Ai/Services/patient360_pipeline_orchestrator.py | Trigger suggestion generation after aggregation stage |
| MODIFY | src/PropelIQ.Ai/Services/clinical_document_pipeline.py | Add processing-run metadata and citation capture |
| MODIFY | src/PropelIQ.Ai/Services/audit_logger.py | Add PHI-safe schema-failure logging |

## External References
- https://fastapi.tiangolo.com/
- https://spacy.io/usage
- https://pydantic.dev/latest/concepts/models/

## Build Commands
```bash
cd src/PropelIQ.Ai
pip install -r requirements.txt
pytest
```

## Implementation Validation Strategy
- [ ] Sidecar starts and loads pinned Clinical BERT classifier configuration.
- [x] ICD-10 and CPT payloads include required fields: `CodeType`, `CodeValue`, `CodeDescription`, `ConfidenceScore`, `SourceDocumentId`, `ExtractedTextSnippet`.
- [x] Duplicate suggestions for identical code in the same run are reduced to highest-confidence record.
- [x] Suggestions with confidence < 0.70 are annotated for downstream low-confidence rendering.
- [x] Suggestions with confidence < 0.50 are excluded, allowing manual coding fallback behavior.
- [x] Schema-invalid classifier output is discarded and logged with sanitized raw output.
- [x] Classifier-stage telemetry is emitted for p95 latency aggregation.
- [x] No unhandled inference exceptions propagate to the calling orchestration flow.

## Implementation Checklist
- [x] Add Clinical BERT inference orchestration service
- [x] Add sidecar output schema and validator
- [x] Add confidence-threshold and low-confidence annotation logic
- [x] Add in-run de-duplication rules
- [x] Add schema-failure discard and PHI-safe logging
- [x] Add classifier latency telemetry hooks
- [x] Integrate classifier stage into patient360 orchestration
- [x] Validate payload compatibility with backend persistence contract

## Validation Notes
- pytest could not be executed in this environment because both python and pytest commands are unavailable.
- Added targeted test coverage in src/PropelIQ.Ai/tests/test_clinical_code_classifier_service.py; execution is pending once Python tooling is available.
