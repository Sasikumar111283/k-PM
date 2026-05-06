---
title: "Figma Design Specification – Unified Patient Access & Clinical Intelligence Platform"
version: "1.0"
date: "2026-05-06"
status: "Draft"
source: ".propel/context/docs/spec.md, .propel/context/docs/design.md"
---

# Figma Design Specification – Unified Patient Access & Clinical Intelligence Platform

## 1. Figma Specification

**Platform**: Web (Responsive SPA)
**Frontend Framework**: React 18.x
**Deployment**: Netlify / Vercel (free tier)
**Target Breakpoints**: Mobile 320px · Tablet 768px · Desktop 1024px+
**Design System**: See [designsystem.md](.propel/context/docs/designsystem.md)

---

## 2. Source References

### Primary Source

| Document | Path | Purpose |
|----------|------|---------|
| Requirements Spec | `.propel/context/docs/spec.md` | Personas, 12 use cases (UC-001–UC-012), FR-001–FR-045 |

### Optional Sources

| Document | Path | Purpose |
|----------|------|---------|
| Architecture Design | `.propel/context/docs/design.md` | NFR, TR, DR for technical constraints |
| UML Models | `.propel/context/docs/models.md` | Sequence diagrams for flow validation |
| Wireframes | `.propel/context/wireframes/` | Not yet generated — planned post-spec |

### Related Documents

| Document | Path | Purpose |
|----------|------|---------|
| Design System | `.propel/context/docs/designsystem.md` | Tokens, branding, component specifications |

---

## 3. UX Requirements

*Generated based on use cases with UI impact. All requirements are derived from UC-001–UC-012, FR-001–FR-045, and platform technical constraints.*

### UXR Requirements Table

