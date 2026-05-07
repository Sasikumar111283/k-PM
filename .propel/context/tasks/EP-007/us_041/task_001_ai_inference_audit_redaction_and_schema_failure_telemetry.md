---
title: "Task 001 – AI Inference Audit Redaction and Schema-Failure Telemetry"
task_id: "task_001"
story_id: "us_041"
epic: "EP-007"
layer: "AI"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_041 — AI Inference Audit Logging and Model Version Pinning
- **Story Location:** .propel/context/tasks/EP-007/us_041/us_041.md
- **Acceptance Criteria:**
  - AC-1: Every AI inference event logs model name/version, token counts, schema validation result, field mappings, confidence scores, and redacted prompt representation.
  - AC-4: Schema-invalid AI output is logged at DEBUG (PHI-free), discarded, and does not persist corrupt data or propagate unhandled exceptions.
- **Requirement Tags:** AIR-S03, AIR-Q03, AIR-Q02
- **Edge Cases:**
  - If audit write fails, stderr/operational fallback logging captures the failure while inference flow continues.
  - If model artifact hash check fails at startup, service enters manual mode and blocks inference.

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

> AI compliance and telemetry task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| AI Service | FastAPI sidecar | Python 3.11+ |
| LLM Runtime | Ollama local runtime | Current pinned runtime |
| NLP Stack | medspaCy + spaCy | Current compatible release |
| API Contract | HTTP JSON + schema validation | Project standard |
| Audit Sink | Append-only AuditLog via backend API bridge | DR-009 compatible |
| Logging | Serilog-compatible structured events + stderr fallback | 3.x |
| Security | PHI redaction pipeline for prompt/output logs | AIR-S03 |
| Mobile | N/A | N/A |

> Logging payloads must preserve forensic usefulness while ensuring all PHI field values are replaced with `[REDACTED]`.

## AI References (AI Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **AI Impact** | Yes |
| **AIR Requirements** | AIR-S03, AIR-Q03, AIR-Q02 |
| **AI Pattern** | Hybrid |
| **Prompt Template Path** | src/PropelIQ.Ai/Prompts/compliance_prompt_redaction.md |
| **Guardrails Config** | src/PropelIQ.Ai/Configuration/inference_audit_guardrails.yaml |
| **Model Provider** | Ollama |

> This task formalizes audit and schema-failure behavior across all inference flows (intake, extraction, classification).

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
Implement AI-side audit instrumentation that records immutable inference telemetry with PHI redaction, validates schema outputs before persistence, and captures debug-safe failure payloads when validation fails. The service must guarantee that invalid outputs are discarded safely, audit failures do not block inference execution, and startup integrity checks can force manual mode on corrupted model artifacts.

This task owns redaction rules, inference-event logging payloads, schema-failure telemetry, and model artifact integrity verification hooks.

## Dependent Tasks
- **EP-DATA-II/us_010** — Mandatory — append-only AuditLog infrastructure.
- **EP-006/us_035/task_001** — Recommended — AI extraction pipeline baseline.
- **EP-005/us_030/task_001** — Recommended — existing AI audit logger pattern.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Ai/Services/inference_audit_redactor.py | PHI redaction for prompt and output representations |
| CREATE | src/PropelIQ.Ai/Services/inference_audit_publisher.py | Emit structured audit events to immutable sink |
| CREATE | src/PropelIQ.Ai/Configuration/inference_audit_guardrails.yaml | Redaction and schema-failure logging policy |
| CREATE | src/PropelIQ.Ai/Schemas/inference_audit_event_schema.py | Audit event schema for model/version/tokens/validation metadata |
| CREATE | src/PropelIQ.Ai/Services/model_artifact_integrity_validator.py | Startup hash-manifest validation and manual-mode fallback trigger |
| MODIFY | src/PropelIQ.Ai/Services/audit_logger.py | Use shared redaction + structured event publishing pipeline |
| MODIFY | src/PropelIQ.Ai/app.py | Register startup integrity validation and schema-failure handlers |
| MODIFY | src/PropelIQ.Ai/Services/*_orchestrator.py | Emit standardized audit telemetry for each inference flow |

## Implementation Plan
1. Define a unified inference audit event schema covering model identity, version, token counts, mapping output, and schema validation outcomes.
2. Implement PHI redaction rules that convert all protected field values to `[REDACTED]` before publishing logs.
3. Instrument all inference orchestrators to publish immutable audit events on success/failure completion.
4. Implement schema-failure handler that logs PHI-free raw output at DEBUG and discards invalid payloads.
5. Add non-blocking audit-write fallback path that logs to stderr when audit sink unavailable.
6. Add startup model-artifact hash verification against manifest and force manual mode on mismatch.
7. Ensure no unhandled exception escapes from telemetry/redaction paths.
8. Verify retention-oriented event completeness while respecting PHI redaction constraints.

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
│           └── EP-007/
│               └── us_041/
│                   └── us_041.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes AI inference already functions; this task adds compliance-grade observability and guardrails.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Ai/Services/inference_audit_redactor.py | Add PHI redaction engine for audit payloads |
| CREATE | src/PropelIQ.Ai/Services/inference_audit_publisher.py | Add immutable inference event publisher |
| CREATE | src/PropelIQ.Ai/Configuration/inference_audit_guardrails.yaml | Configure redaction and schema-failure policy |
| CREATE | src/PropelIQ.Ai/Schemas/inference_audit_event_schema.py | Define inference audit event schema |
| CREATE | src/PropelIQ.Ai/Services/model_artifact_integrity_validator.py | Add startup model hash validation |
| MODIFY | src/PropelIQ.Ai/Services/audit_logger.py | Standardize audit payload emission |
| MODIFY | src/PropelIQ.Ai/app.py | Wire startup validator and telemetry hooks |
| MODIFY | src/PropelIQ.Ai/Services/*_orchestrator.py | Emit inference event metadata across flows |

## External References
- https://fastapi.tiangolo.com/
- https://owasp.org/www-project-top-ten/
- https://www.postgresql.org/docs/current/sql-insert.html

## Build Commands
```bash
cd src/PropelIQ.Ai
pip install -r requirements.txt
pytest
```

## Implementation Validation Strategy
- [ ] FastAPI service starts with model artifact hash validation checks
- [ ] Every inference emits audit event with model/version/tokens/schema result/field mappings/confidence data
- [ ] PHI values are redacted to `[REDACTED]` in logged prompt/output representations
- [ ] Schema-invalid output is logged at DEBUG (PHI-free) and discarded without persistence
- [ ] Audit sink failure falls back to stderr logging without blocking inference flow
- [ ] No unhandled exceptions propagate from telemetry/redaction path

## Implementation Checklist
- [ ] Add inference audit event schema
- [ ] Add PHI redaction service for prompt/output payloads
- [ ] Instrument all inference flows with standardized audit publishing
- [ ] Add schema-failure debug logging and discard behavior
- [ ] Add non-blocking audit sink fallback logging
- [ ] Add model artifact hash validation on startup
- [ ] Force manual mode on model integrity mismatch
- [ ] Validate compliance telemetry end to end
