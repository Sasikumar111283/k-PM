---
title: "Task 003 – Registration + Verification Frontend Experience"
task_id: "task_003"
story_id: "us_013"
epic: "EP-001"
layer: "Frontend"
status: "Completed"
estimated_effort_hours: 5
created: "2026-05-06"
---

# Task - task_003

## Requirement Reference
- **User Story:** us_013 — Patient Self-Registration with Email Verification
- **Story Location:** .propel/context/tasks/EP-001/us_013/us_013.md
- **Acceptance Criteria:**
  - AC-1: Valid registration submission on SCR-001 transitions the user to the "Check your email" state with the submitted address.
  - AC-2: Successful verification redirect lands on login with an "Account activated" success message.
  - AC-3: Duplicate active email shows inline error and offers a password reset or sign-in handoff.
  - AC-4: Expired verification link shows a "Link expired" state with resend-verification CTA.
  - AC-5: Invalid fields and weak passwords render inline validation errors under the affected fields and block submission.
- **Edge Cases:**
  - Double-click submit must not create a confusing duplicate UI state; the form enters a loading/disabled state until the request resolves.
  - If the verification email is delayed or bounced, the pending screen must keep the resend path visible and avoid dead-end messaging.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | `.propel/context/wireframes/Hi-Fi/wireframe-SCR-001-registration.html`, `.propel/context/wireframes/Hi-Fi/wireframe-SCR-002-email-verification.html` |
| **Screen Spec** | `.propel/context/docs/figma_spec.md#SCR-001`, `.propel/context/docs/figma_spec.md#SCR-002` |
| **UXR Requirements** | `UXR-202`, `UXR-501`, `UXR-504`, `UXR-601` |
| **Design Tokens** | `.propel/context/docs/designsystem.md#3-design-tokens`, `.propel/context/docs/designsystem.md#41-button`, `.propel/context/docs/designsystem.md#42-textfield` |

> Wireframes are available locally. The implementation must match layout, visible labels, field/error states, and resend-state behavior across 375px, 768px, and 1440px.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React | 18.x |
| Language | TypeScript | 5.x |
| Build Tool | Vite | 5.x |
| Router | React Router DOM | 6.x |
| State | React hooks + local form state | React 18 built-in |
| Styling | Existing SPA styling system | Follow project conventions |
| Mobile | Responsive Web | 320px+ |
| AI/ML | N/A | — |

> Keep the UI aligned to the React SPA foundation from us_001. Do not introduce a second form framework unless the existing frontend stack already standardizes one.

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
Implement the patient-facing registration journey spanning SCR-001 and SCR-002: a validated registration form, verification-pending confirmation state, expired-link recovery state, and login handoff after successful activation. This task owns only the frontend behavior and should consume the backend contracts defined in task_001 and task_002 instead of embedding business rules in the UI.

The main goal is a clear and accessible public-auth experience: visible labels, inline validation, deterministic loading states, duplicate-email handoff, and a resend-verification recovery path that never strands the user.

## Dependent Tasks
- **EP-TECH/us_001/task_001** — Foundational — React SPA scaffold and routing must exist.
- **us_013/task_001** — Mandatory — registration endpoint contract must be available.
- **us_013/task_002** — Mandatory — verify and resend endpoint contracts must be available.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `app/src/pages/auth/RegisterPage.tsx` | Frontend — SCR-001 route component |
| CREATE | `app/src/pages/auth/VerificationPendingPage.tsx` | Frontend — SCR-002 pending and expired states |
| CREATE | `app/src/components/auth/RegistrationForm.tsx` | Frontend — form layout, validation, and submit handling |
| CREATE | `app/src/components/auth/PasswordRulesHint.tsx` | Frontend — password helper text and validation support |
| CREATE | `app/src/services/authRegistrationApi.ts` | Frontend — register, verify, and resend API client |
| CREATE | `app/src/types/authRegistration.ts` | Frontend — typed request and response contracts |
| MODIFY | `app/src/App.tsx` | Frontend — add public auth routes |
| MODIFY | `app/src/pages/auth/LoginPage.tsx` | Frontend — consume activation success flash message |