| UXR-ID | Category | Requirement | Acceptance Criteria | Screens Affected |
|--------|----------|-------------|---------------------|------------------|
| UXR-001 | Usability | System MUST present a role-specific entry dashboard immediately after login; Patient, Staff, and Admin roles MUST NOT see each other's primary navigation items | Role dashboard renders within 1s of login; cross-role nav items are absent | SCR-003, SCR-004, SCR-013, SCR-019 |
| UXR-002 | Usability | System MUST warn authenticated users 2 minutes before session timeout with a dismissible modal offering session extension; in-progress form data MUST be preserved in-memory until re-authentication | Session warning modal appears at 13-min mark; form data survives re-auth | All authenticated screens |
| UXR-003 | Usability | System MUST allow any feature to be reached from the role dashboard in ≤3 clicks | Click-count audit: no feature path exceeds 3 clicks | All screens |
| UXR-101 | Usability | Patient appointment booking MUST be completable in ≤5 steps from dashboard | Booking flow audit: Registration → Search → Select → Insurance → Confirm = 5 steps | SCR-004, SCR-005, SCR-006 |
| UXR-102 | Usability | AI conversational intake interface MUST display a persistent "Switch to Manual Form" control at all steps; switching MUST preserve all data entered in AI mode | Toggle visible in every AI chat step; field data present in manual form after switch | SCR-008, SCR-009 |
| UXR-103 | Usability | Trust-First code verification UI MUST show the source document reference and extracted text snippet BEFORE the accept/reject action buttons are rendered | Source citation appears above action buttons; no accept button visible until citation loads | SCR-018 |
| UXR-104 | Usability | Walk-in queue management MUST support keyboard-driven reordering (arrow keys or drag handle) to prevent mouse-only dependency for Staff at front desk | Queue reordering via keyboard is functional; ARIA role="listbox" or equivalent | SCR-015 |
| UXR-201 | Accessibility | System MUST comply with WCAG 2.2 Level AA standards across all screens | WAVE / axe automated audit passes with zero critical errors per screen | All screens |
| UXR-202 | Accessibility | Every form field MUST have a visible, persistent label element (not placeholder-only); labels MUST remain visible when the field contains a value | All `<label>` elements rendered above or inline; placeholder cleared but label remains | SCR-001, SCR-003, SCR-005, SCR-007, SCR-008, SCR-009, SCR-014, SCR-020, SCR-021 |
| UXR-203 | Accessibility | Every interactive element (buttons, links, form controls, modals) MUST have a visible keyboard focus indicator with 3:1 contrast ratio against adjacent colors | Tab traversal test: focus ring visible on every focusable element | All screens |
| UXR-204 | Accessibility | AI conversational chat interface MUST use ARIA live regions (`aria-live="polite"`) to announce new chat messages to screen readers | Screen reader announces new AI response within 1s of message appearance | SCR-008 |
| UXR-205 | Accessibility | Appointment risk levels (Low / Medium / High) and AI confidence levels MUST be communicated using both color AND a text label or icon, not color alone | Risk badge contains colored chip + text label + icon; color-blind simulation passes | SCR-013, SCR-017, SCR-018 |
| UXR-301 | Responsiveness | System MUST adapt layout at three breakpoints: Mobile (320px+), Tablet (768px+), Desktop (1024px+) | Responsive audit passes; no horizontal scroll at any breakpoint; touch targets ≥44×44px mobile | All screens |
| UXR-302 | Responsiveness | Staff queue management and 360° patient view screens MUST be optimized for desktop-first (1024px+); tablet layout is supported; mobile layout displays read-only summary with "Open on desktop" guidance | Staff queue fully functional at 1024px; mobile renders read-only summary | SCR-013, SCR-015, SCR-017, SCR-018 |
| UXR-303 | Responsiveness | Patient booking, intake, and document upload flows MUST be fully functional on mobile (320px+) | Patient booking completes end-to-end on 320px viewport; no content clipped | SCR-004, SCR-005, SCR-006, SCR-008, SCR-009, SCR-010 |
| UXR-401 | Visual Design | All screens MUST use only design tokens defined in designsystem.md; no hard-coded color, spacing, or typography values are permitted | Design lint: zero hard-coded hex values or pixel overrides outside token system | All screens |
| UXR-402 | Visual Design | High-risk appointment badges MUST use the Critical color token (red) combined with a warning icon (⚠) and text label "High Risk" | Badge: red background + ⚠ icon + "High Risk" text; medium = amber + ● + "Medium Risk"; low = green + ✓ + "Low Risk" | SCR-013, SCR-016 |
| UXR-403 | Visual Design | AI-extracted data items in the 360° view and intake confirmation MUST be visually distinguished from human-confirmed data using a distinct badge or border style defined in designsystem.md | AI items display `AI` chip (blue); confirmed items display ✓ chip (green); unreviewed items display clock chip (grey) | SCR-017, SCR-018 |
| UXR-404 | Visual Design | Confidence score indicators for medical code suggestions MUST display both a color-coded bar and a numeric percentage | Confidence bar renders: ≥85% green, 70–84% amber, <70% red; numeric % shown beside bar | SCR-018 |
| UXR-501 | Interaction | All API-driven screen sections MUST display a loading skeleton or spinner within 200ms of request initiation | Lighthouse TTI ≤200ms for skeleton appearance; no blank content flash | All screens with data fetch |
| UXR-502 | Interaction | Appointment slot calendar MUST refresh within 30 seconds of any booking action; refreshed state MUST not require manual page reload | Slot availability updates automatically; countdown timer or "Refreshing…" indicator visible during update | SCR-005 |
| UXR-503 | Interaction | AI conversational intake MUST display a typing indicator within 1 second of patient message submission; full response MUST appear within 10 seconds or show a timeout fallback message | Typing indicator appears <1s; response <10s; timeout fallback CTA visible | SCR-008 |
| UXR-504 | Interaction | Success toast notifications MUST auto-dismiss after 4 seconds; error alert banners MUST persist until explicitly dismissed by the user; destructive action confirmations MUST require explicit modal confirmation | Toast disappears at 4s; error banner has × dismiss button; delete/remove actions show confirmation modal | All screens |
| UXR-505 | Interaction | Preferred slot swap notifications MUST be displayed to the patient without requiring a page refresh, using real-time polling or WebSocket-equivalent mechanism with ≤5-minute delivery delay | Notification appears in patient dashboard ≤5 minutes after swap; no manual refresh needed | SCR-004, SCR-007 |
| UXR-601 | Error Handling | All form field validation errors MUST display inline beneath the relevant field with a descriptive message; the form MUST NOT submit with invalid fields | Inline error rendered ≤1px below field; submit blocked; field border changes to error color | All form screens |
| UXR-602 | Error Handling | When a selected appointment slot is taken concurrently (booking conflict), the UI MUST immediately show a non-blocking error message and reload the slot calendar with updated availability, without losing other form data | Conflict message displayed; slot calendar reloads; patient name/insurance fields preserved | SCR-005 |
| UXR-603 | Error Handling | When the AI processing pipeline is unavailable (circuit breaker open), the intake and document processing screens MUST display a user-friendly message with a clear CTA to switch to manual mode; no raw error codes or stack traces MUST be shown to patients | Friendly message + "Use Manual Form" CTA; zero raw exceptions visible; circuit-breaker state logged in Serilog only | SCR-008, SCR-010 |
| UXR-604 | Error Handling | Session timeout warning modal MUST appear 2 minutes before expiry with a countdown timer and two CTAs: "Stay Signed In" (extends session) and "Save & Sign Out" (preserves in-progress form data) | Warning modal at 13-min; countdown displays; "Stay Signed In" resets timer; "Save & Sign Out" persists draft | All authenticated screens |

---

## 4. Personas Summary

| Persona | Role | Primary Goals | Key Screens |
|---------|------|---------------|-------------|
| Patient | Self-service healthcare consumer | Book appointments, complete intake, upload documents, view 360° profile | SCR-001–SCR-012 |
| Staff (Front Desk / Call Center) | Healthcare facility employee | Manage walk-ins, queue, arrivals; review AI data; verify clinical codes | SCR-003, SCR-013–SCR-018 |
| Admin | Platform administrator | Manage user accounts, configure reminders, view reports and audit logs | SCR-003, SCR-019–SCR-023 |

---

## 5. Information Architecture

### Site Map

```text
Unified Patient Access & Clinical Intelligence Platform
│
├── [Public]
│   ├── SCR-001: Registration
│   ├── SCR-002: Email Verification Pending
│   └── SCR-003: Login
│
├── [Patient Role]
│   ├── SCR-004: Patient Dashboard
│   ├── SCR-005: Appointment Slot Search & Selection
│   ├── SCR-006: Booking Confirmation
│   ├── SCR-007: My Appointments
│   ├── SCR-008: Intake – AI Conversational Chat
│   ├── SCR-009: Intake – Manual Form
│   ├── SCR-010: Clinical Document Upload
│   ├── SCR-011: My Profile
│   └── SCR-012: Waitlist Status
│
├── [Staff Role]
│   ├── SCR-013: Staff Dashboard / Appointment Management
│   ├── SCR-014: Walk-In Booking Form
│   ├── SCR-015: Same-Day Queue View
│   ├── SCR-016: Appointment Detail
│   ├── SCR-017: Patient 360° View
│   └── SCR-018: Medical Code Verification (Trust-First)
│
└── [Admin Role]
    ├── SCR-019: Admin Dashboard / User Management
    ├── SCR-020: User Account Create / Edit
    ├── SCR-021: Reminder Configuration
    ├── SCR-022: Audit Log Viewer
    └── SCR-023: AI Agreement Rate Report
```

