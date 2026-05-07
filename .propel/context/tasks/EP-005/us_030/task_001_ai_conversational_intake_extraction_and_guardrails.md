---
title: "Task 001 – Conversational Intake Extraction Pipeline and AI Guardrails"
task_id: "task_001"
story_id: "us_030"
epic: "EP-005"
layer: "AI"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_030 — AI Conversational Intake with Patient Confirmation
- **Story Location:** .propel/context/tasks/EP-005/us_030/us_030.md
- **Acceptance Criteria:**
  - AC-1: AI response flow supports typing-indicator-compatible turnaround and conversational extraction requests.
  - AC-2: LLM extracts structured intake items without auto-committing them; confirmation payload is returned item by item.
  - AC-3: Rejected or corrected AI suggestions are not persisted as original suggestions.
  - AC-5: Timeout path returns fallback-ready response state with manual-form CTA messaging.
  - AC-6: Requests over 4,096 tokens are chunked, processed independently, and merged safely.
- **Requirement Tags:** FR-017, AIR-001, NFR-005, AIR-S01, AIR-S03, AIR-O01, AIR-007
- **Edge Cases:**
  - Schema-invalid LLM output is discarded, logged at ERROR level, and converted into a rephrase-or-manual fallback response.
  - Ollama unavailability opens circuit breaker and returns user-safe unavailable state with manual fallback.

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

> AI pipeline task only. UI rendering of fallback and confirmation cards is handled separately.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| AI Service | FastAPI NLP sidecar | Python 3.11+ |
| LLM Runtime | Ollama | Current local runtime |
| Model | Llama 3.1 8B | Local model |
| API Contract | HTTP JSON + schema validation | Project standard |
| Observability | Serilog-compatible AI audit events | 3.x |
| Token Control | Local tokenizer / request budget enforcement | AIR-O01 |
| Backend Consumer | ASP.NET Core API | .NET 8 LTS |
| Mobile | N/A | N/A |

> Ollama `/api/chat` supports local chat inference with non-streaming responses and structured JSON output formatting, which fits confirmation-first extraction workflows.

## AI References (AI Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **AI Impact** | Yes |
| **AIR Requirements** | AIR-001, AIR-007, AIR-S01, AIR-S03, AIR-O01 |
| **AI Pattern** | Hybrid |
| **Prompt Template Path** | src/PropelIQ.Ai/Prompts/conversational_intake_extraction.md |
| **Guardrails Config** | src/PropelIQ.Ai/Configuration/intake_guardrails.yaml |
| **Model Provider** | Ollama |

> PHI must remain on-premise. All inference events require redacted audit logging.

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
Implement the AI extraction pipeline for conversational intake so patient free-text can be converted into structured, confirmable intake suggestions without any automatic persistence. The pipeline must enforce local-only inference, schema validation, token budgeting, timeout handling, and safe fallback behavior when Ollama is unavailable or slow.

This task owns prompt design, schema-constrained extraction, chunk-and-merge behavior, circuit breaker protection, and audit-grade AI telemetry.

## Dependent Tasks
- **EP-TECH/us_005** — Mandatory — FastAPI sidecar and background infrastructure baseline.
- **EP-DATA-I/us_008** — Mandatory — IntakeRecord data model consumed after confirmation.
- **EP-005/us_030/task_002** — Recommended — backend API orchestration consuming AI extraction results.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Ai/Routes/conversational_intake.py | FastAPI endpoint for conversational extraction requests |
| CREATE | src/PropelIQ.Ai/Services/conversational_intake_orchestrator.py | Prompt assembly, chunk orchestration, and merge logic |
| CREATE | src/PropelIQ.Ai/Services/ollama_chat_client.py | Ollama `/api/chat` client wrapper with timeout and circuit breaker |
| CREATE | src/PropelIQ.Ai/Schemas/intake_extraction_schema.py | Strict output schema for symptoms, medications, allergies, and history items |
| CREATE | src/PropelIQ.Ai/Prompts/conversational_intake_extraction.md | Prompt template for extraction and confirmation-safe output |
| CREATE | src/PropelIQ.Ai/Configuration/intake_guardrails.yaml | Token limits, confidence thresholds, timeout, and fallback config |
| MODIFY | src/PropelIQ.Ai/Services/audit_logger.py | Redacted AI inference audit events with token counts and validation results |
| MODIFY | src/PropelIQ.Ai/app.py | Register conversational intake route and resilience middleware |

