---
title: "Task 002 – Model Version Pinning, Agreement Guard, and Rollback Operability"
task_id: "task_002"
story_id: "us_041"
epic: "EP-007"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_041 — AI Inference Audit Logging and Model Version Pinning
- **Story Location:** .propel/context/tasks/EP-007/us_041/us_041.md
- **Acceptance Criteria:**
  - AC-2: Deployed LLM/NLP model versions are pinned explicitly and not auto-updated.
  - AC-3: AI-Human Agreement Rate drop below 95% after version change triggers automated alert and rollback readiness within 24 hours.
  - AC-4: Invalid schema outputs remain non-persistent and safely logged through compliance pipeline.
- **Requirement Tags:** AIR-O03, AIR-Q02, AIR-Q03, AIR-S03
- **Edge Cases:**
  - Corrupt pinned model artifacts trigger manual-mode fallback and block inference startup.
  - Rollback path uses previous CI/CD artifact without requiring manual ad-hoc package reconstruction.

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

> Backend and operations governance task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| Database | PostgreSQL | 16 |
| CI/CD | GitHub Actions (project standard) | Current |
| Metrics | Agreement-rate computation pipeline | Project standard |
| Alerting | Serilog + ops notification channel | 3.x |
| Config | Pinned model manifest and version settings | Project standard |
| Mobile | N/A | N/A |

> Model version selection must be explicit and reproducible from deployment manifests to satisfy rollback and audit requirements.

## AI References (AI Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **AI Impact** | No |
| **AIR Requirements** | N/A |
| **AI Pattern** | N/A |
| **Prompt Template Path** | N/A |
| **Guardrails Config** | N/A |
| **Model Provider** | N/A |

## Mobile References (Mobile Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **Mobile Impact** | No |
| **Platform Target** | N/A |
| **Min OS Version** | N/A |
| **Mobile Framework** | N/A |

## Task Overview
Implement backend/ops controls for pinned model version governance so every deployment records active and previous model versions, blocks unpinned auto-updates, monitors AI-Human Agreement Rate after version changes, and exposes a verified rollback path that can restore the previous artifact within 24 hours. This task must integrate with CI/CD pipeline controls and operational alerts.

This task owns version pinning manifests, agreement-threshold monitoring, rollback trigger contracts, and deployment safety checks.

## Dependent Tasks
- **EP-DATA-II/us_010** — Mandatory — immutable audit infrastructure used for deployment event traceability.
- **EP-007/us_041/task_001** — Mandatory — inference event telemetry feeding agreement and schema-quality metrics.
- **EP-TECH/us_001/task_001** — Recommended — baseline operational API and environment configuration controls.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/AiGovernance/Services/ModelVersionPinningService.cs | Enforce pinned model/version configuration and startup validation |
| CREATE | src/PropelIQ.Api/Modules/AiGovernance/Models/ModelVersionManifestDto.cs | Active/previous version manifest contract |
| CREATE | src/PropelIQ.Api/Modules/AiGovernance/Services/AgreementRateMonitorService.cs | Evaluate post-deploy agreement threshold and alert conditions |
| CREATE | src/PropelIQ.Api/Modules/AiGovernance/Controllers/AiGovernanceController.cs | Expose version status and rollback readiness endpoints |
| CREATE | .github/workflows/ai-model-rollback.yml | CI/CD rollback workflow for previous pinned model artifact |
| MODIFY | .github/workflows/deploy.yml | Enforce pinned model inputs and publish active/previous manifest |
| MODIFY | src/PropelIQ.Api/Program.cs | Register governance services and monitor jobs |
| MODIFY | src/PropelIQ.Api/appsettings*.json | Store pinned model identifiers and rollback window configuration |

## Implementation Plan
1. Add pinned-model manifest format containing active version, previous version, artifact hash, and deployment timestamp.
2. Enforce startup and deployment checks that reject missing/implicit model version pins.
3. Capture version-change events and start post-deployment agreement-rate watch window.
4. Trigger automated alert when agreement rate drops below 95% after version change.
5. Provide rollback-ready endpoint and CI/CD workflow inputs pointing to previous known-good artifact.
6. Ensure rollback operation can be executed within 24 hours with repeatable pipeline steps.
7. Persist governance state and alerts for compliance traceability.
8. Keep schema-failure/discard metrics integrated into agreement quality monitoring context.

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
│                   ├── task_001_ai_inference_audit_redaction_and_schema_failure_telemetry.md
│                   └── us_041.md
├── .github/
│   └── workflows/
└── README.md
```

> Assumes CI/CD already deploys application artifacts and this task adds model artifact governance and rollback controls.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/AiGovernance/Services/ModelVersionPinningService.cs | Enforce pinned model version policy |
| CREATE | src/PropelIQ.Api/Modules/AiGovernance/Models/ModelVersionManifestDto.cs | Define version manifest contract |
| CREATE | src/PropelIQ.Api/Modules/AiGovernance/Services/AgreementRateMonitorService.cs | Monitor agreement-rate drop after model changes |
| CREATE | src/PropelIQ.Api/Modules/AiGovernance/Controllers/AiGovernanceController.cs | Expose governance and rollback readiness APIs |
| CREATE | .github/workflows/ai-model-rollback.yml | Add rollback pipeline for previous model artifact |
| MODIFY | .github/workflows/deploy.yml | Require pinned model input and manifest publication |
| MODIFY | src/PropelIQ.Api/Program.cs | Register governance services and background monitors |
| MODIFY | src/PropelIQ.Api/appsettings*.json | Add pinned model config and thresholds |

## External References
- https://docs.github.com/actions
- https://learn.microsoft.com/azure/architecture/devops/devops-checklist
- https://owasp.org/www-project-top-ten/

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] dotnet build succeeds for src/PropelIQ.Api
- [ ] Deployment fails when model version pin is missing or invalid
- [ ] Active and previous model versions are persisted and queryable
- [ ] Agreement-rate monitor raises alert when post-change metric drops below 95%
- [ ] Rollback workflow can restore previous model artifact within 24 hours
- [ ] Governance state and alerts are logged for compliance traceability
- [ ] Corrupt pinned model hash triggers manual-mode fallback

## Implementation Checklist
- [ ] Add model version manifest and pinning policy service
- [ ] Add agreement-rate post-deploy monitoring service
- [ ] Add governance API for version status and rollback readiness
- [ ] Add CI/CD rollback workflow for previous model artifact
- [ ] Enforce pinned-model requirement in deployment workflow
- [ ] Add configuration for thresholds and rollback window
- [ ] Add hash validation hook for pinned artifacts
- [ ] Build and verify rollback operability end to end