### Navigation Patterns

| Pattern | Type | Behavior |
|---------|------|----------|
| Primary Nav (Patient) | Left sidebar (desktop) / Bottom nav (mobile) | Dashboard, My Appointments, Intake, Documents, Profile |
| Primary Nav (Staff) | Left sidebar (desktop only) | Dashboard, Queue, Walk-In, Patient Lookup |
| Primary Nav (Admin) | Left sidebar (desktop only) | Users, Reminders, Audit Log, Reports |
| Secondary Nav | Breadcrumb | Within multi-step flows (booking, intake) |
| Utility Nav | Top-right header | User avatar, role badge, logout |
| Step Indicator | Progress stepper | Booking flow (SCR-005), Intake flow (SCR-008/009) |

---

## 6. Screen Inventory

### Screen List

| Screen ID | Screen Name | Derived From UC | UXR Mapped | Personas Covered | Priority | States Required |
|-----------|-------------|-----------------|------------|------------------|----------|-----------------|
| SCR-001 | Registration | UC-001 | UXR-201, UXR-202, UXR-601 | Patient | P0 | Default, Loading, Error, Validation, Success |
| SCR-002 | Email Verification Pending | UC-001 | UXR-501, UXR-504 | Patient | P0 | Default, Loading, Resend Sent |
| SCR-003 | Login | UC-001 | UXR-001, UXR-202, UXR-601, UXR-604 | All | P0 | Default, Loading, Error, Locked |
| SCR-004 | Patient Dashboard | UC-002, UC-003, UC-006 | UXR-001, UXR-003, UXR-505 | Patient | P0 | Default, Loading, Empty, Swap Alert |
| SCR-005 | Appointment Slot Search & Selection | UC-002, UC-007 | UXR-101, UXR-501, UXR-502, UXR-601, UXR-602 | Patient | P0 | Default, Loading, Empty (no slots), Error, Conflict |
| SCR-006 | Booking Confirmation | UC-002 | UXR-504, UXR-501 | Patient | P0 | Default, Loading, Error |
| SCR-007 | My Appointments | UC-002, UC-006, FR-016 | UXR-003, UXR-505, UXR-504 | Patient | P0 | Default, Loading, Empty, Cancellation Confirm |
| SCR-008 | Intake – AI Conversational Chat | UC-004 | UXR-102, UXR-204, UXR-501, UXR-503, UXR-603 | Patient | P0 | Default, Typing, Confirmation, Fallback, Error |
| SCR-009 | Intake – Manual Form | UC-004 | UXR-102, UXR-202, UXR-601, UXR-503 | Patient | P0 | Default, Loading, Validation, Success |
| SCR-010 | Clinical Document Upload | UC-010 | UXR-501, UXR-601, UXR-603, UXR-303 | Patient, Staff | P1 | Default, Uploading, Processing, Success, Error |
| SCR-011 | My Profile | FR-007 | UXR-202, UXR-601, UXR-003 | Patient | P1 | Default, Edit, Saving, Success, Error |
| SCR-012 | Waitlist Status | UC-002, FR-015 | UXR-504, UXR-505 | Patient | P1 | Default, Loading, Empty, Fulfilled |
| SCR-013 | Staff Dashboard / Appointment Management | UC-005, UC-008, UC-009 | UXR-001, UXR-402, UXR-302, UXR-205 | Staff | P0 | Default, Loading, Empty (no appts), High-Risk Filtered |
| SCR-014 | Walk-In Booking Form | UC-008 | UXR-202, UXR-601, UXR-501 | Staff | P0 | Default, Loading, Validation, Success, No-Slots |
| SCR-015 | Same-Day Queue View | UC-008, UC-009 | UXR-104, UXR-302, UXR-504 | Staff | P0 | Default, Loading, Empty, Reorder, Remove Confirm |
| SCR-016 | Appointment Detail | UC-009, UC-007 | UXR-402, UXR-504, UXR-205 | Staff | P0 | Default, Loading, Arrived, Check-In Confirm |
| SCR-017 | Patient 360° View | UC-011 | UXR-302, UXR-403, UXR-205, UXR-501 | Staff | P1 | Default, Loading, Empty (no docs), Conflict Alert |
| SCR-018 | Medical Code Verification (Trust-First) | UC-012 | UXR-103, UXR-403, UXR-404, UXR-205 | Staff | P1 | Default, Loading, All Reviewed, Low-Confidence Warning |
| SCR-019 | Admin Dashboard / User Management | FR-002 | UXR-001, UXR-003, UXR-501 | Admin | P0 | Default, Loading, Empty |
| SCR-020 | User Account Create / Edit | FR-002 | UXR-202, UXR-601, UXR-504 | Admin | P0 | Create, Edit, Saving, Deactivate Confirm |
| SCR-021 | Reminder Configuration | FR-025 | UXR-202, UXR-601, UXR-504 | Admin | P1 | Default, Edit, Saving, Success |
| SCR-022 | Audit Log Viewer | FR-043, FR-044 | UXR-302, UXR-501, UXR-003 | Admin | P1 | Default, Loading, Filtered, Empty |
| SCR-023 | AI Agreement Rate Report | FR-042 | UXR-501, UXR-302 | Admin | P2 | Default, Loading, No-Data |

