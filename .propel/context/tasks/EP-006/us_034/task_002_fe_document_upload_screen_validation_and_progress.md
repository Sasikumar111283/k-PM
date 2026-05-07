---
title: "Task 002 – Document Upload Screen Validation, Progress, and Queue Feedback"
task_id: "task_002"
story_id: "us_034"
epic: "EP-006"
layer: "Frontend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_034 — Secure Clinical PDF Document Upload
- **Story Location:** .propel/context/tasks/EP-006/us_034/us_034.md
- **Acceptance Criteria:**
  - AC-1: SCR-010 supports file picker and drag-and-drop with PDF-only validation and 20 MB per-file size enforcement before upload starts.
  - AC-2: Accepted files show upload progress and reach 100% on completion.
  - AC-3: Invalid files display inline file-specific errors while valid files in the same batch continue uploading.
  - AC-4: Successful uploads surface queued processing state and estimated processing time notice without waiting for AI processing.
  - AC-5: Upload interruptions allow retry for only the affected file without losing other completed uploads.
- **Requirement Tags:** FR-034, SCR-010, UXR-501, UXR-601, UXR-603
- **Edge Cases:**
  - When more than 10 files are selected, overflow files show a batch-limit error and accepted files continue.
  - If the AI processing pipeline is unavailable, SCR-010 shows a friendly message and `Manual Coding` CTA without exposing raw failures.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-010-document-upload.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-010 |
| **UXR Requirements** | UXR-501, UXR-601, UXR-603 |
| **Design Tokens** | .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens, .propel/context/docs/designsystem.md#41-button, .propel/context/docs/designsystem.md#411-alert-banner, .propel/context/docs/designsystem.md#52-toast-notifications |

> SCR-010 wireframe must be adjusted from broader file types to PDF-only behavior required by us_034 while preserving layout and state treatment.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe and required validation and retry states
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run /analyze-ux after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + upload state reducer | React 18 |
| Backend Dependency | ASP.NET Core document upload APIs | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Upload Transport | Browser File API + multipart upload | Web standard |
| Mobile | Responsive web | 320px+ |

> Progress indicators must appear within 200 ms of file selection or drop initiation per UXR-501.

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
Implement SCR-010 so authenticated patients and Staff can drag and drop or browse for PDF documents, see per-file validation feedback before upload, watch upload progress for accepted files, and receive immediate queued-processing confirmation after upload completes. The screen must handle mixed valid and invalid batches, provide retry affordances for interrupted files only, and display AI-unavailable messaging without blocking upload completion.

This task consumes the backend upload contract from task_001 and extends the existing document upload screen behavior.

## Dependent Tasks
- **EP-006/us_034/task_001** — Mandatory — secure upload API, queue metadata, and per-file result contracts.
- **EP-TECH/us_004** — Mandatory — authenticated patient and Staff SPA access.
- **EP-005/us_031/task_002** — Recommended — prior inline validation and state-preservation patterns.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | app/src/pages/documents/DocumentUploadPage.tsx | SCR-010 upload screen with picker, drag-drop, and queue messaging |
| CREATE | app/src/services/clinicalDocumentUploadApi.ts | Multipart upload client and retry helpers |
| CREATE | app/src/types/clinicalDocumentUpload.ts | Upload item, validation, and per-file result models |
| CREATE | app/src/components/documents/DocumentUploadZone.tsx | Accessible drag-and-drop and browse UI |
| CREATE | app/src/components/documents/UploadQueueList.tsx | Per-file progress, queued state, and retry rendering |
| MODIFY | app/src/components/common/InlineAlert.tsx | Support file-level validation and AI fallback notice styling |
| MODIFY | app/src/routes/AppRoutes.tsx | Add SCR-010 route wiring for patient and Staff access |
| MODIFY | app/src/pages/dashboard/PatientDashboardPage.tsx | Route patients into the document upload flow |

## Implementation Plan
1. Add SCR-010 page route and load upload state immediately on entry.
2. Restrict picker and drag-drop flow to PDF files and enforce 20 MB and 10-file rules before upload begins.
3. Render per-file inline validation errors so rejected files do not block accepted files.
4. Start visible progress indicators within 200 ms for accepted files and keep progress isolated per file.
5. Show queued processing state and estimated processing time notice as soon as upload completes.
6. Provide retry only for interrupted or failed files without re-uploading already completed files.
7. Add friendly AI-unavailable banner with `Manual Coding` CTA per UXR-603.
8. Preserve wireframe layout and responsive behavior while updating copy and accepted-format affordances to PDF-only.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── designsystem.md
│       │   └── figma_spec.md
│       ├── tasks/
│       │   └── EP-006/
│       │       └── us_034/
│       │           ├── task_001_be_secure_pdf_upload_storage_and_queueing.md
│       │           └── us_034.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-010-document-upload.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes later EP-006 stories will extend the uploaded-document list with processed AI output and conflict resolution states.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | app/src/pages/documents/DocumentUploadPage.tsx | Implement SCR-010 upload page |
| CREATE | app/src/services/clinicalDocumentUploadApi.ts | Add upload and retry API client |
| CREATE | app/src/types/clinicalDocumentUpload.ts | Define upload state and response models |
| CREATE | app/src/components/documents/DocumentUploadZone.tsx | Render drag-and-drop and browse upload zone |
| CREATE | app/src/components/documents/UploadQueueList.tsx | Render progress, queued state, and retry affordances |
| MODIFY | app/src/components/common/InlineAlert.tsx | Support inline upload and AI-fallback alert rendering |
| MODIFY | app/src/routes/AppRoutes.tsx | Add document upload route |
| MODIFY | app/src/pages/dashboard/PatientDashboardPage.tsx | Link dashboard entry point to SCR-010 |

## External References
- https://react.dev/learn/managing-state
- https://developer.mozilla.org/docs/Web/API/File
- https://www.w3.org/WAI/WCAG22/quickref/

## Build Commands
```bash
cd app
npm install
npm run build
npm run lint
```

## Implementation Validation Strategy
- [ ] npm run build succeeds for SPA
- [ ] File picker and drag-drop accept only PDF files before upload begins
- [ ] Files over 20 MB show inline per-file errors without blocking valid files
- [ ] Files beyond the 10-file limit show batch-limit errors per file
- [ ] Progress bar appears within 200 ms for accepted files and reaches 100% on completion
- [ ] Completed uploads show `Queued` status and estimated processing time notice immediately
- [ ] Interrupted files show retry action without affecting completed files
- [ ] Friendly AI-unavailable banner with `Manual Coding` CTA renders without raw error output
- [ ] Visual comparison completed at 375px, 768px, and 1440px
- [ ] /analyze-ux executed after implementation

## Implementation Checklist
- [ ] Add SCR-010 page route and upload API client
- [ ] Implement PDF-only picker and drag-drop validation
- [ ] Render per-file inline errors and mixed-result batches
- [ ] Implement per-file progress and queued-status rendering
- [ ] Add interrupted-upload retry behavior
- [ ] Add AI-unavailable banner and `Manual Coding` CTA
- [ ] Validate wireframe alignment and responsive behavior
- [ ] Validate accessibility and upload-state transitions
