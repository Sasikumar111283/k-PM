---
title: "Task 002 – Login UX, Role Redirect, and Navigation Gating"
task_id: "task_002"
story_id: "us_014"
epic: "EP-001"
layer: "Frontend"
status: "In Progress"
estimated_effort_hours: 6
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_014 — Patient Login with Role-Based Dashboard Redirect
- **Story Location:** .propel/context/tasks/EP-001/us_014/us_014.md
- **Acceptance Criteria:**
  - AC-1: SCR-003 valid login redirects to role-specific dashboard within 1 second.
  - AC-2: Patient navigation omits Staff/Admin-only routes entirely (not hidden placeholders).
  - AC-3: Invalid login renders generic "Invalid email or password" message.
  - AC-4: Locked account state renders lockout message and blocks further submission attempts.
  - AC-5: On 401 session-expired response, client clears session state and redirects to login.
- **Requirement Tags:** FR-001, FR-003, UC-001, NFR-007, NFR-009, UXR-001, UXR-202
- **Edge Cases:**
  - Multi-tab sessions may expire independently; first 401-triggered redirect should clear token state safely.
  - Unknown role returned from backend triggers logout, token clear, and login redirect with safe error banner.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-003-login.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-003 |
| **UXR Requirements** | UXR-001, UXR-202 |
| **Design Tokens** | .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens, .propel/context/docs/designsystem.md#41-button, .propel/context/docs/designsystem.md#42-textfield |

> Wireframe is available and must be referenced during implementation. SCR-003 required states from figma spec: Default, Loading, Error, Locked.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe (default, loading, error, locked)
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run `/analyze-ux` after implementation to verify visual alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| Auth Integration | JWT/refresh token contract from backend | .NET 8 API contract |
| Styling | Existing SPA styling system | Project standard |
| Backend Dependency | ASP.NET Core auth endpoints | .NET 8 LTS |
| Database | PostgreSQL (indirect via API) | 16 |
| Mobile | Responsive web | 320px+ |
| AI/ML | N/A | — |

> Keep role-routing and nav-gating logic centralized in existing auth/session context to avoid duplicated permission checks across page components.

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
Implement SCR-003 login interaction and post-auth navigation behavior for role-aware access. The frontend must consume backend login/refresh/session-expired contracts, route users to role-specific dashboards, and render role-scoped navigation that excludes unauthorized menu items from the DOM.

This task owns only frontend behavior: form state, error handling, redirect logic, role-based navigation rendering, and auth-interceptor handling for expired sessions. Backend token issuance and lockout semantics are owned by task_001.

## Dependent Tasks
- **EP-TECH/us_001/task_001** — Foundational — React SPA app shell and routing baseline must exist.
- **EP-TECH/us_004/task_001** — Foundational — JWT auth integration baseline must exist.
- **EP-001/us_014/task_001** — Mandatory — login, refresh, and session-expired API contracts must be available.
- **EP-001/us_013/task_003** — Recommended — auth page pattern and verification-message routing can be reused.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | `app/src/pages/auth/LoginPage.tsx` | Frontend — SCR-003 form behavior, loading/error/locked states |
| MODIFY | `app/src/services/authApi.ts` | Frontend — login/refresh API calls and typed error mapping |
| MODIFY | `app/src/context/AuthSessionContext.tsx` | Frontend — persist role, token lifecycle, and role-aware redirect helper |
| MODIFY | `app/src/router/AppRouter.tsx` | Frontend — route guards and role dashboard redirect table |
| MODIFY | `app/src/components/navigation/PrimaryNav.tsx` | Frontend — render role-filtered navigation items only |
| CREATE | `app/src/constants/roleRoutes.ts` | Frontend — single source of truth for role-to-dashboard mapping |
| CREATE | `app/src/utils/authErrorMapper.ts` | Frontend — normalize invalid credentials, lockout, and session-expired responses |
| MODIFY | `app/src/services/httpClient.ts` | Frontend — 401 session-expired interceptor and forced redirect flow |