### Priority Legend

- **P0**: Critical path — must-have for MVP launch
- **P1**: Core functionality — high priority, Phase 1
- **P2**: Important features — medium priority, Phase 1

### Screen-to-Persona Coverage Matrix

| Screen | Patient | Staff | Admin | Notes |
|--------|---------|-------|-------|-------|
| SCR-001 Registration | Primary | — | — | Patient self-service only |
| SCR-002 Email Verification | Primary | — | — | |
| SCR-003 Login | Primary | Primary | Primary | Shared entry point, role-gated post-login |
| SCR-004 Patient Dashboard | Primary | — | — | |
| SCR-005 Slot Search & Selection | Primary | — | — | |
| SCR-006 Booking Confirmation | Primary | — | — | |
| SCR-007 My Appointments | Primary | — | — | |
| SCR-008 AI Intake Chat | Primary | — | — | |
| SCR-009 Manual Intake Form | Primary | — | — | |
| SCR-010 Document Upload | Primary | Secondary | — | Staff can upload on behalf of patient |
| SCR-011 My Profile | Primary | — | — | |
| SCR-012 Waitlist Status | Primary | — | — | |
| SCR-013 Staff Dashboard | — | Primary | — | |
| SCR-014 Walk-In Booking Form | — | Primary | — | Staff-only endpoint enforced at API |
| SCR-015 Same-Day Queue | — | Primary | — | |
| SCR-016 Appointment Detail | — | Primary | — | |
| SCR-017 Patient 360° View | — | Primary | — | |
| SCR-018 Code Verification | — | Primary | — | |
| SCR-019 Admin Dashboard | — | — | Primary | |
| SCR-020 User Account Create/Edit | — | — | Primary | |
| SCR-021 Reminder Configuration | — | — | Primary | |
| SCR-022 Audit Log Viewer | — | — | Primary | |
| SCR-023 AI Agreement Report | — | — | Primary | |

### Modal / Overlay Inventory

| Name | Type | Trigger | Parent Screen(s) | Priority |
|------|------|---------|-----------------|----------|
| Session Timeout Warning | Modal | 13-min inactivity | All authenticated | P0 |
| Booking Conflict Notice | Non-blocking alert | Slot taken concurrently | SCR-005 | P0 |
| Slot Swap Notification | Toast / Banner | Hangfire job completes | SCR-004, SCR-007 | P0 |
| Cancel Appointment Confirm | Modal | "Cancel" action | SCR-007 | P0 |
| Check-In Confirm | Modal | "Mark Arrived" action | SCR-016 | P0 |
| Queue Remove Confirm | Modal | "Remove from Queue" action | SCR-015 | P0 |
| User Deactivate Confirm | Modal | "Deactivate" action | SCR-020 | P0 |
| AI Fallback Notice | Inline banner | AI circuit breaker open | SCR-008, SCR-010 | P0 |
| Low Confidence Code Warning | Tooltip/Callout | Confidence < 70% | SCR-018 | P1 |
| Intake Submitted Success | Toast | Intake submit | SCR-008, SCR-009 | P1 |

---

## 7. Content & Tone

### Voice & Tone

- **Overall Tone**: Professional yet approachable — trusted healthcare partner
- **Error Messages**: Helpful, non-blaming, actionable ("That slot was just booked. Here are the next available times.")
- **Empty States**: Encouraging with clear next-action CTA ("No appointments yet. Book your first visit in 2 minutes.")
- **Success Messages**: Brief and affirming ("Appointment confirmed — check your email for details.")
- **AI Suggestions**: Transparent and trustworthy ("Based on your uploaded documents, we found…")
- **Risk Labels**: Factual, not alarmist ("High Risk – additional reminders scheduled")

### Content Guidelines

- **Headings**: Sentence case (e.g., "Your upcoming appointments")
- **CTAs**: Action-oriented, specific verbs ("Book appointment", "Upload document", "Verify code", "Mark arrived")
- **Labels**: Concise, clinical-grade ("Date of birth", "Insurance member ID", "ICD-10 code")
- **Placeholder Text**: Helpful examples ("e.g. BC5432891", "e.g. John Smith")
- **AI attribution**: Always visible ("Source: Clinical Report – Jan 2026.pdf, page 3")

---

## 8. Data & Edge Cases

### Data Scenarios

| Scenario | Description | Handling |
|----------|-------------|----------|
| No appointments | New patient with no bookings | Empty state: illustration + "Book your first appointment" CTA |
| No documents | Patient has no uploaded documents | Empty state on 360° view: "Upload documents to generate patient view" |
| First-time intake | Patient has no prior intake | Onboarding hint on intake screen explaining AI mode |
| Large document queue | Multiple PDFs queued | Progress list with individual document status bars |
| Slot fully booked day | No available slots on chosen date | Empty calendar day with "Join Waitlist" CTA |
| High-risk patient all slots | All today's appointments high-risk | Dashboard filter; no UI limit on count |
| New patient walk-in | No account exists | Staff sees "Create Account (Optional)" toggle with demographic-only path |
| All codes pending review | Large code list (>20 suggestions) | Paginated code list with "Review All" bulk action (accept) |

### Edge Cases

