# Information Architecture — ClinIQ

## 1. Wireframe Specification

**Fidelity Level**: High
**Screen Type**: Responsive Web (Desktop-first, 1440px canvas)
**Viewport**: 1440 × 900px (desktop), 768 × 1024px (tablet), 375 × 812px (mobile)
**Source**: [figma_spec.md](../docs/figma_spec.md) · [designsystem.md](../docs/designsystem.md)

---

## 2. System Overview

ClinIQ is a Unified Patient Access & Clinical Intelligence Platform. It enables:

- **Patients** to search and book appointments, complete AI or manual intake, upload clinical documents, and track their visit status.
- **Staff** to manage same-day queues, register walk-in patients, review AI-extracted clinical conflicts, and approve ICD-10/CPT coding suggestions.
- **Admins** to manage user accounts, configure RBAC policies, and query the immutable audit log.

The platform is built on React 18 / Next.js 14 (frontend) and ASP.NET Core 9 (backend) with PostgreSQL + pgvector for clinical data and AI embeddings. All AI outputs require explicit human confirmation before persisting to authoritative clinical records.

---

## 3. Wireframe References

### HTML Wireframes

| Screen ID | Screen Name | File Path | Priority | Fidelity | Date |
|---|---|---|---|---|---|
| SCR-001 | Login / Authentication | [Hi-Fi/wireframe-SCR-001-login.html](Hi-Fi/wireframe-SCR-001-login.html) | P0 | High | 2026-04-16 |
| SCR-002 | Forgot Password | [Hi-Fi/wireframe-SCR-002-forgot-password.html](Hi-Fi/wireframe-SCR-002-forgot-password.html) | P1 | High | 2026-04-16 |
| SCR-003 | Patient Home / Dashboard | [Hi-Fi/wireframe-SCR-003-patient-home.html](Hi-Fi/wireframe-SCR-003-patient-home.html) | P0 | High | 2026-04-16 |
| SCR-004 | Slot Search & Availability | [Hi-Fi/wireframe-SCR-004-slot-search.html](Hi-Fi/wireframe-SCR-004-slot-search.html) | P0 | High | 2026-04-16 |
| SCR-005 | Slot Selection & Booking Initiation | [Hi-Fi/wireframe-SCR-005-slot-selection.html](Hi-Fi/wireframe-SCR-005-slot-selection.html) | P0 | High | 2026-04-16 |
| SCR-006 | Booking Confirmation Summary | [Hi-Fi/wireframe-SCR-006-booking-confirmation.html](Hi-Fi/wireframe-SCR-006-booking-confirmation.html) | P0 | High | 2026-04-16 |
| SCR-007 | AI Conversational Intake | [Hi-Fi/wireframe-SCR-007-ai-intake.html](Hi-Fi/wireframe-SCR-007-ai-intake.html) | P0 | High | 2026-04-16 |
| SCR-008 | Manual Intake Form | [Hi-Fi/wireframe-SCR-008-manual-intake.html](Hi-Fi/wireframe-SCR-008-manual-intake.html) | P0 | High | 2026-04-16 |
| SCR-009 | Intake Review & Submit | [Hi-Fi/wireframe-SCR-009-intake-review.html](Hi-Fi/wireframe-SCR-009-intake-review.html) | P0 | High | 2026-04-16 |
| SCR-010 | Clinical Document Upload | [Hi-Fi/wireframe-SCR-010-document-upload.html](Hi-Fi/wireframe-SCR-010-document-upload.html) | P1 | High | 2026-04-16 |
| SCR-011 | Document Upload Status | [Hi-Fi/wireframe-SCR-011-upload-status.html](Hi-Fi/wireframe-SCR-011-upload-status.html) | P1 | High | 2026-04-16 |
| SCR-012 | Staff Home / Operational Dashboard | [Hi-Fi/wireframe-SCR-012-staff-dashboard.html](Hi-Fi/wireframe-SCR-012-staff-dashboard.html) | P0 | High | 2026-04-16 |
| SCR-013 | Same-Day Queue & Walk-In Registration | [Hi-Fi/wireframe-SCR-013-same-day-queue.html](Hi-Fi/wireframe-SCR-013-same-day-queue.html) | P0 | High | 2026-04-16 |
| SCR-014 | Patient Profile 360 View | [Hi-Fi/wireframe-SCR-014-patient-profile-360.html](Hi-Fi/wireframe-SCR-014-patient-profile-360.html) | P0 | High | 2026-04-16 |
| SCR-015 | Conflict Review Panel | [Hi-Fi/wireframe-SCR-015-conflict-review.html](Hi-Fi/wireframe-SCR-015-conflict-review.html) | P0 | High | 2026-04-16 |
| SCR-016 | ICD-10/CPT Coding Workspace | [Hi-Fi/wireframe-SCR-016-coding-workspace.html](Hi-Fi/wireframe-SCR-016-coding-workspace.html) | P0 | High | 2026-04-16 |
| SCR-017 | Conflict Resolution Detail | [Hi-Fi/wireframe-SCR-017-conflict-detail.html](Hi-Fi/wireframe-SCR-017-conflict-detail.html) | P0 | High | 2026-04-16 |
| SCR-018 | User Management | [Hi-Fi/wireframe-SCR-018-user-management.html](Hi-Fi/wireframe-SCR-018-user-management.html) | P1 | High | 2026-04-16 |
| SCR-019 | Audit Log Viewer | [Hi-Fi/wireframe-SCR-019-audit-log.html](Hi-Fi/wireframe-SCR-019-audit-log.html) | P1 | High | 2026-04-16 |
| SCR-020 | Session Timeout Warning | [Hi-Fi/wireframe-SCR-020-session-timeout.html](Hi-Fi/wireframe-SCR-020-session-timeout.html) | P0 | High | 2026-04-16 |
| SCR-021 | 404 / Not Found | [Hi-Fi/wireframe-SCR-021-not-found.html](Hi-Fi/wireframe-SCR-021-not-found.html) | P1 | High | 2026-04-16 |

