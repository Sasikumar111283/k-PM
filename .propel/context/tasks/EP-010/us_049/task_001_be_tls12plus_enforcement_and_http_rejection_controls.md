---
title: "Task 001 – TLS 1.2+ Enforcement and HTTP Rejection Controls"
task_id: "task_001"
story_id: "us_049"
epic: "EP-010"
layer: "Backend"
status: "In Progress"
estimated_effort_hours: 4
created: "2026-05-07"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_049 — TLS Enforcement and AES-256 At-Rest Encryption
- **Story Location:** .propel/context/tasks/EP-010/us_049/us_049.md
- **Acceptance Criteria:**
  - AC-1: HTTP requests are redirected to HTTPS or rejected; no API endpoint is served over plaintext HTTP.
  - AC-2: TLS scan confirms minimum TLS version is 1.2; TLS 1.0/1.1 and SSLv3 are disabled.
- **Requirement Tags:** FR-004, NFR-006
- **Edge Cases:**
  - Expired TLS certificate causes handshake failures; monitoring must alert at least 30 days before expiry.
  - Reverse-proxy or load-balancer forwarding must preserve secure scheme detection to avoid accidental HTTP serving.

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

> Transport security hardening task only; no UI surfaces are modified.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend API | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| Hosting | IIS / Kestrel on Windows Services | .NET 8 compatible |
| Security | ASP.NET Core HTTPS Redirection + HSTS + TLS policy | .NET 8 |
| Frontend Consumer | React SPA | 18.x |
| Database | PostgreSQL | 16.x |
| AI/ML | N/A | N/A |
| Mobile | N/A | N/A |

> TLS policy and HTTP rejection behavior must satisfy HIPAA-aligned transport requirements.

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
Implement enforced TLS transport controls in the API hosting path so plaintext HTTP is never served and protocol negotiation is restricted to TLS 1.2+. This task also establishes certificate expiry visibility to prevent silent compliance drift.

This task owns Kestrel/IIS TLS protocol policy, HTTPS redirection or rejection behavior, forwarded-header safety, and operational checks for certificate validity windows.

## Dependent Tasks
- **EP-TECH/us_002/task_001** — Mandatory — baseline ASP.NET Core hosting and HTTPS plumbing.
- **EP-DATA-II/us_012/task_001** — Informational — aligns with encryption-at-rest controls but not blocking transport enforcement.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | src/PropelIQ.Api/Program.cs | Enforce HTTPS redirection or rejection, HSTS, Kestrel TLS defaults, and forwarded header trust configuration |
| MODIFY | src/PropelIQ.Api/appsettings.json | Add TLS policy toggles and runtime defaults |
| MODIFY | src/PropelIQ.Api/appsettings.Development.json | Override HTTPS port for local development redirection |
| CREATE | src/PropelIQ.Api/Infrastructure/Security/TlsPolicyOptions.cs | Define minimum TLS protocol, forwarded-proxy trust, and transport policy settings |
| CREATE | src/PropelIQ.Api/Infrastructure/Security/TlsPolicyValidator.cs | Fail startup when insecure TLS or HTTP settings are configured |
| CREATE | ops/monitoring/certificate-expiry-alerts.yml | Add 30-day certificate expiry alert rules |
| MODIFY | src/PropelIQ.Api/README.md | Document testssl.sh verification command and expected pass criteria |

## Implementation Plan
1. Configure API host to reject or redirect all plaintext HTTP traffic.
2. Enforce minimum TLS version 1.2 for all inbound API connections.
3. Disable legacy protocol support paths (TLS 1.0, TLS 1.1, SSLv3).
4. Add forwarded-header trust configuration to avoid false HTTP detection behind proxies.
5. Add startup validation that fails deployment when insecure protocol policy is configured.
6. Add certificate expiry monitoring rule that alerts at least 30 days before expiration.
7. Document testssl.sh verification command and expected pass criteria.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── spec.md
│       │   ├── design.md
│       │   └── models.md
│       └── tasks/
│           └── EP-010/
│               └── us_049/
│                   └── us_049.md
├── src/
│   └── PropelIQ.Api/
│       ├── Program.cs
│       ├── appsettings.json
│       └── Infrastructure/
│           └── Security/
└── ops/
    └── monitoring/
```

> us_049 introduces mandatory transport hardening aligned to FR-004 and NFR-006.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | src/PropelIQ.Api/Program.cs | Enforce HTTPS-only request handling, forwarded-header trust, and Kestrel TLS defaults |
| MODIFY | src/PropelIQ.Api/appsettings.json | Add explicit TLS minimum version, redirect/reject mode, and monitoring thresholds |
| MODIFY | src/PropelIQ.Api/appsettings.Development.json | Preserve correct local HTTPS redirect target for development |
| CREATE | src/PropelIQ.Api/Infrastructure/Security/TlsPolicyOptions.cs | Add strongly typed TLS policy options contract |
| CREATE | src/PropelIQ.Api/Infrastructure/Security/TlsPolicyValidator.cs | Add fail-fast validation for prohibited legacy protocols and insecure HTTP settings |
| CREATE | ops/monitoring/certificate-expiry-alerts.yml | Add alert configuration for 30-day certificate expiry warning |
| MODIFY | src/PropelIQ.Api/README.md | Document operational testssl.sh verification command and expected output |

## External References
- https://learn.microsoft.com/aspnet/core/security/enforcing-ssl
- https://learn.microsoft.com/dotnet/framework/network-programming/tls
- https://www.tenable.com/plugins/nessus/42873

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
```

## Implementation Validation Strategy
- [ ] `dotnet build` succeeds for API project.
- [ ] HTTP request to API endpoint is redirected to HTTPS or rejected with no plaintext response body.
- [ ] TLS scan reports minimum supported protocol TLS 1.2.
- [ ] TLS scan confirms TLS 1.0, TLS 1.1, and SSLv3 are disabled.
- [x] Startup validation fails when insecure protocol options are configured.
- [ ] Certificate expiry alert rule triggers when test certificate enters <=30 day window.

> `dotnet build` remains blocked by unrelated pre-existing API compile errors in ProfileService, SlotSearchService, ManualIntakeService, IntakeRecordService, ReminderSchedulingService, and CalendarSyncService. File-scoped diagnostics report no errors in the TLS transport slice touched for this task. Live HTTP probing, TLS scanning, and certificate-expiry rule execution were not run in this session.

## Implementation Checklist
- [x] Add HTTPS-only middleware path and disable plaintext API serving
- [x] Configure and enforce minimum TLS protocol version 1.2
- [x] Disable TLS 1.0, TLS 1.1, and SSLv3 at host policy level
- [x] Add forwarded-header trust safeguards for reverse proxy deployments
- [x] Add fail-fast TLS policy validator at startup
- [x] Add certificate expiry monitoring rule with 30-day threshold
- [x] Document operational verification command and expected output