| Case | Screen(s) Affected | Solution |
|------|-------------------|----------|
| Long patient name | SCR-013, SCR-015, SCR-017 | Truncate at 32 chars with tooltip showing full name |
| Missing document preview | SCR-010, SCR-017 | "Preview unavailable" placeholder with download link |
| Session during booking form | SCR-005 | Timeout modal at step 4–5; booking data preserved in session store until re-auth |
| Concurrent slot conflict | SCR-005 | Non-blocking banner + calendar refresh + preserve other fields |
| AI chat very long response | SCR-008 | Scrollable chat bubble; "Read more" expander if >300 chars |
| Zero accepted codes | SCR-018, SCR-023 | 0% agreement rate displayed with context: "No codes reviewed yet" |
| Duplicate document upload | SCR-010 | Warn "A document with this name exists — replace or keep both?" |
| Admin deactivates self | SCR-020 | Block action: "You cannot deactivate your own account" |

---

## 9. Branding & Visual Direction

*See [designsystem.md](.propel/context/docs/designsystem.md) for all design tokens.*

### Branding Assets

- **Logo**: Platform wordmark — "Patient Access" (placeholder; to be replaced with client brand)
- **Icon Style**: Outlined icons (Material Symbols Outlined / Heroicons Outline) — consistent with clinical clarity
- **Illustration Style**: Flat illustration with healthcare theme (Humaaans or custom); used only in empty states and onboarding
- **Photography Style**: N/A — no photography in Phase 1 UI

### Visual Direction

- **Color Family**: Clinical blue-grey palette with trustworthy deep blue primary, calm green accent for success, amber for warnings, red for critical alerts
- **Density**: Medium-density layout — enough breathing room for clinical data scanning without excessive whitespace
- **Typography**: System-safe stack with Inter (primary) for readability in clinical data; monospaced for medical codes (ICD-10, CPT)
- **Data Visualization**: Simple bar charts for confidence scores; colored badges for risk levels

---

## 10. Component Specifications

*Full component specifications including tokens are defined in [designsystem.md](.propel/context/docs/designsystem.md).*

### Required Components per Screen

| Screen ID | Components Required | Notes |
|-----------|---------------------|-------|
| SCR-001 | TextField (3), Button (1), Link (1), PasswordField (1) | Email, Full Name, DOB, Password |
| SCR-002 | Button (1), Link (1), AlertBanner (1) | Resend verification |
| SCR-003 | TextField (1), PasswordField (1), Button (1), Link (1) | Email + Password |
| SCR-004 | Card (N), Badge (N), AlertBanner (0-1), EmptyState (conditional) | Appointment cards + risk badges |
| SCR-005 | DatePicker (1), CalendarGrid (1), SlotCard (N), Select (1), InsuranceField (2), Button (2), StepIndicator (1) | Multi-step booking |
| SCR-006 | ConfirmationCard (1), Button (2) | Download PDF + Back to Dashboard |
| SCR-007 | AppointmentListItem (N), Badge (N), Button (N), EmptyState (conditional), Modal (1) | Cancel/reschedule modal |
| SCR-008 | ChatBubble (N), TextField (1), Button (1), TypingIndicator (1), ToggleLink (1), AiBadge (N), AlertBanner (0-1) | AI chat + switch toggle |
| SCR-009 | TextField (N), Select (N), Textarea (N), CheckboxGroup (N), Button (2), ToggleLink (1), StepIndicator (1) | Manual form |
| SCR-010 | FileUpload (1), DocumentList (N), ProgressBar (N), StatusBadge (N), AlertBanner (0-1) | Upload + processing queue |
| SCR-011 | TextField (5), Select (2), Button (2) | Profile edit form |
| SCR-012 | WaitlistCard (N), Badge (1), EmptyState (conditional) | Waitlist position + status |
| SCR-013 | DataTable (1), RiskBadge (N), FilterChip (N), Button (N), SearchField (1), EmptyState (conditional) | Appointment management table |
| SCR-014 | TextField (3), Select (2), DatePicker (1), Toggle (1), Button (2) | Walk-in booking |
| SCR-015 | QueueListItem (N), DragHandle (N), Badge (N), Button (N), Modal (1), EmptyState (conditional) | Draggable queue |
| SCR-016 | DefinitionList (1), RiskBadge (1), InsuranceStatusChip (1), Button (2), Modal (1) | Appointment detail + check-in |
| SCR-017 | Tabs (4), DataPointCard (N), ConflictAlertBanner (0-N), AiBadge (N), ConfirmedBadge (N), EmptyState (conditional) | Vitals / Meds / Diagnoses / Allergies tabs |
| SCR-018 | CodeSuggestionCard (N), ConfidenceBar (N), SourceCitation (N), ActionButtonGroup (N), AgreementRateMeter (1), Pagination (1) | Trust-First verification |
| SCR-019 | DataTable (1), SearchField (1), Button (1), FilterChip (N) | User list |
| SCR-020 | TextField (N), Select (2), Toggle (1), Button (3), Modal (1) | Create/Edit/Deactivate |
| SCR-021 | TextField (N), Select (N), Textarea (N), Toggle (N), Button (2) | Reminder config |
| SCR-022 | DataTable (1), DateRangePicker (1), FilterChip (N), SearchField (1) | Audit log with filters |
| SCR-023 | MetricCard (3), LineChart (1), DataTable (1) | Agreement rate trend |

### Component Summary