### Component Inventory

**Reference**: See [component-inventory.md](component-inventory.md) for detailed component documentation including:

- Complete component specifications (variants, states, responsive behaviour)
- Component placement per screen
- Accessibility (ARIA, keyboard navigation)
- Reusability analysis and implementation priority

### Design Tokens Applied

**Reference**: See [design-tokens-applied.md](design-tokens-applied.md) for full token documentation:

- Color palette (brand, semantic, severity, neutral)
- Typography scale (IBM Plex Sans, H1–Caption)
- Spacing system (4px base, 4–64px scale)
- Shadow / radius / motion tokens

---

## 4. User Personas & Flows

### Persona 1: Patient

- **Role**: End user booking appointments and completing clinical intake
- **Goals**: Book appointments quickly, complete intake with minimal friction (AI or manual), upload medical history, receive reminders
- **Key Screens**: SCR-001, SCR-003–SCR-011, SCR-020
- **Primary Flow**: SCR-001 → SCR-003 → SCR-004 → SCR-005 → SCR-007 → SCR-009 → SCR-006
- **Wireframe References**: [FL-001](Hi-Fi/wireframe-SCR-007-ai-intake.html), [FL-002](Hi-Fi/wireframe-SCR-008-manual-intake.html), [FL-003](Hi-Fi/wireframe-SCR-005-slot-selection.html), [FL-004](Hi-Fi/wireframe-SCR-010-document-upload.html)
- **Decision Points**: AI intake vs. manual intake mode; preferred slot swap opt-in

### Persona 2: Staff

- **Role**: Front desk / clinical support
- **Goals**: Efficiently register walk-in patients, manage same-day queue, review clinical conflicts, approve coding suggestions
- **Key Screens**: SCR-001, SCR-012–SCR-017, SCR-020
- **Primary Flow**: SCR-001 → SCR-012 → SCR-013 / SCR-015 / SCR-016
- **Wireframe References**: [FL-005](Hi-Fi/wireframe-SCR-013-same-day-queue.html), [FL-006](Hi-Fi/wireframe-SCR-015-conflict-review.html)
- **Decision Points**: Walk-in new vs. existing patient; conflict resolve vs. dismiss; approve vs. reject AI codes

### Persona 3: Admin

- **Role**: Platform administrator
- **Goals**: Manage user accounts and RBAC roles, audit platform activity, configure system policies
- **Key Screens**: SCR-001, SCR-018–SCR-019, SCR-020
- **Primary Flow**: SCR-001 → SCR-018 → SCR-019
- **Wireframe References**: [SCR-018](Hi-Fi/wireframe-SCR-018-user-management.html), [SCR-019](Hi-Fi/wireframe-SCR-019-audit-log.html)
- **Decision Points**: Create vs. edit user; filter audit log by date / actor / resource type

