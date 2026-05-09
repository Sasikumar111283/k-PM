---
title: "Task 001 – Semantic Similarity Embedding and Duplicate Scoring"
task_id: "task_001"
story_id: "us_036"
epic: "EP-006"
layer: "AI"
status: "In Progress"
estimated_effort_hours: 7
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_036 — Multi-Document Clinical Data Aggregation
- **Story Location:** .propel/context/tasks/EP-006/us_036/us_036.md
- **Acceptance Criteria:**
  - AC-1: Aggregation can compare extracted `PatientClinicalDataPoint` records across multiple processed documents by category.
  - AC-2: Duplicate candidates are identified using pgvector cosine similarity with canonical and duplicate outcomes at threshold `>= 0.92`.
  - AC-3: Similar values from different document dates retain enough signal to support most-recent-primary and historical traceability decisions.
- **Requirement Tags:** FR-036, AIR-003
- **Edge Cases:**
  - Near-threshold matches from `0.85` to `0.91` are returned as possible duplicates rather than auto-merged duplicates.
  - Large patient profiles must allow chunked duplicate scoring without requiring all candidate comparisons in one in-memory pass.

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

> AI/vector task only. No direct UI surface is introduced by this story.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| AI Service | FastAPI sidecar or internal AI helper service | Python 3.11+ |
| Similarity Engine | Sentence embeddings for pgvector dedup | Project standard |
| Vector Store | pgvector (PostgreSQL extension) | 0.7+ |
| API Contract | HTTP JSON + schema validation | Project standard |
| Backend Consumer | ASP.NET Core + Hangfire | .NET 8 LTS |
| Observability | Redacted extraction and similarity logs | Project standard |
| Mobile | N/A | N/A |

> AIR-003 uses semantic similarity rather than exact string equality, so embedding generation and similarity interpretation must be deterministic and threshold-driven.

## AI References (AI Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **AI Impact** | Yes |
| **AIR Requirements** | AIR-003 |
| **AI Pattern** | Hybrid |
| **Prompt Template Path** | src/PropelIQ.Ai/Prompts/clinical_similarity_scoring.md |
| **Guardrails Config** | src/PropelIQ.Ai/Configuration/aggregation_similarity_guardrails.yaml |
| **Model Provider** | N/A |

> This task is focused on embedding and scoring support for semantic deduplication. Any scoring output must be schema-validated before backend aggregation consumes it.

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
Implement the semantic similarity support needed for multi-document aggregation so extracted clinical data points can be embedded, compared with pgvector cosine similarity, and classified as canonical duplicate, possible duplicate, or distinct. The service must support chunked scoring for large patient profiles and return enough metadata for the backend to preserve source-document traceability and historical value ordering.

This task owns embedding generation, similarity scoring contracts, threshold interpretation, and guardrails around duplicate classification output.

## Dependent Tasks
- **EP-006/us_035/task_002** — Mandatory — extracted `PatientClinicalDataPoint` records from processed documents.
- **EP-DATA-I/us_009** — Mandatory — `PatientClinicalDataPoint` embedding column and pgvector support.
- **EP-TECH/us_005** — Recommended — AI service hosting baseline.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Ai/Routes/clinical_data_aggregation.py | FastAPI endpoint for duplicate scoring requests |
| CREATE | src/PropelIQ.Ai/Services/clinical_similarity_orchestrator.py | Chunked candidate comparison orchestration |
| CREATE | src/PropelIQ.Ai/Services/clinical_embedding_service.py | Generate embeddings for clinical data-point text representations |
| CREATE | src/PropelIQ.Ai/Schemas/clinical_similarity_schema.py | Similarity result schema with duplicate classification metadata |
| CREATE | src/PropelIQ.Ai/Prompts/clinical_similarity_scoring.md | Reference config for similarity classification inputs |
| CREATE | src/PropelIQ.Ai/Configuration/aggregation_similarity_guardrails.yaml | Thresholds, chunk limits, and failure policy |
| MODIFY | src/PropelIQ.Ai/Services/audit_logger.py | Add redacted similarity scoring telemetry |
| MODIFY | src/PropelIQ.Ai/app.py | Register aggregation similarity route |

## Implementation Plan
1. Define normalized text representation for each clinical data point combining category, field name, value, and relevant date context.
2. Generate or refresh embeddings for candidate data points before similarity comparison.
3. Add chunked similarity endpoint that supports batch requests for large profiles without quadratic in-memory fan-out.
4. Return cosine similarity scores and duplicate classification buckets: duplicate, possible duplicate, distinct.
5. Enforce `>= 0.92` as auto-duplicate threshold and `0.85–0.91` as possible-duplicate threshold.
6. Validate all similarity output through a strict schema before returning it to the backend aggregation worker.
7. Log similarity scoring results in redacted form for threshold tuning and operational debugging.
8. Keep output deterministic so backend aggregation can safely re-run without inconsistent merge decisions.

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
│               └── us_036/
│                   └── us_036.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes pgvector storage is already available from foundational data work and this task only adds similarity-generation and scoring behavior.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Ai/Routes/clinical_data_aggregation.py | Add duplicate-scoring endpoint |
| CREATE | src/PropelIQ.Ai/Services/clinical_similarity_orchestrator.py | Coordinate embedding and threshold scoring |
| CREATE | src/PropelIQ.Ai/Services/clinical_embedding_service.py | Generate embeddings for aggregation candidates |
| CREATE | src/PropelIQ.Ai/Schemas/clinical_similarity_schema.py | Define validated similarity result schema |
| CREATE | src/PropelIQ.Ai/Prompts/clinical_similarity_scoring.md | Add similarity scoring config reference |
| CREATE | src/PropelIQ.Ai/Configuration/aggregation_similarity_guardrails.yaml | Configure thresholds and chunk limits |
| MODIFY | src/PropelIQ.Ai/Services/audit_logger.py | Add redacted similarity telemetry |
| MODIFY | src/PropelIQ.Ai/app.py | Register aggregation route |

## External References
- https://github.com/pgvector/pgvector
- https://fastapi.tiangolo.com/
- https://github.com/explosion/spaCy

## Build Commands
```bash
cd src/PropelIQ.Ai
pip install -r requirements.txt
pytest
```

## Implementation Validation Strategy
- [ ] FastAPI aggregation-similarity endpoint starts successfully
- [x] Embeddings are generated or refreshed for candidate data points used in dedup scoring
- [x] Cosine similarity `>= 0.92` yields duplicate classification output
- [x] Cosine similarity `0.85–0.91` yields possible-duplicate classification output
- [x] Large candidate sets are processed in chunks without schema drift
- [x] Similarity output is schema-validated before return
- [x] Repeated scoring of the same input remains deterministic
- [x] Redacted similarity logs are captured for operations and tuning

## Implementation Checklist
- [x] Add duplicate-scoring API route
- [x] Implement normalized clinical text and embedding generation
- [x] Implement chunked similarity orchestration
- [x] Enforce duplicate and possible-duplicate thresholds
- [x] Add strict similarity result schema validation
- [x] Add redacted similarity telemetry
- [x] Keep scoring deterministic for reruns
- [ ] Validate semantic dedup support end to end