| Category | Components | Variants |
|----------|------------|----------|
| Actions | Button, IconButton, Link, ToggleLink | Primary / Secondary / Ghost / Danger × S/M/L × Default / Hover / Focus / Disabled / Loading |
| Inputs | TextField, PasswordField, Select, DatePicker, Textarea, Checkbox, CheckboxGroup, Toggle, FileUpload | States: Default / Focus / Error / Disabled; Sizes: S/M/L |
| Navigation | AppShell, Sidebar, Header, Breadcrumb, Tabs, StepIndicator, Pagination | Desktop / Mobile variants; Active/Inactive states |
| Content | Card, AppointmentCard, CodeSuggestionCard, DataPointCard, WaitlistCard, QueueListItem, DataTable, DefinitionList, MetricCard | Content variants per domain entity |
| Badges & Chips | RiskBadge, StatusBadge, AiBadge, ConfirmedBadge, InsuranceStatusChip, FilterChip | Per status/severity variant |
| Feedback | Modal, AlertBanner, Toast, ProgressBar, Skeleton, TypingIndicator, EmptyState, ConfidenceBar, AgreementRateMeter | Type (info/success/warning/error) × Dismissible/Persistent |
| Data Visualization | LineChart, SourceCitation, CalendarGrid | Minimal charting; semantic HTML-first |

### Component Constraints

- Use only components from [designsystem.md](.propel/context/docs/designsystem.md)
- All interactive components must support keyboard navigation and ARIA roles
- Touch targets ≥44×44px on mobile
- Naming convention: `C/<Category>/<Name>` (e.g., `C/Feedback/RiskBadge`)

---

## 11. Prototype Flows

### Flow: FL-001 – Patient Registration & Login

**Flow ID**: FL-001
**Derived From**: UC-001
**Personas Covered**: Patient
**Description**: New patient creates a verified account and logs in for the first time.

#### Flow Sequence

```text
1. Entry: SCR-001 Registration / Default
   - Trigger: User clicks "Create account" on landing or login page
   |
   v
2. Step: SCR-001 / Validation
   - Action: Client-side validation on blur; submit triggers server check
   |
   v
3. Decision Point – Email uniqueness:
   +-- Email taken → SCR-001 / Error (inline: "Email already registered")
   +-- Email available → SCR-002 / Default ("Check your inbox")
   |
   v
4. Step: SCR-002 / Loading (user clicks email link)
   |
   v
5. Decision Point – Token validity:
   +-- Expired → SCR-002 / Error + "Resend email" CTA
   +-- Valid → SCR-003 / Default ("Account activated – Sign in")
   |
   v
6. Step: SCR-003 / Default → SCR-004 Patient Dashboard / Loading
   |
   v
7. Exit: SCR-004 / Default
   - Trigger: Role dashboard renders for Patient
```

#### Required Interactions

- Email verification link click triggers account activation (external browser action)
- Failed login increments lockout counter (visible on 4th attempt: "1 attempt remaining")
- Account locked state on SCR-003 shows "Account locked. Contact support."

---

### Flow: FL-002 – Patient Appointment Booking

**Flow ID**: FL-002
**Derived From**: UC-002, UC-007
**Personas Covered**: Patient
**Description**: Authenticated patient searches for slots, selects a slot and preferred slot, performs insurance pre-check, and confirms booking.

#### Flow Sequence

```text
1. Entry: SCR-004 Patient Dashboard / Default
   - Trigger: Patient clicks "Book Appointment"
   |
   v
2. Step: SCR-005 / Default (Step 1 – Date & Type Selection)
   - Action: Patient selects appointment type + date range
   |
   v
3. Step: SCR-005 / Loading → Available Slots (Step 2)
   - Action: Slot calendar loads from Redis cache / DB
   |
   v
4. Decision Point – Slots available:
   +-- No slots → SCR-005 / Empty ("Join Waitlist" CTA → SCR-012)
   +-- Slots exist → SCR-005 / Default (Step 2 – Slot Selection)
   |
   v
5. Step: SCR-005 / Default (Step 3 – Insurance Pre-Check)
   - Action: Patient enters insurance details; soft check runs inline
   |
   v
6. Step: SCR-005 / Default (Step 4 – Preferred Slot + Review)
   - Action: Optional preferred slot designation; review summary
   |
   v
7. Step: SCR-005 / Loading (Booking submission)
   |
   v
8. Decision Point – Slot availability at submit:
   +-- Conflict (slot taken) → SCR-005 / Conflict banner + refreshed calendar
   +-- Success → SCR-006 / Default (Booking Confirmation)
   |
   v
9. Exit: SCR-006 / Default → SCR-004 Dashboard
   - Trigger: "Back to Dashboard" CTA; toast: "Appointment confirmed!"
```

#### Required Interactions

- Step indicator (1 of 5) always visible during booking flow
- "Back" navigation within flow preserves all entered data
- Preferred slot selection is optional — clearly marked "(Optional)"
- Slot conflict banner is non-blocking — patient can select a different slot without starting over

---

### Flow: FL-003 – Patient Intake (AI Chat + Manual Fallback)

**Flow ID**: FL-003
**Derived From**: UC-004
**Personas Covered**: Patient
**Description**: Patient completes pre-appointment intake via AI conversational chat with option to switch to manual form at any point.

#### Flow Sequence

```text
1. Entry: SCR-004 Patient Dashboard / Default
   - Trigger: Patient clicks "Complete Intake" on upcoming appointment card
   |
   v
2. Step: SCR-008 / Default (AI Chat – Welcome message)
   - Action: AI sends opening prompt; patient types first response
   |
   v
3. Step: SCR-008 / Typing (AI processes response)
   |
   v
4. Decision Point – AI confidence:
   +-- AI pipeline unavailable → SCR-008 / Fallback ("Use Manual Form" CTA)
   +-- Response received → SCR-008 / Confirmation (AI items shown for patient review)
   |
   v
5. Step: Patient reviews and confirms / rejects each AI-extracted item
   |
   v
6. Decision Point – Patient switches mode:
   +-- Stays in AI mode → Repeat steps 3–5 for remaining questions
   +-- Switches to Manual → SCR-009 / Default (pre-populated with AI data)
   |
   v
7. Step: SCR-009 / Validation (patient reviews and submits manual form)
   |
   v
8. Exit: SCR-009 or SCR-008 / Success
   - Trigger: Toast "Intake submitted. See you at your appointment!"
```