## Implementation Plan
1. Update `LoginPage` to implement SCR-003 states (default, loading, error, locked) with visible labels and generic invalid-credential error messaging.
2. Add a role-to-dashboard mapping constant and call it after successful login response to enforce deterministic redirect by role.
3. Persist auth session payload (access token, refresh token, role, expiry metadata) via the existing auth context and trigger redirect within the same interaction cycle.
4. Implement error mapping for invalid credentials, locked-account response, and unknown-role response so UI behavior remains deterministic.
5. Update route guard logic so unknown or unauthorized role states force logout and redirect to login rather than rendering partial dashboards.
6. Filter `PrimaryNav` from an allowlist per role and ensure unauthorized links are not rendered into the DOM tree.
7. Add API client/interceptor handling for backend `401 Session expired` responses: clear session state, optional return-path capture, and redirect to login.
8. Validate UI fidelity and interaction timing against SCR-003 wireframe and UXR requirements across required breakpoints.
9. Sequential execution checklist:
  - Implement SCR-003 states and login submission flow.
  - Add centralized role-route mapping and redirect.
  - Apply role-based nav filtering (render exclusion).
  - Add 401 session-expired global handling.
  - Handle unknown role and lockout flows deterministically.
  - Validate accessibility labels and breakpoint fidelity.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── design.md
│       │   ├── designsystem.md
│       │   ├── figma_spec.md
│       │   └── models.md
│       ├── tasks/
│       │   └── EP-001/
│       │       ├── us_013/
│       │       │   └── task_003_fe_registration_verification_experience.md
│       │       └── us_014/
│       │           ├── us_014.md
│       │           └── task_001_be_login_rbac_lockout_session.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-003-login.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> This task assumes the SPA codebase already exists from foundational frontend stories and extends existing auth/navigation modules.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `app/src/pages/auth/LoginPage.tsx` | Implement SCR-003 stateful login UX and response mapping |
| MODIFY | `app/src/services/authApi.ts` | Add login/refresh client methods and typed error propagation |
| MODIFY | `app/src/context/AuthSessionContext.tsx` | Store session tokens, role, and redirect orchestration |
| MODIFY | `app/src/router/AppRouter.tsx` | Add role-based redirect and guarded route handling |
| MODIFY | `app/src/components/navigation/PrimaryNav.tsx` | Render role-allowlisted navigation only |
| CREATE | `app/src/constants/roleRoutes.ts` | Central role-to-dashboard mapping for Patient/Staff/Admin |
| CREATE | `app/src/utils/authErrorMapper.ts` | Normalize backend auth/session errors to UI-safe states |
| MODIFY | `app/src/services/httpClient.ts` | Handle `401 Session expired` with token clear and login redirect |

## External References
- https://react.dev/learn/conditional-rendering
- https://reactrouter.com/en/main/start/tutorial
- https://learn.microsoft.com/aspnet/core/security/authorization/roles
- https://www.w3.org/WAI/WCAG22/quickref/

## Build Commands
```bash
cd app
npm install
npm run build
npm run lint
```

## Implementation Validation Strategy
- [ ] `npm run build` succeeds for SPA
- [ ] Successful login redirects by role: Patient -> SCR-004, Staff -> SCR-013, Admin -> SCR-019
- [ ] Redirect occurs within 1 second in normal local execution path
- [ ] Invalid credentials show only generic "Invalid email or password" message
- [ ] Locked-account response renders lockout state and blocks login progression
- [x] Patient role does not render Staff/Admin navigation items in DOM
- [x] Any `401 Session expired` API response clears auth state and redirects to login
- [x] Unknown role payload triggers logout, safe error banner, and login redirect
- [x] Wireframe visual comparison completed at 375px, 768px, and 1440px
- [ ] `/analyze-ux` is run after implementation to verify layout/state compliance

## Implementation Checklist
- [x] Implement SCR-003 form with default/loading/error/locked states and visible labels
- [x] Add role-route mapping for Patient/Staff/Admin dashboards
- [x] Persist login session payload and execute deterministic post-login redirect
- [x] Map invalid credentials and lockout responses to safe user-facing states
- [x] Handle unknown roles by clearing auth and redirecting to login
- [x] Render navigation from role allowlist and exclude unauthorized entries from DOM
- [x] Add global 401 session-expired handling and redirect flow
- [x] Validate UI and responsiveness against SCR-003 wireframe and UXR requirements

## Implementation Notes (2026-05-08)
- Added centralized auth session context for login persistence, role validation, multi-tab sync, and forced sign-out on session-expired responses.
- Added protected router flow with role-gated dashboard routes and deterministic fallback navigation.
- Added primary navigation allowlist so unauthorized role links are not rendered in DOM.
- Upgraded SCR-003 login screen to default/loading/error/locked states with visible labels and generic invalid-credential messaging.
- Validated responsive login structure against wireframe breakpoints via Playwright snapshots at 375px, 768px, and 1440px.
- Local `npm run build` and `npm run lint` commands returned no terminal output in this environment; IDE diagnostics reported no TypeScript/ESLint errors under `app/src`.
