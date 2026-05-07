---
title: "Task 001 – Intake Mode Handoff and Session Restore Contracts"
task_id: "task_001"
story_id: "us_032"
epic: "EP-005"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 7
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_032 — AI-to-Manual Intake Toggle with Zero Data Loss
- **Story Location:** .propel/context/tasks/EP-005/us_032/us_032.md
- **Acceptance Criteria:**
  - AC-2: AI-confirmed fields are available for manual-form pre-population after switching modes.
  - AC-3: Manually entered values are carried back into AI intake session context when switching to AI.
  - AC-4: Repeated switching does not introduce data loss, duplication, or corruption.
- **Requirement Tags:** FR-019, UXR-102, UC-004, NFR-008, DR-004
- **Edge Cases:**
  - Schema-mismatched AI fields are excluded from manual pre-population and surfaced as non-blocking note metadata.
  - In-progress intake state is restored from session storage or session snapshot after browser close during toggle.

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

> Backend state-transfer and continuity contract task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Auth | ASP.NET Core Identity + JWT | .NET 8 |
| Observability | Serilog + AuditLog | 3.x |
| Session Continuity | API-backed intake session snapshot + client session storage | Project standard |
| Mobile | N/A | N/A |

> The contract must preserve a single authoritative intake state while allowing bidirectional mode transitions.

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
Implement a backend intake-session handoff contract so patients can switch between AI and manual intake without losing confirmed or entered data. The API must normalize shared intake fields, exclude unmappable values safely, provide carryover payloads for both directions, and support session restoration after browser interruption.

This task owns shared intake-session state, mapping rules, mismatch-note metadata, and restore behavior for toggled sessions.

## Dependent Tasks
- **EP-005/us_030/task_002** — Mandatory — AI intake confirmation persistence and session patterns.
- **EP-005/us_031/task_001** — Mandatory — manual intake load and submit contracts.
- **EP-DATA-I/us_008** — Mandatory — shared IntakeRecord schema.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/Intake/Controllers/IntakeModeTransitionController.cs | APIs for AI-to-manual and manual-to-AI carryover payloads |
| CREATE | src/PropelIQ.Api/Modules/Intake/Services/IntakeModeTransitionService.cs | Shared field mapping, deduplication, and mismatch-note generation |
| CREATE | src/PropelIQ.Api/Modules/Intake/Models/IntakeModeSnapshotDto.cs | Canonical shared intake snapshot contract |
| CREATE | src/PropelIQ.Api/Modules/Intake/Models/IntakeTransitionNoteDto.cs | Non-blocking note metadata for unmappable fields |
| MODIFY | src/PropelIQ.Api/Modules/Intake/Services/ConversationalIntakeService.cs | Export confirmed AI values into shared snapshot |
| MODIFY | src/PropelIQ.Api/Modules/Intake/Services/ManualIntakeService.cs | Import and export manual-form carryover values |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Persist intake session snapshot if server-side restore is required |
| MODIFY | src/PropelIQ.Api/Program.cs | Register mode-transition endpoints and services |

## Implementation Plan
1. Define a canonical intake snapshot model shared by AI and manual modes.
2. Implement AI-to-manual mapping using confirmed AI values only.
3. Implement manual-to-AI carryover packaging so manual entries become resumable AI context.
4. Exclude schema-mismatched values safely and return note metadata for the UI.
5. Add deduplication rules so repeated switching does not duplicate or corrupt values.
6. Add restore contract support for interrupted sessions, pairing API state with client session storage.
7. Keep handoff logic independent from final IntakeRecord persistence until explicit submit.
8. Sequential execution checklist:
   - Add canonical snapshot DTOs.
   - Add bidirectional transition endpoints.
   - Add mismatch-note and deduplication logic.
   - Add restore support for interrupted sessions.
   - Validate repeated toggle integrity.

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
│               └── us_032/
│                   └── us_032.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes the client remains responsible for frequent session-storage saves, while the API provides normalized carryover snapshots.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/Intake/Controllers/IntakeModeTransitionController.cs | Add bidirectional intake mode handoff endpoints |
| CREATE | src/PropelIQ.Api/Modules/Intake/Services/IntakeModeTransitionService.cs | Implement snapshot mapping and deduplication |
| CREATE | src/PropelIQ.Api/Modules/Intake/Models/IntakeModeSnapshotDto.cs | Define canonical intake snapshot contract |
| CREATE | src/PropelIQ.Api/Modules/Intake/Models/IntakeTransitionNoteDto.cs | Define note contract for unmappable fields |
| MODIFY | src/PropelIQ.Api/Modules/Intake/Services/ConversationalIntakeService.cs | Export AI-confirmed values to snapshot |
| MODIFY | src/PropelIQ.Api/Modules/Intake/Services/ManualIntakeService.cs | Import and export manual carryover state |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Support optional session snapshot persistence |
| MODIFY | src/PropelIQ.Api/Program.cs | Register transition APIs and services |

## External References
- https://learn.microsoft.com/aspnet/core/web-api
- https://learn.microsoft.com/aspnet/core/fundamentals/app-state
- https://learn.microsoft.com/ef/core/saving/basic

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] dotnet build succeeds for src/PropelIQ.Api
- [ ] AI-confirmed fields are returned in manual-compatible snapshot format
- [ ] Manual entries are returned as resumable AI-context snapshot data
- [ ] Repeated switching does not duplicate or corrupt intake values
- [ ] Unmappable fields are excluded and surfaced as non-blocking notes
- [ ] Interrupted sessions can restore latest intake snapshot
- [ ] No final IntakeRecord is created by mode switching alone

## Implementation Checklist
- [ ] Add canonical intake snapshot contracts
- [ ] Implement AI-to-manual transition endpoint
- [ ] Implement manual-to-AI transition endpoint
- [ ] Add mismatch-note generation for unmappable fields
- [ ] Add deduplication and zero-data-loss rules
- [ ] Add restore support for interrupted sessions
- [ ] Keep mode switching separate from final submit persistence
- [ ] Build and verify repeated toggle integrity