### User Flow Diagrams

| Flow ID | Flow Name | Entry Wireframe | Exit Wireframe |
|---|---|---|---|
| FL-001 | Patient books with AI intake | [SCR-001](Hi-Fi/wireframe-SCR-001-login.html) | [SCR-006](Hi-Fi/wireframe-SCR-006-booking-confirmation.html) |
| FL-002 | Patient books with manual intake | [SCR-001](Hi-Fi/wireframe-SCR-001-login.html) | [SCR-006](Hi-Fi/wireframe-SCR-006-booking-confirmation.html) |
| FL-003 | Preferred slot swap registration | [SCR-005](Hi-Fi/wireframe-SCR-005-slot-selection.html) | [SCR-003](Hi-Fi/wireframe-SCR-003-patient-home.html) |
| FL-004 | Clinical document upload | [SCR-003](Hi-Fi/wireframe-SCR-003-patient-home.html) | [SCR-011](Hi-Fi/wireframe-SCR-011-upload-status.html) |
| FL-005 | Staff walk-in + queue | [SCR-012](Hi-Fi/wireframe-SCR-012-staff-dashboard.html) | [SCR-013](Hi-Fi/wireframe-SCR-013-same-day-queue.html) |
| FL-006 | Staff conflict review + coding | [SCR-012](Hi-Fi/wireframe-SCR-012-staff-dashboard.html) | [SCR-016](Hi-Fi/wireframe-SCR-016-coding-workspace.html) |

---

## 5. Screen Hierarchy

### Level 0: Public (Unauthenticated)

- **SCR-001** — Login / Authentication (P0) — [Wireframe](Hi-Fi/wireframe-SCR-001-login.html)
  - Description: Full-page centred login form; ClinIQ wordmark; email + password; submit triggers JWT auth + Redis session
  - User Entry Point: Yes — all authenticated flows begin here
  - Key Components: TextField (×2), Button-Primary (×1), Alert, Link

- **SCR-002** — Forgot Password (P1) — [Wireframe](Hi-Fi/wireframe-SCR-002-forgot-password.html)
  - Description: Email entry form; triggers password-reset email; success/error states
  - Parent Screen: SCR-001
  - Key Components: TextField (×1), Button-Primary (×1), Alert

### Level 1: Patient Portal

- **SCR-003** — Patient Home / Dashboard (P0) — [Wireframe](Hi-Fi/wireframe-SCR-003-patient-home.html)
  - Description: Upcoming appointments list, quick actions panel, notification count, document status card
  - User Entry Point: Yes (post patient login redirect)
  - Key Components: Card, StatusBadge, Header, SidebarNav

- **SCR-004** — Slot Search & Availability (P0) — [Wireframe](Hi-Fi/wireframe-SCR-004-slot-search.html)
  - Description: Filter controls (provider, location, date); slot grid with SlotCards; empty state with waitlist CTA
  - Parent Screen: SCR-003
  - Key Components: Select (×2), DatePicker, SlotCard (×N), EmptyState, Pagination

- **SCR-005** — Slot Selection & Booking Initiation (P0) — [Wireframe](Hi-Fi/wireframe-SCR-005-slot-selection.html)
  - Description: Selected slot summary; preferred slot swap toggle; insurance pre-check result; proceed to intake CTA
  - Parent Screen: SCR-004
  - Key Components: SlotCard, Toggle, Modal (swap), InsuranceStatusBanner, Button (×2)

- **SCR-006** — Booking Confirmation Summary (P0) — [Wireframe](Hi-Fi/wireframe-SCR-006-booking-confirmation.html)
  - Description: Booking summary card (date/time/provider/location); PDF download; return to dashboard — single viewport at 1440px (UXR-503)
  - Parent Screen: SCR-009
  - Key Components: SummaryCard, Button (×2), Alert-success

- **SCR-007** — AI Conversational Intake (P0) — [Wireframe](Hi-Fi/wireframe-SCR-007-ai-intake.html)
  - Description: Chat thread; AI prompts + patient responses; AiBadge on AI messages; mode switch to manual; loading skeleton bubbles
  - Parent Screen: SCR-005
  - Key Components: ChatBubble (AI + patient), TextField, AiBadge, Skeleton, Alert

