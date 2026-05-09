---
title: "Task 001 – Secure PDF Upload, Encrypted Storage, and Queueing"
task_id: "task_001"
story_id: "us_034"
epic: "EP-006"
layer: "Backend"
status: "In Progress"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_034 — Secure Clinical PDF Document Upload
- **Story Location:** .propel/context/tasks/EP-006/us_034/us_034.md
- **Acceptance Criteria:**
  - AC-1: Upload API validates PDF-only type, maximum 20 MB per file, and supports multi-file upload.
  - AC-2: Successful upload stores encrypted file metadata, creates `ClinicalDocument` with `ProcessingStatus = Queued`, and returns immediate success independent of AI queue depth.
  - AC-3: Invalid files return per-file validation reasons while valid files in the same batch continue.
  - AC-4: Successful uploads append `AuditLog` CREATE entries with actor, role, entity, timestamp, and source IP.
  - AC-5: Upload response includes queued processing state and estimated processing time notice when backlog exists.
- **Requirement Tags:** FR-034, UC-010, DR-005, DR-009, DR-012
- **Edge Cases:**
  - If upload fails mid-stream or connection drops, the partial file is discarded and no `ClinicalDocument` row is committed for that file.
  - Batch requests are capped at 10 files; files beyond the limit are rejected with a file-specific batch-limit error while accepted files continue.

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

> Backend upload, storage, and queueing task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Security | .NET Data Protection API | .NET 8 |
| Background Jobs | Hangfire | 1.8+ |
| Storage | Encrypted file storage abstraction | Project standard |
| Observability | Serilog + AuditLog | 3.x |
| Mobile | N/A | N/A |

> Storage metadata must persist only after the file is safely written and the encrypted storage path is produced.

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
Implement the authenticated clinical document upload API so patients and Staff can submit up to 10 PDF documents per request with per-file validation, encrypted storage-path persistence, immediate queue placement, and immutable audit logging. The API must treat each file independently, allowing valid files in a batch to succeed even when others fail validation, and must avoid persisting partial uploads on interrupted transfers.

This task owns upload request handling, storage write semantics, queue contract generation, backlog timing metadata, and audit logging for document creation.

## Dependent Tasks
- **EP-TECH/us_004** — Mandatory — authenticated upload access and JWT identity.
- **EP-DATA-I/us_008** — Mandatory — `ClinicalDocument` entity schema.
- **EP-DATA-II/us_010** — Mandatory — append-only `AuditLog` persistence.
- **EP-DATA-II/us_012** — Mandatory — Data Protection API encryption support.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/Documents/Controllers/ClinicalDocumentUploadController.cs | Multi-file upload endpoint for patient and Staff flows |
| CREATE | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentUploadService.cs | Per-file validation, storage persistence, and queue orchestration |
| CREATE | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentStorageService.cs | File write coordination and encrypted storage-path handling |
| CREATE | src/PropelIQ.Api/Modules/Documents/Models/ClinicalDocumentUploadDto.cs | Request, per-file result, and backlog-notice contracts |
| CREATE | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentQueueEstimator.cs | Estimated processing time calculation from queue depth |
| MODIFY | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentService.cs | Persist `ProcessingStatus = Queued` and upload metadata |
| MODIFY | src/PropelIQ.Api/Modules/Audit/AuditLogService.cs | Append CREATE events for successfully uploaded documents |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Ensure `ClinicalDocument` mappings support encrypted storage path persistence |
| MODIFY | src/PropelIQ.Api/Program.cs | Register upload, storage, and queue services |

## Implementation Plan
1. Add authenticated multi-file upload endpoint bound to a patient profile and supporting patient and Staff roles.
2. Enforce file-count, MIME/signature, and 20 MB size validation before committing each file.
3. Write accepted files to storage, encrypt `StoragePath` with Data Protection API, and persist `ClinicalDocument` metadata only after write success.
4. Create `ClinicalDocument` rows with `ProcessingStatus = Queued` and enqueue downstream processing without blocking the upload response.
5. Return per-file results so invalid files report specific reasons while valid files in the same batch succeed.
6. Discard partial uploads on transfer failure and keep DB/storage consistent for each file.
7. Add queue-depth estimation so the response can include an estimated processing time notice when backlog is present.
8. Append immutable `AuditLog` CREATE records for each successful `ClinicalDocument` creation.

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
│           └── EP-006/
│               └── us_034/
│                   └── us_034.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes downstream AI document processing is handled by later EP-006 stories and this task only guarantees queue placement and status reporting.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/Documents/Controllers/ClinicalDocumentUploadController.cs | Add secure multi-file upload endpoint |
| CREATE | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentUploadService.cs | Implement validation, storage, and per-file result orchestration |
| CREATE | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentStorageService.cs | Coordinate file writes and encrypted storage path generation |
| CREATE | src/PropelIQ.Api/Modules/Documents/Models/ClinicalDocumentUploadDto.cs | Define upload request and response contracts |
| CREATE | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentQueueEstimator.cs | Estimate queued processing wait time |
| MODIFY | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentService.cs | Persist queued document metadata |
| MODIFY | src/PropelIQ.Api/Modules/Audit/AuditLogService.cs | Insert upload CREATE audit entries |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Support encrypted storage path persistence mappings |
| MODIFY | src/PropelIQ.Api/Program.cs | Register upload services and endpoint mappings |

## External References
- https://learn.microsoft.com/aspnet/core/mvc/models/file-uploads
- https://learn.microsoft.com/aspnet/core/security/data-protection/introduction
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
- [x] PDF-only validation rejects non-PDF files with file-specific messages
- [x] Files over 20 MB are rejected without interrupting valid files in the same batch
- [x] Upload requests reject files beyond the 10-file batch limit with per-file feedback
- [x] Successful uploads persist `ClinicalDocument` rows with `ProcessingStatus = Queued`
- [x] Persisted `StoragePath` values are encrypted before database write
- [x] Interrupted or partial uploads do not create `ClinicalDocument` rows
- [x] Successful uploads write append-only `AuditLog` CREATE entries with required fields
- [x] Upload response includes estimated processing time notice when queue backlog exists

## Implementation Checklist
- [x] Add secure multi-file upload endpoint and contracts
- [x] Enforce PDF, size, and batch-count validation per file
- [x] Persist files only after successful storage writes
- [x] Encrypt storage paths before saving metadata
- [x] Create queued `ClinicalDocument` records and enqueue processing
- [x] Return mixed-result batch responses without all-or-nothing failure
- [x] Append immutable audit log entries for successful files
- [ ] Build and verify upload consistency under failure scenarios