## Implementation Plan
1. Define prompt template that returns only structured candidate items for patient confirmation, never commit-ready records.
2. Add strict schema validation for extracted items and reject invalid outputs before returning them.
3. Implement Ollama chat client using local `/api/chat` requests with structured JSON output mode where supported.
4. Enforce 4,096-token request ceiling with chunking and deterministic merge of chunk results.
5. Add timeout handling that returns fallback state before indefinite spinner conditions occur.
6. Add circuit breaker behavior for unreachable Ollama and map failures to manual-form-friendly responses.
7. Add redacted audit logging for model, prompt token count, output validation result, and confidence metadata.
8. Sequential execution checklist:
   - Add prompt and schema definitions.
   - Add Ollama client with timeout and circuit breaker.
   - Add chunking and merge orchestration.
   - Add fallback response states and audit logging.
   - Validate extraction reliability against confirmation-first contract.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── design.md
│       │   ├── figma_spec.md
│       │   ├── models.md
│       │   └── spec.md
│       └── tasks/
│           └── EP-005/
│               └── us_030/
│                   └── us_030.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes the local AI sidecar is the only component allowed to contact Ollama.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Ai/Routes/conversational_intake.py | Add conversational extraction endpoint |
| CREATE | src/PropelIQ.Ai/Services/conversational_intake_orchestrator.py | Implement prompt, chunking, and merge orchestration |
| CREATE | src/PropelIQ.Ai/Services/ollama_chat_client.py | Add resilient Ollama chat client |
| CREATE | src/PropelIQ.Ai/Schemas/intake_extraction_schema.py | Define validated output schema |
| CREATE | src/PropelIQ.Ai/Prompts/conversational_intake_extraction.md | Add extraction prompt template |
| CREATE | src/PropelIQ.Ai/Configuration/intake_guardrails.yaml | Configure guardrails and thresholds |
| MODIFY | src/PropelIQ.Ai/Services/audit_logger.py | Add redacted inference audit logging |
| MODIFY | src/PropelIQ.Ai/app.py | Register new route and resilience wiring |

## External References
- https://docs.ollama.com/api/chat
- https://docs.ollama.com/capabilities/structured-outputs
- https://fastapi.tiangolo.com/

## Build Commands
```bash
cd src/PropelIQ.Ai
pip install -r requirements.txt
pytest
```

## Implementation Validation Strategy
- [ ] FastAPI conversational endpoint starts successfully
- [ ] Ollama chat calls return structured candidate items without auto-commit semantics
- [ ] Schema-invalid outputs are rejected and converted to fallback responses
- [ ] Requests above 4,096 tokens are chunked and merged without exceeding budget
- [ ] Timeout path returns fallback state before indefinite waiting
- [ ] Circuit breaker opens on Ollama unavailability and returns manual-form-safe response
- [ ] Audit logs capture redacted inference metadata and validation outcomes
- [ ] No PHI is sent to external third-party model APIs

## Implementation Checklist
- [ ] Add conversational intake prompt template
- [ ] Add strict extraction schema validation
- [ ] Implement Ollama chat client with timeout and circuit breaker
- [ ] Implement 4,096-token chunking and merge logic
- [ ] Implement manual-form fallback response states
- [ ] Add redacted audit logging for inference events
- [ ] Keep all inference local to Ollama per AIR-S01
- [ ] Validate confirmation-first extraction behavior end to end