- **SCR-008** — Manual Intake Form (P0) — [Wireframe](Hi-Fi/wireframe-SCR-008-manual-intake.html)
  - Description: Multi-section form (demographics, symptoms, medications, insurance); inline validation (UXR-603); mode switch to AI
  - Parent Screen: SCR-005
  - Key Components: TextField (×N), Select (×N), DatePicker, Button (×2), Alert

- **SCR-009** — Intake Review & Submit (P0) — [Wireframe](Hi-Fi/wireframe-SCR-009-intake-review.html)
  - Description: Read-only review of all intake answers; insurance pre-check result banner; confirm + submit
  - Parent Screen: SCR-007 / SCR-008
  - Key Components: ReviewList, InsuranceStatusBanner, Button (×2)

- **SCR-010** — Clinical Document Upload (P1) — [Wireframe](Hi-Fi/wireframe-SCR-010-document-upload.html)
  - Description: Drag-drop FileDropzone; file list with MIME/size validation; progress per file; submit triggers async extraction
  - Parent Screen: SCR-003
  - Key Components: FileDropzone, DocumentCard (×N), Alert, Button

- **SCR-011** — Document Upload Status (P1) — [Wireframe](Hi-Fi/wireframe-SCR-011-upload-status.html)
  - Description: Per-document extraction status (processing/complete/failed); ProgressCard; polling indicators (UXR-003)
  - Parent Screen: SCR-010
  - Key Components: ProgressCard, StatusBadge, Button, Alert-error (retry)

### Level 2: Staff Operations

- **SCR-012** — Staff Home / Operational Dashboard (P0) — [Wireframe](Hi-Fi/wireframe-SCR-012-staff-dashboard.html)
  - Description: Critical conflict alert banners; queue summary card; quick action buttons; pending coding count
  - User Entry Point: Yes (post staff login redirect)
  - Key Components: Alert (Critical), QueueSummaryCard, ConflictBadge, Button (×N)

- **SCR-013** — Same-Day Queue & Walk-In Registration (P0) — [Wireframe](Hi-Fi/wireframe-SCR-013-same-day-queue.html)
  - Description: DataTable (queue with arrival status, position, patient name); "Register walk-in" opens Drawer; "Mark arrived" CTA per row
  - Parent Screen: SCR-012
  - Key Components: DataTable, Drawer (walk-in form), StatusBadge, Button (×2), TextField (×3)

- **SCR-014** — Patient Profile 360 View (P0) — [Wireframe](Hi-Fi/wireframe-SCR-014-patient-profile-360.html)
  - Description: Patient header (avatar, demographics, PHI lock); tabs (Overview, Documents, Conflicts, Coding); tabbed content with AI/severity badges
  - Parent Screen: SCR-012 / SCR-013
  - Key Components: Tabs (×4), AiBadge, SeverityBadge, DocumentCard, DataList, PHI indicator

- **SCR-015** — Conflict Review Panel (P0) — [Wireframe](Hi-Fi/wireframe-SCR-015-conflict-review.html)
  - Description: List of ConflictCards with severity badges; Critical alert modal; resolve/dismiss per conflict; empty state
  - Parent Screen: SCR-012 / SCR-014
  - Key Components: ConflictCard, SeverityBadge, Button (×2), EmptyState, Modal (critical alert)

- **SCR-016** — ICD-10/CPT Coding Workspace (P0) — [Wireframe](Hi-Fi/wireframe-SCR-016-coding-workspace.html)
  - Description: Patient summary panel; AI-generated code suggestion cards with AiBadge + EvidencePanel; approve/reject/manual CTA; circuit-breaker degraded mode banner
  - Parent Screen: SCR-014
  - Key Components: CodeSuggestionCard, AiBadge, EvidencePanel, Button (×3), Alert-ai, Alert-warning (degraded)

- **SCR-017** — Conflict Resolution Detail (P0) — [Wireframe](Hi-Fi/wireframe-SCR-017-conflict-detail.html)
  - Description: Full conflict details with source document excerpt; resolution note textarea; confirm/back; SeverityBadge
  - Parent Screen: SCR-015
  - Key Components: ConflictDetailView, SourceDocumentPanel, SeverityBadge, Textarea, Button (×2)

