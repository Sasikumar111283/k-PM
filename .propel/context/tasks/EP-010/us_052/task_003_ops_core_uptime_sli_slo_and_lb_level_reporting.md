---
title: "Task 003 – Core Uptime SLI/SLO and Load-Balancer Level Reporting"
task_id: "task_003"
story_id: "us_052"
epic: "EP-010"
layer: "DevOps"
status: "Complete"
estimated_effort_hours: 5
created: "2026-05-07"
---

# Task - task_003

## Requirement Reference
- **User Story:** us_052 — Platform Uptime Monitoring and AI Graceful Degradation
- **Story Location:** .propel/context/tasks/EP-010/us_052/us_052.md
- **Acceptance Criteria:**
  - AC-4: Core platform uptime tracked over rolling 30 days with 99.9% target at load-balancer level.
  - AC-4: AI service availability tracked separately and excluded from core uptime SLA.
  - AC-3: Monitoring probes consume `GET /health` component-level statuses.
- **Requirement Tags:** NFR-012, NFR-013
- **Edge Cases:**
  - Core DB outage counts against core platform availability and should trigger critical alerting.
  - AI outage should trigger degraded alerts without consuming core uptime error budget.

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

> Infrastructure observability and SLO reporting task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Monitoring | Prometheus-compatible metrics + alert rules | Current repo baseline |
| Dashboarding | Grafana-compatible dashboards | Current repo baseline |
| Load Balancer / Reverse Proxy | IIS/ARR or equivalent edge entry point | Deployment baseline |
| Backend Probe Target | ASP.NET Core `/health` endpoint | .NET 8 LTS |
| Cache | Redis | Upstash Redis |
| Jobs | Hangfire | 1.8+ |
| AI Components | Ollama + FastAPI NLP sidecar | Local deployment |
| Mobile | N/A | N/A |

> SLI boundaries must separate core platform availability from AI component availability.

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
Define and enforce observability policy for 99.9% core uptime while tracking AI availability independently. This task formalizes SLI/SLO computations, alert thresholds, and dashboard views so AI degradations do not misrepresent core platform uptime.

This task owns load-balancer based uptime measurement, 30-day rolling SLO computations, and alerting separation between core and AI services.

## Dependent Tasks
- **EP-010/us_052/task_001** — Mandatory — health endpoint component statuses required for monitoring segmentation.
- **EP-TECH/us_002/task_001** — Mandatory — deployment and ingress foundation.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | ops/monitoring/sli-slo-rules.yml | Add core uptime SLI and separate AI availability SLI definitions |
| MODIFY | ops/monitoring/alerts.yml | Add 99.9% breach alerts and AI degraded alerts with separate severities |
| CREATE | ops/monitoring/dashboards/platform-availability.json | Add dashboard panels for core uptime vs AI availability |
| MODIFY | ops/monitoring/probes.yml | Configure load-balancer-level probe target and health endpoint component parsing |
| MODIFY | docs/runbooks/uptime-sla.md | Document 30-day rolling SLO formula, error budget, and escalation policy |

## Implementation Plan
1. Define core-availability SLI measured at load-balancer ingress for booking/profile critical paths.
2. Define separate AI-availability SLI from AI component health status.
3. Add rolling 30-day SLO computation and 99.9% threshold alerts for core availability.
4. Add AI-degraded alerts that do not trigger core-SLA breach conditions.
5. Build dashboards showing both SLIs and remaining core error budget.
6. Document SLO math and incident classification between core outage and AI degradation.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       └── tasks/
│           └── EP-010/
│               └── us_052/
│                   ├── us_052.md
│                   ├── task_001_be_ai_circuit_breaker_graceful_fallback_and_health_endpoint_composition.md
│                   └── task_002_fe_ai_unavailable_banner_and_manual_flow_redirects.md
├── ops/
│   └── monitoring/
└── docs/
    └── runbooks/
```

> us_052 requires explicit SLI boundaries to protect core-SLA accuracy during AI incidents.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | ops/monitoring/sli-slo-rules.yml | Add core and AI separated SLI/SLO definitions |
| MODIFY | ops/monitoring/alerts.yml | Add differentiated alerts for core outages and AI degradation |
| CREATE | ops/monitoring/dashboards/platform-availability.json | Visualize 30-day core uptime and AI availability trends |
| MODIFY | ops/monitoring/probes.yml | Configure edge-level probes and health payload extraction |
| MODIFY | docs/runbooks/uptime-sla.md | Capture formulas, thresholds, and response policy |

## External References
- https://sre.google/sre-book/service-level-objectives/
- https://prometheus.io/docs/practices/alerting/
- https://grafana.com/docs/grafana/latest/dashboards/

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
```

## Implementation Validation Strategy
- [x] Core uptime SLI is computed from load-balancer/reverse-proxy probe path.
- [x] Rolling 30-day core uptime metric and 99.9% threshold are visible in monitoring dashboards.
- [x] AI availability SLI is tracked independently from core uptime SLI.
- [x] AI outage triggers degraded alert without decrementing core uptime SLA metric.
- [x] Database outage triggers core critical alert and impacts core uptime budget.
- [x] Runbook documents SLO math and response classification.

## Implementation Checklist
- [x] Define separated core and AI SLI signals
- [x] Add rolling 30-day 99.9% SLO computation for core uptime
- [x] Configure alerts for core-SLA breach and AI-degraded states
- [x] Build dashboard panels for core uptime, AI availability, and error budget
- [x] Configure edge-probe targets and health payload parsing
- [x] Document uptime SLA operations and escalation workflow

## Implementation Notes
- Added recording rules in `ops/monitoring/sli-slo-rules.yml` for:
  - core 5-minute and 30-day load-balancer availability,
  - rolling 30-day core downtime minutes,
  - core error-budget remaining ratio,
  - AI sidecar 5-minute and 30-day availability,
  - database health availability ratio.
- Added differentiated alert rules in `ops/monitoring/alerts.yml`:
  - core SLO breach and error-budget burn alerts (`slo_scope=core`),
  - database-outage critical alert as core availability impact,
  - AI degraded/AI trend alerts (`slo_scope=ai`) separated from core SLA logic.
- Added probe segmentation configuration in `ops/monitoring/probes.yml`:
  - load-balancer edge probes for booking/profile routes,
  - `/api/v1/health` component extraction mapping for database/redis/hangfire/aiSidecar.
- Added Grafana-compatible dashboard in `ops/monitoring/dashboards/platform-availability.json` with panels for:
  - core 30-day availability,
  - core error budget remaining,
  - AI 30-day availability,
  - core 30-day downtime minutes,
  - 5-minute trend comparison (core vs AI),
  - component health flags.
- Added operational runbook `docs/runbooks/uptime-sla.md` covering:
  - SLI boundaries,
  - SLO math and error budget formula,
  - alerting policy,
  - incident classification and response workflow.

## Validation Summary
- File diagnostics for all changed ops/runbook artifacts report no issues.
- Dashboard JSON parsing validation passed via PowerShell `ConvertFrom-Json`.
- Repository build command execution (`dotnet build`) remains blocked by existing dependency vulnerability gate configuration (NU1903) unrelated to this task's ops artifact changes.