#### Required Interactions

- "Switch to Manual Form" toggle always visible in SCR-008 header
- Pre-population of manual form from AI extractions with editable fields
- All AI-extracted items display `AI` badge until patient confirms (then shows ✓ badge)

---

### Flow: FL-004 – Clinical Document Upload & Processing

**Flow ID**: FL-004
**Derived From**: UC-010, UC-011
**Personas Covered**: Patient, Staff
**Description**: Patient or Staff uploads one or more PDF clinical documents; system queues processing and updates the 360° view.

#### Flow Sequence

```text
1. Entry: SCR-010 / Default
   - Trigger: Patient clicks "Upload Documents" from dashboard; Staff navigates from patient detail
   |
   v
2. Step: SCR-010 / Uploading (file selected)
   - Action: Client validates file type (PDF) + size (≤20MB); upload to encrypted storage
   |
   v
3. Decision Point – Client validation:
   +-- Invalid type/size → SCR-010 / Error (inline: "Only PDF files ≤20MB accepted")
   +-- Valid → SCR-010 / Processing (ProgressBar: "Queued for processing")
   |
   v
4. Step: SCR-010 / Processing (Hangfire job running)
   - Action: Background polling updates status per document
   |
   v
5. Decision Point – Pipeline result:
   +-- Pipeline failed → SCR-010 / Error ("Processing failed – retry or upload different file")
   +-- AI pipeline unavailable → SCR-010 / Fallback banner ("Manual review required")
   +-- Success → SCR-010 / Success ("360° view updated")
   |
   v
6. Exit: SCR-017 Patient 360° View
   - Trigger: "View 360° Profile" CTA on success state
```

---

### Flow: FL-005 – Staff Walk-In & Queue Management

**Flow ID**: FL-005
**Derived From**: UC-008, UC-009
**Personas Covered**: Staff
**Description**: Staff books a walk-in patient, manages the same-day queue, and marks patients as arrived.

#### Flow Sequence

```text
1. Entry: SCR-013 Staff Dashboard / Default
   - Trigger: Staff clicks "Walk-In Booking"
   |
   v
2. Step: SCR-014 / Default (Walk-In Booking Form)
   - Action: Staff enters patient name, phone, appointment type; optional slot selection
   |
   v
3. Decision Point – Slot availability:
   +-- No same-day slots → SCR-014 / No-Slots ("Queue-only" mode; patient added to end of queue)
   +-- Slot available → SCR-014 / Default (slot selected)
   |
   v
4. Step: SCR-014 / Loading → SCR-015 Queue View / Default
   - Action: Patient added to queue; confirmation toast shown
   |
   v
5. Step: SCR-015 / Default (Queue management)
   |
   v
6. Decision Point – Staff action:
   +-- Reorder → SCR-015 / Reorder mode (drag or keyboard arrows)
   +-- Remove → SCR-015 / Remove Confirm modal
   +-- Mark Arrived → SCR-016 / Check-In Confirm modal
   |
   v
7. Exit: SCR-016 / Arrived
   - Trigger: Appointment status updated to "Arrived"; check-in timestamp shown
```

---

### Flow: FL-006 – Staff 360° View & Medical Code Verification

**Flow ID**: FL-006
**Derived From**: UC-011, UC-012
**Personas Covered**: Staff
**Description**: Staff reviews the patient 360° view with aggregated clinical data and verifies AI-suggested ICD-10/CPT codes.

#### Flow Sequence

```text
1. Entry: SCR-013 Staff Dashboard / Default
   - Trigger: Staff clicks on patient name in appointment list
   |
   v
2. Step: SCR-017 Patient 360° View / Loading → Default
   - Action: Aggregated data points load by category (Vitals / Meds / Diagnoses / Allergies)
   |
   v
3. Decision Point – Conflicts detected:
   +-- Conflicts exist → SCR-017 / Conflict Alert (banner + highlighted data points)
   +-- No conflicts → SCR-017 / Default (clean view)
   |
   v
4. Step: Staff clicks "Review Codes" tab
   |
   v
5. Step: SCR-018 Code Verification / Default (code list loads)
   - Action: Each code card shows: Code, Description, Confidence bar, Source citation, Extracted snippet
   |
   v
6. Decision Point – Staff action per code:
   +-- Accept → StaffAction = Accepted; card collapses with ✓
   +-- Reject → StaffAction = Rejected; card collapses with ✗
   +-- Substitute → Inline text field appears; staff enters substitute code; StaffAction = Substituted
   |
   v
7. Exit: SCR-018 / All Reviewed
   - Trigger: Toast "Coding session complete – Agreement Rate: XX%"
   - Agreement rate meter updates in real-time as each code is reviewed
```

---

### Flow: FL-007 – Admin User Management

**Flow ID**: FL-007
**Derived From**: FR-001, FR-002
**Personas Covered**: Admin
**Description**: Admin creates, edits, and deactivates user accounts for Staff and Patient roles.

#### Flow Sequence