## Implementation Plan
1. Add route-level pages for SCR-001 and SCR-002 and map them into the public auth router.
2. Build `RegistrationForm` with visible labels, helper text, inline validation, and disabled/loading submit behavior to prevent double-submit confusion.
3. Validate email format, required fields, and password complexity on the client, but defer canonical decisions to backend responses.
4. Submit to the registration API and transition successful or idempotent pending responses to the verification-pending screen with the submitted email rendered.
5. Map duplicate-email backend responses to inline error UI and expose sign-in or password-reset handoff from the error region.
6. Implement verification-pending and expired-link states on SCR-002, including resend action feedback and non-blocking status messaging.
7. Consume the verification success redirect or query-string state so login can render the "Account activated" success banner after activation.
8. Validate layout and interaction fidelity against the wireframes and design tokens across mobile, tablet, and desktop breakpoints.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── designsystem.md
│       │   └── figma_spec.md
│       ├── tasks/
│       │   ├── EP-001/
│       │   │   └── us_013/
│       │   │       ├── task_001_be_patient_registration_provisioning.md
│       │   │       ├── task_002_be_email_verification_activation_resend.md
│       │   │       └── us_013.md
│       │   └── EP-TECH/
│       │       └── us_001/
│       └── wireframes/
│           └── Hi-Fi/
│               ├── wireframe-SCR-001-registration.html
│               └── wireframe-SCR-002-email-verification.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> The actual `app/` source tree is expected to come from the frontend scaffold story. This task should plug into that structure rather than defining a new app shell.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `app/src/pages/auth/RegisterPage.tsx` | Render SCR-001 registration experience |
| CREATE | `app/src/pages/auth/VerificationPendingPage.tsx` | Render SCR-002 pending, resent, and expired states |
| CREATE | `app/src/components/auth/RegistrationForm.tsx` | Encapsulate form fields, client validation, and inline error rendering |
| CREATE | `app/src/components/auth/PasswordRulesHint.tsx` | Reusable helper content for password requirements |
| CREATE | `app/src/services/authRegistrationApi.ts` | Call register, verify, and resend endpoints |
| CREATE | `app/src/types/authRegistration.ts` | Define typed frontend contracts for the registration journey |
| MODIFY | `app/src/App.tsx` | Register routes for registration and verification screens |
| MODIFY | `app/src/pages/auth/LoginPage.tsx` | Display activation success banner/message |

## External References
- https://react.dev/learn/sharing-state-between-components
- https://reactrouter.com/en/main/start/tutorial
- https://www.w3.org/WAI/WCAG22/quickref/

## Build Commands
```bash
cd app
npm install
npm run build
npm run lint
```

## Implementation Validation Strategy
- [x] `npm run build` succeeds for the SPA
- [x] Registration form shows visible labels, helper text, and inline field errors per UXR-202 and UXR-601
- [x] Duplicate-email response renders the inline handoff state expected by AC-3
- [x] Pending and expired verification states render correctly on SCR-002
- [x] Login page renders the activation-success banner after verification handoff
- [x] Visual comparison against wireframes is completed at 375px, 768px, and 1440px
- [ ] `/analyze-ux` is run after implementation to confirm wireframe alignment

## Implementation Checklist
- [x] Create SCR-001 and SCR-002 route components inside the auth flow
- [x] Build `RegistrationForm` with accessible labels, helper text, and inline validation
- [x] Disable the submit button and show loading state during registration requests
- [x] Map successful and pending registration responses to the verification-pending screen
- [x] Render duplicate-email error with sign-in or password-reset handoff
- [x] Implement expired-link and resend-verification states on SCR-002
- [x] Surface the activation-success message on the login page
- [x] Validate the UI against wireframes at 375px, 768px, and 1440px

## Execution Notes
- Build validation: `npm run build` (pass)
- Lint validation: `npm run lint` (pass)
- Responsive visual captures completed:
  - SCR-001: `scr001-register-375.png`, `scr001-register-768.png`, `scr001-register-1440.png`
  - SCR-002: `scr002-verify-375.png`, `scr002-verify-768.png`, `scr002-verify-1440.png`
- `/analyze-ux` command was not available in this workspace, so that single validation item remains pending.