### Level 3: Admin

- **SCR-018** — User Management (P1) — [Wireframe](Hi-Fi/wireframe-SCR-018-user-management.html)
  - Description: User DataTable (name, email, role, status); create/edit user modal; role select; deactivate action
  - User Entry Point: Yes (post admin login redirect)
  - Key Components: DataTable, Modal (create/edit), TextField (×3), Select, Button (×2)

- **SCR-019** — Audit Log Viewer (P1) — [Wireframe](Hi-Fi/wireframe-SCR-019-audit-log.html)
  - Description: Server-paginated audit DataTable; date-range + type filters; export to CSV; read-only
  - Parent Screen: SCR-018
  - Key Components: DataTable, DateRangePicker, Select (×2), Button (export)

### Level 4: Shared Overlays

- **SCR-020** — Session Timeout Warning (P0) — [Wireframe](Hi-Fi/wireframe-SCR-020-session-timeout.html)
  - Description: Modal overlay on any authenticated screen; MM:SS countdown; "Extend session" (primary) + "Sign out" (ghost) CTAs; red pulse at ≤30s
  - Parent Screen: All authenticated screens
  - Key Components: Modal, CountdownTimer, Button (×2)

- **SCR-021** — 404 / Not Found (P1) — [Wireframe](Hi-Fi/wireframe-SCR-021-not-found.html)
  - Description: Centred empty state; "Return to dashboard" CTA; no sidebar
  - Parent Screen: Any broken URL
  - Key Components: EmptyState, Button (×2)

### Screen Priority Legend

| Priority | Definition |
|---|---|
| **P0** | Critical path — must-have for MVP launch |
| **P1** | Core functionality — high priority immediately post-MVP |

### Modal / Overlay Inventory

| Modal Name | Type | Trigger | Parent Screen(s) | Wireframe | Priority |
|---|---|---|---|---|---|
| Session Timeout Warning | Modal | 13-min inactivity (UXR-204) | All authenticated screens | [SCR-020](Hi-Fi/wireframe-SCR-020-session-timeout.html) | P0 |
| Slot Conflict Alert | Toast | HTTP 409 concurrent booking | SCR-005 | Inline in [SCR-005](Hi-Fi/wireframe-SCR-005-slot-selection.html) | P0 |
| Swap Preference Confirmation | Modal | Patient enables swap toggle | SCR-005 | Inline in [SCR-005](Hi-Fi/wireframe-SCR-005-slot-selection.html) | P0 |
| Insurance Pre-Check Result | Banner | Intake submit | SCR-009 | Inline in [SCR-009](Hi-Fi/wireframe-SCR-009-intake-review.html) | P0 |
| Conflict Critical Alert | Modal | Extraction raises Critical conflict | SCR-012, SCR-015 | Inline in [SCR-012](Hi-Fi/wireframe-SCR-012-staff-dashboard.html) | P0 |
| AI Unavailable Degraded Mode | Banner | Circuit breaker open | SCR-016 | Inline in [SCR-016](Hi-Fi/wireframe-SCR-016-coding-workspace.html) | P0 |
| Code Approval Confirm Dialog | Dialog | Staff clicks "Approve Codes" | SCR-016 | Inline in [SCR-016](Hi-Fi/wireframe-SCR-016-coding-workspace.html) | P0 |
| Walk-In Account Creation Drawer | Drawer | Staff clicks "Register walk-in" | SCR-013 | Inline in [SCR-013](Hi-Fi/wireframe-SCR-013-same-day-queue.html) | P0 |
| Conflict Resolution Confirm Dialog | Dialog | Staff resolves conflict | SCR-017 | Inline in [SCR-017](Hi-Fi/wireframe-SCR-017-conflict-detail.html) | P0 |

**Modal Behaviour Notes:**

- All modals trap keyboard focus (tab cycles within modal only)
- All modals closeable via ESC key and close button
- Focus returns to trigger element on close
- ARIA: `role="dialog"`, `aria-modal="true"`, `aria-labelledby="[modal-title-id]"`
- Responsive: Desktop modal → mobile full-screen drawer transformation

---

## 6. Navigation Architecture

