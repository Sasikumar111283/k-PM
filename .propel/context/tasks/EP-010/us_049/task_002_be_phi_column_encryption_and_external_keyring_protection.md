---
title: "Task 002 – PHI Column Encryption and External Key Ring Protection"
task_id: "task_002"
story_id: "us_049"
epic: "EP-010"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_049 — TLS Enforcement and AES-256 At-Rest Encryption
- **Story Location:** .propel/context/tasks/EP-010/us_049/us_049.md
- **Acceptance Criteria:**
  - AC-3: PHI columns (email, name, phone, DOB, clinical values, storage paths) persist ciphertext only in PostgreSQL.
  - AC-4: Data Protection key ring is stored outside the app directory and protected with additional encryption at rest.
- **Requirement Tags:** FR-004, NFR-006
- **Edge Cases:**
  - Key ring rotation must keep retired keys available so historical encrypted records remain decryptable.
  - Missing key ring location or inaccessible key protection must fail startup to prevent plaintext fallback.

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

> Data protection and persistence-layer security task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend API | ASP.NET Core + Data Protection API | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16.x |
| Security | Application-layer AES-256 encryption + key ring protection | .NET 8 |
| Hosting | IIS / Windows Services | .NET 8 compatible |
| AI/ML | N/A | N/A |
| Mobile | N/A | N/A |

> PHI fields must be encrypted before persistence and never appear as plaintext in raw database storage.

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
Implement deterministic PHI encryption enforcement using .NET Data Protection for all required columns and harden key management so encryption keys are externalized and additionally protected at rest. The task also adds verification controls to prevent accidental plaintext persistence regressions.

This task owns encrypted value converter coverage, protected key ring location configuration, key rotation safety checks, and PHI ciphertext verification queries.

## Dependent Tasks
- **EP-DATA-II/us_012/task_001** — Mandatory — foundational Data Protection and encryption converter infrastructure.
- **EP-TECH/us_002/task_001** — Mandatory — baseline backend configuration and environment binding support.
- **EP-010/us_049/task_001** — Recommended — aligns transport and at-rest controls in same delivery window.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | src/PropelIQ.Api/Infrastructure/Security/DataProtectionSetup.cs | Configure external key ring location and at-rest key protection |
| MODIFY | src/PropelIQ.Api/Infrastructure/Security/EncryptedFieldConverter.cs | Enforce encryption/decryption for all designated PHI fields |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Apply encrypted converters to PHI properties across entities |
| MODIFY | src/PropelIQ.Api/appsettings.json | Add key ring path and protection configuration options |
| MODIFY | src/PropelIQ.Api/Infrastructure/Security/KeyRingHealthCheck.cs | Validate key ring accessibility, protection, and key availability |
| CREATE | src/PropelIQ.Api/Infrastructure/Security/PhiCiphertextAuditService.cs | Add PHI ciphertext validation query and compliance check helper |

## Implementation Plan
1. Externalize Data Protection key ring path outside application root directory.
2. Configure additional key-at-rest protection (for example DPAPI or certificate-based protection).
3. Expand encrypted converter coverage for email, name, phone, DOB, clinical value fields, and storage paths.
4. Enforce startup failure if key ring configuration is missing or points to app directory.
5. Implement key ring health checks that confirm active plus retired keys are discoverable.
6. Add PHI ciphertext audit helper to verify database columns never store plaintext values.
7. Add operational runbook steps for key rotation while preserving decryption compatibility.
8. Add compliance verification commands and expected evidence outputs.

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
│           ├── EP-DATA-II/
│           │   └── us_012/
│           └── EP-010/
│               └── us_049/
│                   ├── us_049.md
│                   └── task_001_be_tls12plus_enforcement_and_http_rejection_controls.md
├── src/
│   └── PropelIQ.Api/
│       └── Infrastructure/
│           ├── Data/
│           └── Security/
└── ops/
    └── security/
```

> us_049 extends existing encryption foundations with strict PHI ciphertext enforcement and hardened key custody.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | src/PropelIQ.Api/Infrastructure/Security/DataProtectionSetup.cs | Set external key ring persistence and at-rest key protection strategy |
| MODIFY | src/PropelIQ.Api/Infrastructure/Security/EncryptedFieldConverter.cs | Ensure all required PHI fields are encrypted before database writes |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Map encrypted converter usage to PHI entity properties |
| MODIFY | src/PropelIQ.Api/appsettings.json | Add key ring location and protection configuration |
| MODIFY | src/PropelIQ.Api/Infrastructure/Security/KeyRingHealthCheck.cs | Add startup/runtime checks for key ring retention and accessibility |
| CREATE | src/PropelIQ.Api/Infrastructure/Security/PhiCiphertextAuditService.cs | Add query helper to verify ciphertext-only storage evidence |

## External References
- https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview
- https://learn.microsoft.com/aspnet/core/security/data-protection/implementation/key-management
- https://learn.microsoft.com/ef/core/modeling/value-conversions

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
```

## Implementation Validation Strategy
- [ ] `dotnet build` succeeds for API project.
- [ ] Data Protection key ring path is outside application directory.
- [ ] Key ring is protected with additional encryption at rest (DPAPI or certificate-backed).
- [ ] Raw PostgreSQL inspection confirms PHI columns store ciphertext only.
- [ ] Startup fails when key ring path is missing, invalid, or inside app directory.
- [ ] Key rotation test confirms previously encrypted records remain decryptable.
- [ ] Key ring health check reports both current and retired key availability.
- [ ] Compliance evidence captures PHI ciphertext audit output for required columns.

## Implementation Checklist
- [ ] Configure Data Protection key ring externalization outside app root
- [ ] Add key-at-rest protection for Data Protection key material
- [ ] Expand PHI encrypted converter coverage across required columns
- [ ] Enforce startup guard for invalid or insecure key ring configuration
- [ ] Add key rotation compatibility checks for historical decryption
- [ ] Add PHI ciphertext audit helper and verification query path
- [ ] Document key management runbook and validation evidence steps