```text
1. Entry: SCR-019 Admin Dashboard / Default
   - Trigger: Admin logs in; role-based redirect lands on user management
   |
   v
2. Decision Point – Admin intent:
   +-- Create new user → SCR-020 / Create mode
   +-- Edit existing → SCR-020 / Edit mode (prefilled form)
   +-- Deactivate → SCR-020 / Deactivate Confirm modal
   |
   v
3. Step: SCR-020 / Create or Edit mode
   - Action: Admin fills name, email, role (Staff/Patient), and submits
   |
   v
4. Decision Point – Validation:
   +-- Email conflict → SCR-020 / Validation error inline
   +-- Self-deactivation attempt → Blocked: "You cannot deactivate your own account"
   +-- Success → SCR-019 / Default with updated user list
   |
   v
5. Exit: SCR-019 / Default
   - Trigger: Toast "User account created/updated/deactivated successfully"
```

---

## 12. Export Requirements

### JPG Export Settings

| Setting | Value |
|---------|-------|
| Format | JPG |
| Quality | High (85%) |
| Scale – Mobile | 2× |
| Scale – Web | 2× |
| Color Profile | sRGB |

### Export Naming Convention

`UPACI__<Platform>__<ScreenName>__<State>__v1.jpg`

*(UPACI = Unified Patient Access & Clinical Intelligence)*

### Export Manifest Summary

| Screen | States | Platform | Total JPGs |
|--------|--------|----------|------------|
| SCR-001 to SCR-012 (Patient) | 5 per screen | Web + Mobile | 120 |
| SCR-013 to SCR-018 (Staff) | 5 per screen | Web (Desktop) | 30 |
| SCR-019 to SCR-023 (Admin) | 5 per screen | Web (Desktop) | 25 |

**Total Export Count:**
- Screens: 23
- States per screen: 5 average
- Total JPGs: ~175

---

## 13. Figma File Structure

### Page Organization

```text
UPACI – Unified Patient Access & Clinical Intelligence Platform
├── 00_Cover
│   └── Project info, version 1.0, date 2026-05-06, personas, stakeholders
├── 01_Foundations
│   ├── Color tokens (Light mode)
│   ├── Typography scale (Inter / Mono)
│   ├── Spacing scale (4px base grid)
│   ├── Border radius tokens
│   ├── Elevation / shadows
│   └── Grid definitions (12-col desktop / 4-col mobile)
├── 02_Components
│   ├── C/Actions/Button (Primary, Secondary, Ghost, Danger)
│   ├── C/Actions/IconButton
│   ├── C/Actions/Link, ToggleLink
│   ├── C/Inputs/TextField, PasswordField, Select, DatePicker
│   ├── C/Inputs/Textarea, Checkbox, Toggle, FileUpload
│   ├── C/Navigation/AppShell, Sidebar, Header, Breadcrumb
│   ├── C/Navigation/Tabs, StepIndicator, Pagination
│   ├── C/Content/Card, AppointmentCard, CodeSuggestionCard
│   ├── C/Content/DataPointCard, QueueListItem, DataTable
│   ├── C/Badges/RiskBadge, StatusBadge, AiBadge, ConfirmedBadge
│   ├── C/Badges/InsuranceStatusChip, FilterChip
│   └── C/Feedback/Modal, AlertBanner, Toast, ProgressBar, Skeleton
│       C/Feedback/TypingIndicator, EmptyState, ConfidenceBar
├── 03_Patterns
│   ├── Auth form pattern (SCR-001, SCR-003)
│   ├── Multi-step booking pattern (SCR-005)
│   ├── AI chat pattern (SCR-008)
│   ├── Trust-First verification pattern (SCR-018)
│   ├── Queue management pattern (SCR-015)
│   └── Empty / Loading / Error patterns
├── 04_Screens
│   ├── [Patient] SCR-001 through SCR-012 / (5 states each)
│   ├── [Staff] SCR-013 through SCR-018 / (5 states each)
│   └── [Admin] SCR-019 through SCR-023 / (5 states each)
├── 05_Prototype
│   ├── FL-001: Patient Registration & Login
│   ├── FL-002: Patient Appointment Booking
│   ├── FL-003: Patient Intake (AI + Manual)
│   ├── FL-004: Clinical Document Upload
│   ├── FL-005: Staff Walk-In & Queue Management
│   ├── FL-006: Staff 360° View & Code Verification
│   └── FL-007: Admin User Management
└── 06_Handoff
    ├── Token usage rules
    ├── Component interaction notes
    ├── Responsive specs (3 breakpoints)
    ├── Accessibility notes (WCAG 2.2 AA)
    └── Edge case documentation
```

---

## 14. Quality Checklist

### Pre-Export Validation

- [ ] All 23 screens have 5 states: Default / Loading / Empty / Error / Validation (or contextual equivalent)
- [ ] All components use design tokens — no hard-coded hex or pixel values
- [ ] Color contrast ≥4.5:1 for text; ≥3:1 for UI components and focus rings (WCAG AA)
- [ ] Focus states defined for all interactive elements
- [ ] Touch targets ≥44×44px on mobile screens
- [ ] All 7 prototype flows wired and functional in 05_Prototype
- [ ] Naming conventions followed: screen files, component variants, state names
- [ ] Export manifest complete with all state × screen combinations
- [ ] Risk badges include color + icon + text label (UXR-205, UXR-402)
- [ ] AI vs human-confirmed data visually distinct (UXR-403)
- [ ] Confidence score bars rendered with color + numeric % (UXR-404)
- [ ] Source citations visible before Accept/Reject buttons on SCR-018 (UXR-103)

### Post-Generation

- [ ] designsystem.md updated with Figma page references
- [ ] Export manifest JPG count verified
- [ ] Handoff documentation in 06_Handoff is complete
