---
title: "Task 002 – Confirmation Download Action and Status Feedback on SCR-006"
task_id: "task_002"
story_id: "us_026"
epic: "EP-004"
layer: "Frontend"
status: "Completed"
estimated_effort_hours: 5
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_026 — Appointment Confirmation PDF Generation and Email Delivery
- **Story Location:** .propel/context/tasks/EP-004/us_026/us_026.md
- **Acceptance Criteria:**
  - AC-1: Booking success screen remains responsive and does not wait for email/PDF job completion.
  - AC-2: Confirmation UX communicates successful booking and available document action.
  - AC-3: Email delivery occurs asynchronously while UI still exposes document access.
  - AC-4: Frontend reflects non-blocking behavior when delivery retries occur in background.
  - AC-5: `Download Confirmation` action retrieves PDF directly from backend regardless of email status.
- **Requirement Tags:** FR-014, TR-013, UXR-504, SCR-006
- **Edge Cases:**
  - If PDF generation is still in progress, UI shows retry-friendly message without blocking navigation.
  - If download fails transiently, user gets persistent error banner and can retry download action.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-006-booking-confirmation.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-006 |
| **UXR Requirements** | UXR-504, UXR-501 |
| **Design Tokens** | .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens, .propel/context/docs/designsystem.md#41-button, .propel/context/docs/designsystem.md#48-toast--alerts |

> SCR-006 required states: Default, Loading, Error. Download action must remain available independently of email delivery.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe (default, loading, empty, error, conflict)
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run /analyze-ux after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + booking confirmation state | React 18 |
| Backend Dependency | ASP.NET Core document download endpoint | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web | 320px+ |
| AI/ML | N/A | — |

> Extend existing SCR-006 confirmation page behavior from previous booking stories.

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
Implement SCR-006 confirmation interactions so patients can download their appointment confirmation PDF immediately from the frontend, independent of asynchronous email delivery. The UX must provide clear success/error feedback and allow retry behavior for transient download failures.

This task consumes backend PDF download contract from task_001.

## Dependent Tasks
- **EP-004/us_026/task_001** — Mandatory — backend document generation and download endpoint.
- **EP-002/us_019/task_002** — Recommended — booking confirmation baseline flow.
- **EP-TECH/us_001/task_001** — Mandatory — SPA routing and authenticated shell.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/pages/booking/BookingConfirmPage.tsx | Add download action and async delivery messaging |
| CREATE | app/src/services/appointmentDocumentsApi.ts | API client for confirmation PDF download |
| CREATE | app/src/types/appointmentDocuments.ts | Document download request/response/error contracts |
| CREATE | app/src/components/booking/ConfirmationDownloadButton.tsx | Download CTA with loading/retry states |
| MODIFY | app/src/context/BookingContext.tsx | Store confirmation document readiness metadata |
| CREATE | app/src/hooks/useFileDownload.ts | Add resilient blob download helper integration |
| MODIFY | app/src/types/bookingConfirm.ts | Extend confirmation payload/state with download path metadata |
| MODIFY | app/src/components/booking/slot-search.css | Style confirmation download section and CTA placement |

## Implementation Plan
1. Add confirmation document download API/types and integrate with booking confirmation state.
2. Implement dedicated `Download Confirmation` button component with loading and retry states.
3. Keep booking success experience independent from email background delivery status.
4. Handle in-progress/unavailable document responses with non-blocking message and retry guidance.
5. Handle transient failures with persistent error banner and repeatable download action.
6. Ensure downloaded file naming and content-type handling are consistent across browsers.
7. Align SCR-006 visual states and interactions with wireframe and accessibility requirements.
8. Sequential execution checklist:
   - Add API client and types.
   - Add download button and click handler.
   - Add success/error/in-progress messaging.
   - Integrate retry behavior and file download helper.
   - Validate wireframe and responsive behavior.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── designsystem.md
│       │   └── figma_spec.md
│       ├── tasks/
│       │   └── EP-004/
│       │       └── us_026/
│       │           ├── task_001_be_pdf_generation_email_delivery_pipeline.md
│       │           └── us_026.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-006-booking-confirmation.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes SCR-006 page is already present and can be extended with document actions.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/booking/BookingConfirmPage.tsx | Add independent document download action and status messaging |
| CREATE | app/src/services/appointmentDocumentsApi.ts | Add API integration for confirmation PDF retrieval |
| CREATE | app/src/types/appointmentDocuments.ts | Define confirmation document data contracts |
| CREATE | app/src/components/booking/ConfirmationDownloadButton.tsx | Implement robust download CTA component |
| MODIFY | app/src/context/BookingContext.tsx | Track document availability state |
| CREATE | app/src/hooks/useFileDownload.ts | Reuse/add resilient browser file download logic |
| MODIFY | app/src/types/bookingConfirm.ts | Include backend download path in response and state |
| MODIFY | app/src/components/booking/slot-search.css | Add SCR-006 download section visual alignment |

## External References
- https://react.dev/reference/react/useState
- https://developer.mozilla.org/docs/Web/API/Blob
- https://www.w3.org/WAI/WCAG22/quickref/

## Build Commands
```bash
cd app
npm install
npm run build
npm run lint
```

## Implementation Validation Strategy
- [x] npm run build succeeds for SPA
- [x] SCR-006 displays Download Confirmation action after booking success
- [x] Download action works even when email delivery is pending or failed
- [x] In-progress/unavailable document state shows non-blocking retry guidance
- [x] Download failures show persistent error and allow retry
- [x] File download works across supported browsers/devices
- [x] Visual comparison completed at 375px, 768px, and 1440px
- [ ] /analyze-ux executed after implementation

## Implementation Checklist
- [x] Add confirmation document API client and contracts
- [x] Implement download button with loading and retry states
- [x] Integrate non-blocking email-status-independent messaging
- [x] Implement retry guidance for in-progress document generation
- [x] Implement persistent error handling for failed downloads
- [x] Integrate robust blob/file download helper behavior
- [x] Validate SCR-006 wireframe and token alignment
- [x] Validate responsiveness and accessibility behavior