```text
ClinIQ Platform
├── [Public] SCR-001 Login ─────────────────── wireframe-SCR-001-login.html
│             └── SCR-002 Forgot Password ──── wireframe-SCR-002-forgot-password.html
│
├── [Patient Portal] Role-scoped sidebar nav
│   ├── SCR-003 Patient Home ─────────────── wireframe-SCR-003-patient-home.html
│   │   ├── → SCR-004 Slot Search ──────── wireframe-SCR-004-slot-search.html
│   │   │    └── → SCR-005 Slot Selection ─ wireframe-SCR-005-slot-selection.html
│   │   │         ├── → SCR-007 AI Intake ── wireframe-SCR-007-ai-intake.html
│   │   │         │    └── → SCR-009 Review ─ wireframe-SCR-009-intake-review.html
│   │   │         │         └── → SCR-006 Confirm wireframe-SCR-006-booking-confirmation.html
│   │   │         └── → SCR-008 Manual Intake wireframe-SCR-008-manual-intake.html
│   │   │              └── → SCR-009 (same path)
│   │   └── → SCR-010 Document Upload ────── wireframe-SCR-010-document-upload.html
│   │         └── → SCR-011 Upload Status ── wireframe-SCR-011-upload-status.html
│   └── SCR-020 Session Timeout (overlay) ── wireframe-SCR-020-session-timeout.html
│
├── [Staff Operations] Role-scoped sidebar nav
│   ├── SCR-012 Staff Dashboard ────────── wireframe-SCR-012-staff-dashboard.html
│   │   ├── → SCR-013 Queue & Walk-In ──── wireframe-SCR-013-same-day-queue.html
│   │   │    └── → SCR-014 Profile 360 ─── wireframe-SCR-014-patient-profile-360.html
│   │   │         ├── → SCR-015 Conflicts ─ wireframe-SCR-015-conflict-review.html
│   │   │         │    └── → SCR-017 Detail wireframe-SCR-017-conflict-detail.html
│   │   │         └── → SCR-016 Coding ──── wireframe-SCR-016-coding-workspace.html
│   │   └── → SCR-016 Coding (direct link)
│   └── SCR-020 Session Timeout (overlay)
│
├── [Admin Panel] Role-scoped sidebar nav
│   ├── SCR-018 User Management ────────── wireframe-SCR-018-user-management.html
│   └── SCR-019 Audit Log Viewer ────────── wireframe-SCR-019-audit-log.html
│
└── [System] SCR-021 404 Not Found ──────── wireframe-SCR-021-not-found.html
```

### Navigation Patterns

| Pattern | Type | Description | Wireframe Reference |
|---|---|---|---|
| Primary Nav | Role-scoped sidebar | Desktop: 240px sidebar (icon + label); expands on hover | All authenticated screens |
| Mobile Nav | Bottom navigation | Patient: Home/Search/Docs/Profile; Staff: Dashboard/Queue/Profile | Mobile breakpoint variant |
| Utility Nav | Top bar | Avatar dropdown → Profile, Sign Out; session countdown badge | All authenticated screens |
| Breadcrumb | Path indicator | Shown on deep-linked staff screens (e.g., Dashboard → Patient Profile → Conflicts) | SCR-014, SCR-015, SCR-016, SCR-017 |
| Tab Nav | Page-level tabs | Patient Profile 360 (Overview, Documents, Conflicts, Coding) | SCR-014 |
| Mode Switch | Toggle | AI intake ↔ Manual intake toggle — preserves entered data | SCR-007, SCR-008 |

---

## 7. Interaction Patterns

### Pattern 1: AI Intake Mode Switch (UXR-004)

- **Trigger**: Patient clicks "Switch to manual form" on SCR-007, or "Switch to AI" on SCR-008
- **Flow**: Current state captured → field data serialised → target screen hydrated with existing data
- **Screens Involved**: [SCR-007](Hi-Fi/wireframe-SCR-007-ai-intake.html) ↔ [SCR-008](Hi-Fi/wireframe-SCR-008-manual-intake.html)
- **Feedback**: Mode toggle badge updates; "Switching…" skeleton shown ≤200ms
- **Components Used**: Toggle, AiBadge, Skeleton

### Pattern 2: OCC Slot Conflict (HTTP 409)

