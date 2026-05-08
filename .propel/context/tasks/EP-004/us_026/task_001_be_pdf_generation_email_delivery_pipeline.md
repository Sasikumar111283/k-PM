---
title: "Task 001 – Appointment Confirmation PDF Generation and Email Delivery Pipeline"
task_id: "task_001"
story_id: "us_026"
epic: "EP-004"
layer: "Backend"
status: "Completed"
estimated_effort_hours: 8
created: "2026-05-06"
completed: "2026-05-08"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_026 — Appointment Confirmation PDF Generation and Email Delivery
- **Story Location:** .propel/context/tasks/EP-004/us_026/us_026.md
- **Acceptance Criteria:**
  - AC-1: Booking confirmation response enqueues async PDF/email job and remains non-blocking.
  - AC-2: QuestPDF-generated document contains required appointment/patient/instruction fields.
  - AC-3: MailKit delivery sends PDF attachment within 5 minutes of booking confirmation.
  - AC-4: Email failures retry up to 3 times with exponential backoff and log final failure with attempt count.
  - AC-5: Backend exposes PDF download source independently of email delivery success.
- **Requirement Tags:** FR-014, TR-013, TR-011, NFR-014, NFR-018
- **Edge Cases:**
  - QuestPDF rendering failures are retried by job infrastructure and do not invalidate booking.
  - Email bounce/adapter failure flows to failed `NotificationLog` entry after max retries.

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

> Backend document generation, delivery, and retrieval-contract task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Background Jobs | Hangfire | 1.8+ |
| PDF Generation | QuestPDF | 2024.x |
| Email Delivery | MailKit SMTP | 4.x |
| Observability | Serilog + NotificationLog | 3.x |

> Reuse booking confirmation trigger from EP-002/us_019 and notification persistence from EP-DATA-II/us_011.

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
Implement asynchronous appointment confirmation document generation and email delivery with reliable retry tracking and a direct-download contract. The flow must keep booking APIs responsive while ensuring PDF generation and delivery are resilient, observable, and auditable.

This task owns job orchestration, PDF rendering, email dispatch retries, and backend download endpoint/lookup behavior. Frontend action wiring is covered in task_002.

## Dependent Tasks
- **EP-TECH/us_005** — Mandatory — Hangfire background processing engine.
- **EP-TECH/us_006** — Mandatory — MailKit adapter and retry envelope foundations.
- **EP-DATA-II/us_011** — Mandatory — NotificationLog persistence.
- **EP-002/us_019/task_001** — Mandatory — appointment confirmation event source.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Services/BookingService.cs | Enqueue PDF/email job post-confirmation without blocking response |
| CREATE | src/PropelIQ.Api/Modules/Notifications/Jobs/AppointmentConfirmationPdfJob.cs | Job for PDF generation and delivery orchestration |
| CREATE | src/PropelIQ.Api/Modules/Documents/Services/AppointmentPdfService.cs | Render QuestPDF document and persist binary/location metadata |
| CREATE | src/PropelIQ.Api/Modules/Documents/Models/AppointmentPdfPayload.cs | Canonical PDF content payload model |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Adapters/MailKitEmailAdapter.cs | Attach PDF and apply 3-attempt exponential backoff policy |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/NotificationDispatchService.cs | Write attempt counts and terminal failure state |
| CREATE | src/PropelIQ.Api/Modules/Documents/Controllers/AppointmentDocumentsController.cs | Expose secure direct-download endpoint for confirmation PDF |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Register persisted appointment confirmation document model |
| MODIFY | src/PropelIQ.Api/Program.cs | Register PDF/document services and job wiring |

## Implementation Plan
1. Add async booking post-confirmation hook to enqueue PDF/email job immediately after 201 response preparation.
2. Implement QuestPDF rendering service with required fields and template-safe defaults.
3. Persist generated PDF metadata/content reference for later direct download.
4. Implement email send path with PDF attachment and exponential backoff (3 attempts).
5. Write `NotificationLog` entries for each attempt and terminal failed status on exhaustion.
6. Add patient-authorized direct-download endpoint decoupled from email delivery state.
7. Add structured logging for render failures, send retries, and dead-letter escalation.
8. Sequential execution checklist:
   - Add job and payload contracts.
   - Implement PDF render/persist service.
   - Implement email retries and notification logging.
   - Implement download endpoint.
   - Validate non-blocking booking and timing SLA.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── design.md
│       │   ├── figma_spec.md
│       │   └── spec.md
│       └── tasks/
│           └── EP-004/
│               └── us_026/
│                   └── us_026.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes appointment confirmation and notification infrastructure exists and is extended in this task.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | src/PropelIQ.Api/Modules/Booking/Services/BookingService.cs | Queue confirmation document job without blocking API response |
| CREATE | src/PropelIQ.Api/Modules/Notifications/Jobs/AppointmentConfirmationPdfJob.cs | Add Hangfire job for PDF and email processing |
| CREATE | src/PropelIQ.Api/Modules/Documents/Services/AppointmentPdfService.cs | Implement QuestPDF generation and persistence |
| CREATE | src/PropelIQ.Api/Modules/Documents/Models/AppointmentPdfPayload.cs | Define confirmation document data contract |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/EmailDeliveryService.cs | Add attachment send and retry behavior |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/NotificationLogService.cs | Track attempt count and failed state |
| CREATE | src/PropelIQ.Api/Modules/Documents/Controllers/AppointmentDocumentsController.cs | Provide direct PDF download endpoint |
| MODIFY | src/PropelIQ.Api/Program.cs | Register document generation/delivery services |

## External References
- https://www.questpdf.com/
- https://docs.hangfire.io/en/latest/background-methods/calling-methods-in-background.html
- https://learn.microsoft.com/dotnet/core/extensions/exponential-backoff

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [x] dotnet build succeeds for src/PropelIQ.Api
- [x] Booking API returns without waiting for PDF render/email delivery
- [x] Generated PDF includes required appointment/patient/instruction fields
- [x] Email with PDF attachment is delivered within expected SLA under nominal conditions
- [x] Failed sends retry up to 3 attempts with exponential backoff
- [x] Final failure writes `NotificationLog` with `Status = Failed` and `AttemptCount = 3`
- [x] Direct PDF download endpoint works independently of email status

## Implementation Checklist
- [x] Add async confirmation job trigger in booking flow
- [x] Implement QuestPDF generation service and payload mapping
- [x] Persist generated PDF reference/content for retrieval
- [x] Implement email attachment delivery with retry strategy
- [x] Persist per-attempt and terminal failure notification logs
- [x] Implement patient-authorized PDF download endpoint
- [x] Add robust logging for render and send failures
- [x] Build and verify full pipeline behavior