- **Trigger**: Two patients book same slot simultaneously; backend returns HTTP 409
- **Flow**: Slot Conflict toast appears at top of SCR-005 → patient re-selects from refreshed slot grid
- **Screens Involved**: [SCR-005](Hi-Fi/wireframe-SCR-005-slot-selection.html)
- **Feedback**: Toast: "This slot was just taken — choose another below." Slot grid reloads
- **Components Used**: Toast, SlotCard (updated states)

### Pattern 3: Async AI Extraction Status Polling (UXR-003)

- **Trigger**: Patient submits document on SCR-010
- **Flow**: Redirect to SCR-011 → polling every 5s → status badges update per document → success/error states
- **Screens Involved**: [SCR-010](Hi-Fi/wireframe-SCR-010-document-upload.html) → [SCR-011](Hi-Fi/wireframe-SCR-011-upload-status.html)
- **Feedback**: Animated progress bar per document; status badge transitions Processing → Complete / Failed
- **Components Used**: ProgressCard, StatusBadge, Spinner

### Pattern 4: AI Code Approval Gate

- **Trigger**: Staff clicks "Approve" on SCR-016 after reviewing AI code suggestions
- **Flow**: Confirm dialog → staff confirms → codes locked with Approved status → model feedback event emitted
- **Screens Involved**: [SCR-016](Hi-Fi/wireframe-SCR-016-coding-workspace.html)
- **Feedback**: Code Approval Confirm Dialog → loading → success toast "Codes approved and recorded"
- **Components Used**: Button-Primary, Modal (dialog), Toast, StatusBadge-approved

### Pattern 5: Session Timeout Warning (UXR-204)

- **Trigger**: 13 minutes of inactivity (2-minute warning before 15-minute limit)
- **Flow**: Modal overlays current screen → MM:SS countdown → "Extend session" calls keep-alive → "Sign out" redirects to SCR-001
- **Screens Involved**: [SCR-020](Hi-Fi/wireframe-SCR-020-session-timeout.html) overlays all authenticated screens
- **Feedback**: Modal with red countdown timer; pulse animation at ≤30s; ESC key = extend session
- **Components Used**: Modal, CountdownTimer, Button (×2)

---

## 8. Error Handling

### Error Scenario 1: Authentication Failure

- **Trigger**: Invalid email/password combination submitted on SCR-001
- **Error Screen/State**: [SCR-001](Hi-Fi/wireframe-SCR-001-login.html) / Error state — Alert-error banner
- **User Action**: Retry with corrected credentials; use "Forgot password" link
- **Recovery Flow**: SCR-001 → (forgot password) → SCR-002 → (email sent) → SCR-001

### Error Scenario 2: Concurrent Slot Conflict (HTTP 409)

- **Trigger**: OCC version mismatch — slot booked while patient was selecting
- **Error Screen/State**: [SCR-005](Hi-Fi/wireframe-SCR-005-slot-selection.html) / Error state — Toast + refreshed slot grid
- **User Action**: Choose alternative available slot; or join waitlist
- **Recovery Flow**: Dismiss toast → slot grid refreshes → re-select → proceed

### Error Scenario 3: Document Extraction Failure

- **Trigger**: Hangfire extraction worker encounters parse error or timeout on SCR-011
- **Error Screen/State**: [SCR-011](Hi-Fi/wireframe-SCR-011-upload-status.html) / Error state — ProgressCard shows failed + retry button
- **User Action**: Click "Retry" to re-queue extraction; or "Enter manually" fallback
- **Recovery Flow**: Click Retry → document re-queued → Processing → Complete/Failed

### Error Scenario 4: AI Circuit Breaker Open (SCR-016)

- **Trigger**: Polly circuit breaker opens after repeated OpenAI API failures
- **Error Screen/State**: [SCR-016](Hi-Fi/wireframe-SCR-016-coding-workspace.html) / Degraded — AI Unavailable Banner
- **User Action**: Enter ICD-10/CPT codes manually; system accepts manual entry in degraded mode
- **Recovery Flow**: Manual code form shown inline; banner persists until circuit closes

### Error Scenario 5: Network / Server Error

- **Trigger**: Unhandled 5xx or network timeout
- **Error Screen/State**: All screens — Alert-error or full-page error state
- **User Action**: "Retry" button visible on all error states (UXR-602)
- **Recovery Flow**: Retry → if persistent → contact support link shown

---

## 9. Responsive Strategy

| Breakpoint | Width | Layout Changes | Navigation Changes | Key Adaptations |
|---|---|---|---|---|
| Mobile | 320–767px | Single column, stacked sections | Bottom nav bar (Patient) / Hamburger (Staff/Admin) | Full-width cards, touch targets ≥44px, stacked form fields |
| Tablet | 768–1023px | 2-column grid (SCR-004, SCR-013) | Collapsed sidebar → icon-only | SCR-013/SCR-015 single-column per UXR-302; modal → bottom sheet |
| Desktop | 1024–1279px | Multi-column, expanded sidebar 240px | Sidebar with labels visible | Standard layout |
| Wide | 1280–1440px+ | Content max-width 1280px centred | Same as desktop | Max-width container centred |

### Responsive Wireframe Variants

- Desktop (1440px): All 21 wireframes generated at this viewport
- Tablet/Mobile: Responsive CSS applied; key screens to verify manually: SCR-013 (queue), SCR-015 (conflicts) per UXR-302

---

## 10. Accessibility

### WCAG Compliance

- **Target Level**: WCAG 2.2 Level AA (UXR-201)
- **Colour Contrast**: All text tokens ≥4.5:1; UI components ≥3:1 (documented in design-tokens-applied.md)
- **Keyboard Navigation**: All interactive elements reachable via Tab/Enter; modals trap focus; roving tabindex for DataTable rows
- **Screen Reader Support**: ARIA labels on all interactive elements; `aria-live="polite"` on async status updates; `role="dialog"` on modals; `aria-label` on icon-only buttons

### Accessibility Considerations by Screen

| Screen | Key Accessibility Features | Wireframe Notes |
|---|---|---|
| SCR-001 | `autocomplete="email"` + `autocomplete="current-password"`; error announcements via `aria-live` | [Login](Hi-Fi/wireframe-SCR-001-login.html) |
| SCR-007 | `aria-live="polite"` on chat thread; AI messages have `role="status"` | [AI Intake](Hi-Fi/wireframe-SCR-007-ai-intake.html) |
| SCR-011 | `role="progressbar"` per document; `aria-valuenow` updated on poll | [Upload Status](Hi-Fi/wireframe-SCR-011-upload-status.html) |
| SCR-015 | `role="alert"` on Critical conflict modal; `aria-describedby` on conflict cards | [Conflicts](Hi-Fi/wireframe-SCR-015-conflict-review.html) |
| SCR-020 | `aria-live="assertive"` on countdown; modal focus trap; ESC = extend | [Session Timeout](Hi-Fi/wireframe-SCR-020-session-timeout.html) |

### Focus Order

- Left-to-right, top-to-bottom within page sections
- Sidebar navigation first → top bar → page content
- Modal: first focusable element on open; returns to trigger element on close
- DataTable: row navigation via arrow keys; Enter to expand/select

---

## 11. Content Strategy

### Content Hierarchy

- **H1**: Page title — one per page (e.g., "Book an appointment", "Same-day queue")
- **H2**: Section headings within page (e.g., "Available slots", "Active conflicts")
- **H3**: Sub-sections / card titles
- **Body Text**: 0.875rem / line-height 1.5 — secondary information
- **Placeholder Content**: Realistic medical-context data (e.g., "Dr. Sarah Chen — Cardiology", not "Lorem ipsum")

### Content Types by Screen

| Screen | Primary Content Types | Wireframe Reference |
|---|---|---|
| SCR-004 | Slot cards (time, provider, location), filters | [Slot Search](Hi-Fi/wireframe-SCR-004-slot-search.html) |
| SCR-007 | Conversational AI messages, text input | [AI Intake](Hi-Fi/wireframe-SCR-007-ai-intake.html) |
| SCR-014 | Patient demographics, document list, conflict list, code list | [Profile 360](Hi-Fi/wireframe-SCR-014-patient-profile-360.html) |
| SCR-016 | ICD-10/CPT code tables, evidence excerpts, AI badges | [Coding](Hi-Fi/wireframe-SCR-016-coding-workspace.html) |
| SCR-019 | Audit log table (actor, action, resource, timestamp) | [Audit Log](Hi-Fi/wireframe-SCR-019-audit-log.html) |
