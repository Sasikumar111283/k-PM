# Figma Design Specification - ClinIQ (Unified Patient Access & Clinical Intelligence Platform)

## 1. Figma Specification

**Platform**: Responsive Web (React 18 / Next.js 14) — Desktop-first with full mobile/tablet support

**UI Impact Confirmed**: UC-001 through UC-006 all involve direct patient and staff interactions with forms, dashboards, lists, modals, and AI-assisted interfaces. 6 use cases, 3 personas, confirmed UI impact.

---

## 2. Source References

### Primary Source

| Document | Path | Purpose |
|---|---|---|
| Requirements | [spec.md](.propel/context/docs/spec.md) | Personas, use cases, FR-XXX with UI impact |
| Architecture | [design.md](.propel/context/docs/design.md) | NFR, TR, session/security constraints affecting UI |
| Epics | [epics.md](.propel/context/docs/epics.md) | SCR-to-EP traceability for EP-001, EP-002, EP-004, EP-006, EP-007, EP-008, EP-009 |

### Related Documents

| Document | Path | Purpose |
|---|---|---|
| Design System | [designsystem.md](.propel/context/docs/designsystem.md) | Tokens, branding, component specifications |

---

## 3. UX Requirements

### UXR Requirements Table

| UXR-ID | Category | Requirement | Acceptance Criteria | Screens Affected |
|---|---|---|---|---|
| UXR-001 | Usability | System MUST provide access to any core feature within 3 clicks from the authenticated home screen | Click-depth audit on all P0 screens passes ≤3 | All screens |
| UXR-002 | Usability | System MUST display clear, role-appropriate navigation so Patients see only patient flows and Staff see only staff/operational flows | Role-based nav audit: no cross-role menu items visible | All authenticated screens |
| UXR-003 | Usability | System MUST show explicit inline status for long-running operations (document extraction, AI coding suggestion) so users know the system is working | Status polling indicator visible within 1 second of async job start | SCR-011, SCR-012, SCR-015, SCR-016 |
| UXR-004 | Usability | System MUST allow patients to switch between AI conversational and manual intake modes without losing any previously entered data | Mode switch test: all captured fields survive mode toggle | SCR-007, SCR-008 |
| UXR-101 | Usability | System MUST surface the most critical staff workflow action (mark arrived, resolve conflict, approve code) as the primary CTA on every staff operational screen | Heuristic audit: primary CTA identifiable within 3 seconds | SCR-013, SCR-014, SCR-015, SCR-016, SCR-017 |
| UXR-201 | Accessibility | System MUST comply with WCAG 2.2 Level AA for all screens including full keyboard navigation, focus management, and visible focus indicators | axe-core / WAVE audit returns 0 critical, 0 serious violations | All screens |
| UXR-202 | Accessibility | System MUST provide descriptive ARIA labels for all interactive elements, including AI conversational chat, slot picker, document upload, and code approval actions | Screen-reader (NVDA/VoiceOver) traversal test passes for all P0 screens | All P0 screens |
| UXR-203 | Accessibility | System MUST maintain a minimum 4.5:1 colour contrast ratio for all body text and 3:1 for large text and UI components | Contrast audit against designsystem.md colour tokens passes | All screens |
| UXR-204 | Accessibility | System MUST display visible session timeout warning 2 minutes before the 15-minute inactivity limit with a keyboard-accessible extend-session action | Timeout modal appears at 13-minute mark; dismissable via keyboard | All authenticated screens |
| UXR-301 | Responsiveness | System MUST adapt to three breakpoints: mobile (320–767px), tablet (768–1023px), and desktop (1024px+) with no horizontal scrolling at any breakpoint | Responsive audit at 320px, 768px, 1024px, 1440px passes | All screens |
| UXR-302 | Responsiveness | System MUST display the staff same-day queue and patient profile 360 view in a usable single-column layout on tablet without loss of critical data | Manual tablet (768px) review: all critical columns or drill-downs accessible | SCR-013, SCR-015 |
| UXR-401 | Visual Design | System MUST apply the ClinIQ design system tokens (colours, typography, spacing, radius, shadows) consistently across all screens with no custom one-off overrides | Design token audit: 0 hardcoded hex/px values outside designsystem.md | All screens |
| UXR-402 | Visual Design | System MUST use a visually distinct severity colour coding (Critical = red, High = orange, Medium = amber, Low = blue-grey) for all clinical conflict and alert indicators | Colour-severity mapping audit against designsystem.md semantic tokens | SCR-015, SCR-016 |
| UXR-403 | Visual Design | System MUST clearly differentiate AI-generated content (suggestions, extracted facts) from human-confirmed data using a consistent visual indicator (badge, border, or icon) | Design review: AI-generated vs confirmed visual distinction present on all affected screens | SCR-012, SCR-016, SCR-017 |
| UXR-501 | Interaction | System MUST provide visual feedback (spinner, progress indicator, or skeleton screen) within 200ms of any user action that triggers a network request or async job | Performance-plus-UX test: feedback visible ≤200ms after action | All screens with async calls |
| UXR-502 | Interaction | System MUST animate screen transitions and drawer/modal appearances within 150–300ms using a consistent easing curve to reinforce spatial hierarchy | Animation timing audit: transitions within 150–300ms range | All screens with modals/drawers |
| UXR-503 | Interaction | System MUST keep the booking confirmation flow completable without scrolling on desktop (1440px) in a single viewport to maximise booking conversion | Single-viewport audit: confirmation summary visible without scroll at 1440px | SCR-006 |
| UXR-601 | Error Handling | System MUST display human-readable, actionable error messages for all failure states — never expose raw API errors, stack traces, or technical identifiers to users | Error state review: no technical strings visible on any error UI | All screens with error states |
| UXR-602 | Error Handling | System MUST provide a clear recovery path (retry button, alternative action, or support contact) on every error state screen | Error state audit: recovery action present on all error states | All screens |
| UXR-603 | Error Handling | System MUST display form validation errors inline, adjacent to the invalid field, with icon and descriptive text — not only as a top-level banner | Form validation test: field-level errors visible on all form screens | SCR-003, SCR-005, SCR-007, SCR-008, SCR-013 |

---

## 4. Personas Summary

| Persona | Role | Primary Goals | Key Screens |
|---|---|---|---|
| Patient | End user booking and completing intake | Book appointments, complete intake (AI or manual), upload documents, receive reminders | SCR-001, SCR-003–SCR-010 |
| Staff | Front desk / clinical support | Register walk-ins, manage same-day queue, review conflicts, approve ICD-10/CPT codes | SCR-001, SCR-013–SCR-017 |
| Admin | Platform administrator | Manage user accounts, configure policies, view audit logs | SCR-001, SCR-018–SCR-019 |

---

## 5. Information Architecture

### Site Map

```text
ClinIQ Platform
+-- [Public]
|   +-- SCR-001: Login / Authentication
|   +-- SCR-002: Forgot Password
|
+-- [Patient Portal]
|   +-- SCR-003: Patient Home / Dashboard
|   +-- SCR-004: Slot Search & Availability
|   +-- SCR-005: Slot Selection & Booking Initiation
|   +-- SCR-006: Booking Confirmation Summary
|   +-- SCR-007: AI Conversational Intake
|   +-- SCR-008: Manual Intake Form
|   +-- SCR-009: Intake Review & Submit
|   +-- SCR-010: Clinical Document Upload
|   +-- SCR-011: Document Upload Status
|
+-- [Staff Dashboard]
|   +-- SCR-012: Staff Home / Operational Dashboard
|   +-- SCR-013: Same-Day Queue & Walk-In Registration
|   +-- SCR-014: Patient Profile 360 View
|   +-- SCR-015: Conflict Review Panel
|   +-- SCR-016: ICD-10/CPT Coding Workspace
|   +-- SCR-017: Conflict Resolution Detail
|
+-- [Admin Panel]
|   +-- SCR-018: User Management
|   +-- SCR-019: Audit Log Viewer
|
+-- [Shared]
    +-- SCR-020: Session Timeout Warning (modal overlay)
    +-- SCR-021: 404 / Not Found
```

### Navigation Patterns

| Pattern | Type | Behaviour |
|---|---|---|
| Primary Nav | Role-scoped sidebar | Desktop: collapsed icon sidebar (expand on hover); Tablet/Mobile: bottom nav (Patient) or hamburger (Staff/Admin) |
| Secondary Nav | Page-level tabs | Tabs within Patient Profile 360 (overview, documents, conflicts, coding); Intake mode switcher |
| Utility Nav | Top bar user menu | Avatar → My Profile, Sign Out; session countdown badge (UXR-204) |
| Breadcrumb | Path indicator | On all deep-linked screens (e.g., Staff → Queue → Patient Profile 360 → Conflicts) |

---

## 6. Screen Inventory

### Screen List

| Screen ID | Screen Name | Derived From | UXR-XXX Mapped | Personas Covered | Priority | States Required |
|---|---|---|---|---|---|---|
| SCR-001 | Login / Authentication | UC-001 precondition, FR-001, FR-021, FR-022 | UXR-201, UXR-203, UXR-501, UXR-601, UXR-603 | Patient, Staff, Admin | P0 | Default, Loading, Error, Validation, (Empty N/A) |
| SCR-002 | Forgot Password | FR-001, FR-021 | UXR-201, UXR-601, UXR-603 | Patient, Staff, Admin | P1 | Default, Loading, Success, Error, Validation |
| SCR-003 | Patient Home / Dashboard | UC-001 entry, FR-002 | UXR-001, UXR-002, UXR-301, UXR-501 | Patient | P0 | Default, Loading, Empty, Error |
| SCR-004 | Slot Search & Availability | UC-001 step 1, FR-002 | UXR-001, UXR-003, UXR-301, UXR-501, UXR-601, UXR-602 | Patient | P0 | Default, Loading, Empty, Error |
| SCR-005 | Slot Selection & Booking Initiation | UC-001 step 2–3, UC-002, FR-003, FR-008 | UXR-001, UXR-301, UXR-501, UXR-601, UXR-603 | Patient | P0 | Default, Loading, Error, Validation |
| SCR-006 | Booking Confirmation Summary | UC-001 step 5–6, FR-011 | UXR-001, UXR-503, UXR-301, UXR-501 | Patient | P0 | Default, Loading, Error |
| SCR-007 | AI Conversational Intake | UC-001 step 3 (AI path), FR-004, FR-005 | UXR-004, UXR-201, UXR-202, UXR-301, UXR-403, UXR-501, UXR-601, UXR-602 | Patient | P0 | Default, Loading, Error, Empty |
| SCR-008 | Manual Intake Form | UC-001 step 3 (Manual path), FR-004, FR-005 | UXR-004, UXR-201, UXR-301, UXR-501, UXR-601, UXR-603 | Patient | P0 | Default, Loading, Error, Validation |
| SCR-009 | Intake Review & Submit | UC-001 step 4, FR-005, FR-006 | UXR-001, UXR-301, UXR-501, UXR-601 | Patient | P0 | Default, Loading, Error |
| SCR-010 | Clinical Document Upload | UC-005 step 1, FR-015 | UXR-201, UXR-202, UXR-301, UXR-501, UXR-601, UXR-602 | Patient | P1 | Default, Loading, Error, Validation |
| SCR-011 | Document Upload Status | UC-005 step 2, FR-015, NFR-011 | UXR-003, UXR-301, UXR-501, UXR-601, UXR-602 | Patient | P1 | Default, Loading (processing), Empty, Error |
| SCR-012 | Staff Home / Operational Dashboard | UC-004 entry, UC-005 alert, UC-006 entry, FR-013 | UXR-002, UXR-101, UXR-301, UXR-402, UXR-501 | Staff | P0 | Default, Loading, Empty, Error |
| SCR-013 | Same-Day Queue & Walk-In Registration | UC-004, FR-013, FR-014 | UXR-101, UXR-201, UXR-302, UXR-501, UXR-601, UXR-603 | Staff | P0 | Default, Loading, Empty, Error, Validation |
| SCR-014 | Patient Profile 360 View | UC-005 step 3–4, UC-006 step 1, FR-016 | UXR-002, UXR-302, UXR-403, UXR-501, UXR-601 | Staff | P0 | Default, Loading, Empty, Error |
| SCR-015 | Conflict Review Panel | UC-005 step 5, FR-017 | UXR-101, UXR-402, UXR-403, UXR-302, UXR-501, UXR-601, UXR-602 | Staff | P0 | Default, Loading, Empty, Error |
| SCR-016 | ICD-10/CPT Coding Workspace | UC-006, FR-018, FR-019 | UXR-101, UXR-403, UXR-301, UXR-501, UXR-601, UXR-602 | Staff | P0 | Default, Loading, Empty, Error |
| SCR-017 | Conflict Resolution Detail | UC-005 step 5 (alternative path), FR-017 | UXR-101, UXR-402, UXR-403, UXR-501, UXR-601 | Staff | P0 | Default, Loading, Error, Validation |
| SCR-018 | User Management | FR-001, Admin role | UXR-201, UXR-301, UXR-501, UXR-601 | Admin | P1 | Default, Loading, Empty, Error |
| SCR-019 | Audit Log Viewer | FR-020, NFR-012 | UXR-201, UXR-301, UXR-501, UXR-601 | Admin | P1 | Default, Loading, Empty, Error |
| SCR-020 | Session Timeout Warning (modal) | FR-021, NFR-006 | UXR-204, UXR-201, UXR-501 | Patient, Staff, Admin | P0 | Default, Countdown |
| SCR-021 | 404 / Not Found | System-wide | UXR-601, UXR-602 | Patient, Staff, Admin | P1 | Default |

### Priority Legend

- **P0**: Critical path — must-have for MVP launch
- **P1**: Core functionality — high priority post-MVP
- **P2**: Important features — medium priority
- **P3**: Nice-to-have

### Screen-to-Persona Coverage Matrix

| Screen | Patient | Staff | Admin | Notes |
|---|---|---|---|---|
| SCR-001 | Primary | Primary | Primary | Shared login; role determines redirect |
| SCR-002 | Primary | Primary | Primary | Shared password recovery |
| SCR-003–SCR-011 | Primary | — | — | Patient portal only |
| SCR-012–SCR-017 | — | Primary | — | Staff operations only |
| SCR-018–SCR-019 | — | — | Primary | Admin management only |
| SCR-020 | Primary | Primary | Primary | Cross-role inactivity modal |
| SCR-021 | Primary | Primary | Primary | Shared error screen |

### Modal / Overlay Inventory

| Name | Type | Trigger | Parent Screen(s) | Priority |
|---|---|---|---|---|
| Session Timeout Warning | Modal | 13-minute inactivity mark | All authenticated screens | P0 |
| Slot Conflict Alert | Toast/Banner | Concurrent booking conflict (HTTP 409) | SCR-005 | P0 |
| Swap Preference Confirmation | Modal | Patient selects preferred unavailable slot | SCR-005 | P0 |
| Insurance Pre-Check Result | Inline Banner | Intake submit — pre-check returns invalid | SCR-009 | P0 |
| Conflict Critical Alert | Modal | Extraction worker raises Critical conflict | SCR-012, SCR-015 | P0 |
| AI Unavailable Degraded Mode | Banner | Circuit breaker open on coding workspace | SCR-016 | P0 |
| Code Approval Confirm Dialog | Dialog | Staff clicks "Approve Codes" | SCR-016 | P0 |
| Walk-In Account Creation Drawer | Drawer | Staff toggles "Create Account" during walk-in | SCR-013 | P0 |
| Conflict Resolution Confirm Dialog | Dialog | Staff resolves conflict | SCR-017 | P0 |

---

## 7. Content & Tone

### Voice & Tone

- **Overall Tone**: Calm, clear, professional — clinical context demands precision without being cold; patient-facing copy leans empathetic; staff-facing copy is direct and action-oriented
- **Error Messages**: Non-blaming, specific, and actionable (e.g., "This slot was just taken — choose another below." not "Booking failed.")
- **Empty States**: Guiding with clear CTAs (e.g., "No documents uploaded yet — upload your medical history to speed up your visit.")
- **Success Messages**: Brief and orienting (e.g., "Appointment confirmed. A confirmation email is on its way.")
- **AI Content Labels**: Clearly marked "AI Suggested" with source citation; never presented as definitive without staff approval

### Content Guidelines

- **Headings**: Sentence case throughout
- **CTAs**: Specific action verbs ("Book this slot", "Upload documents", "Approve codes", "Resolve conflict") — never generic "Submit" or "OK"
- **Labels**: Concise, medical-context appropriate (e.g., "Date of birth" not "DOB"; "Policy ID" not "Ins. ID")
- **Placeholder Text**: Descriptive examples (e.g., "e.g. BlueCross BlueShield" not "Enter insurance name")

---

## 8. Data & Edge Cases

### Data Scenarios

| Scenario | Description | Handling |
|---|---|---|
| No available slots | Provider has no open slots for selected criteria | Empty state with "Join waitlist" CTA (SCR-004) |
| No documents uploaded | Patient has no clinical history | Empty state with "Upload documents" CTA (SCR-014) |
| AI extraction in progress | Long document processing (≤30s per NFR-011) | Processing state with animated status indicator (SCR-011) |
| AI extraction failed | Extraction worker failed | Error state with "Retry" and "Manual entry" options (SCR-011) |
| All AI suggestions rejected | Staff rejects all ICD-10/CPT suggestions | Manual coding form shown; rejection captured for model feedback (SCR-016) |
| Circuit breaker open | OpenAI API unavailable | Degraded mode banner; manual coding fallback (SCR-016) |
| Large patient document set | >50 documents uploaded | Paginated document list with search/filter (SCR-014) |
| Concurrent slot conflict | Two patients booking same slot simultaneously | HTTP 409 → slot conflict toast + refreshed slot list (SCR-005) |
| Insurance pre-check: unknown | Policy ID not in dummy dataset | Informational banner (not blocking); staff can override (SCR-009) |
| Critical conflict detected | Medication contradiction or contraindication | Critical alert modal on staff dashboard; conflict badge on patient profile (SCR-012, SCR-015) |

### Edge Cases

| Case | Screen(s) Affected | Solution |
|---|---|---|
| Long provider/patient names | All cards, table rows | Truncate with full name in tooltip (max 2 lines) |
| Missing patient photo | Profile 360 view, queue card | Avatar placeholder with initials |
| PHI fields empty | Patient profile 360 | Show "Not on file" not blank/null |
| Session timeout during intake | SCR-007, SCR-008 | Session timeout modal; restore intake draft from Redis on re-login |
| Slot swap auto-fulfilled during active session | SCR-006 (post-booking) | Toast notification: "Your preferred slot is now confirmed" |
| Long ICD-10 description text | SCR-016 code cards | Expand/collapse toggle; full text in tooltip |
| Document with low extraction confidence | SCR-014, SCR-015 | Fields marked with "Review required" badge; mandatory staff review flag |
| Admin audit log — very large dataset | SCR-019 | Server-side pagination, date-range filter, export to CSV |

---

## 9. Branding & Visual Direction

*See [designsystem.md](.propel/context/docs/designsystem.md) for all design tokens.*

### Branding Assets

- **Logo**: ClinIQ wordmark — to be created; placeholder: text-based with primary brand colour
- **Icon Style**: Outlined icons (Lucide React icon set — consistent weight, 24px default)
- **Illustration Style**: Minimal flat illustrations for empty states only; no decorative illustrations on clinical data screens
- **Photography Style**: Not applicable — clinical data platform; use abstract medical iconography instead

### Visual Direction Notes

- Clinical data screens (SCR-014–SCR-017) use higher information density layouts — whitespace reduced vs patient portal
- AI-generated content uses a consistent "AI badge" (sparkle icon + "AI Suggested" label in designsystem `surface.ai` colour token)
- Severity colour coding applied to conflict indicators: Critical (red-600), High (orange-500), Medium (amber-400), Low (blue-grey-400)
- PHI data fields on staff screens display a subtle lock icon to signal sensitivity

---

## 10. Component Specifications

*Full component specifications in [designsystem.md](.propel/context/docs/designsystem.md).*

### Required Components per Screen

| Screen ID | Components Required | Notes |
|---|---|---|
| SCR-001 | TextField (2), Button (2), Link (1), Alert (1) | Email + password, Login + SSO, Forgot Password, error banner |
| SCR-003 | Card (3), Header (1), StatusBadge (N) | Upcoming appointments, quick actions, notification count |
| SCR-004 | DatePicker (1), Select (2), SlotCard (N), EmptyState (1), Pagination | Provider, location, date; slot grid |
| SCR-005 | SlotCard (1), Toggle (1), Modal (1), Button (2) | Selected slot, preferred slot toggle, swap modal |
| SCR-006 | SummaryCard (1), Button (1), Alert (1) | Booking summary, confirm CTA, insurance result |
| SCR-007 | ChatBubble (N), TextField (1), Button (1), AiBadge (1), Spinner (1) | Conversational intake; AI badge on AI messages |
| SCR-008 | TextField (N), Select (N), DatePicker (1), Button (2), Alert (1) | Manual intake form fields |
| SCR-009 | ReviewList (1), Button (2), InsuranceStatusBanner (1) | Intake data review, submit/back, insurance result |
| SCR-010 | FileDropzone (1), FileList (N), Button (1), Alert (1) | Drag-drop upload, file list, submit |
| SCR-011 | ProgressCard (N), StatusBadge (N), Button (1) | Per-document extraction progress, status |
| SCR-012 | AlertBanner (N), QueueSummaryCard (1), ConflictBadge (N), QuickAction (N) | Staff ops overview, critical alerts |
| SCR-013 | DataTable (1), Button (2), Drawer (1), TextField (3), Select (1), StatusBadge (N) | Queue table, walk-in registration drawer |
| SCR-014 | Tabs (4), DataList (N), DocumentCard (N), AiBadge (N), SeverityBadge (N) | 360 profile tabs: overview, documents, conflicts, coding |
| SCR-015 | ConflictCard (N), SeverityBadge (N), Button (2), EmptyState (1) | Conflict list with severity; resolve/dismiss actions |
| SCR-016 | CodeSuggestionCard (N), AiBadge (1), EvidencePanel (1), Button (3), Alert (1) | ICD-10/CPT suggestions, evidence, approve/reject/manual |
| SCR-017 | ConflictDetailView (1), SourceDocumentPanel (1), Button (2), Textarea (1) | Conflict detail, source evidence, resolve with note |
| SCR-018 | DataTable (1), Button (2), Modal (1), TextField (3), Select (1) | User list, create/edit modal |
| SCR-019 | DataTable (1), DateRangePicker (1), Select (2), Button (1) | Audit log, date/type filters, export |
| SCR-020 | Modal (1), CountdownTimer (1), Button (2) | Timeout warning, extend/logout actions |

### Component Summary

| Category | Components | Variants |
|---|---|---|
| Actions | Button | Primary, Secondary, Ghost, Danger × S/M/L × Default/Loading/Disabled |
| Inputs | TextField, Select, DatePicker, DateRangePicker, Textarea, Toggle, FileDropzone | With/without label, error state, disabled |
| Navigation | Header, Sidebar, Tabs, BottomNav, Breadcrumb | Desktop/mobile variants |
| Content | Card, SlotCard, ConflictCard, CodeSuggestionCard, DocumentCard, DataTable, DataList, ReviewList, SummaryCard | Content variants |
| Feedback | Modal, Drawer, Toast, Alert, Banner, Skeleton, Spinner, ProgressCard | Types + states |
| Clinical-specific | AiBadge, SeverityBadge, StatusBadge, CountdownTimer, ChatBubble, EvidencePanel, InsuranceStatusBanner | Medical context indicators |

---

## 11. Prototype Flows

### Flow: FL-001 — Patient Books Appointment with AI Intake

**Flow ID**: FL-001
**Derived From**: UC-001
**Personas Covered**: Patient
**Description**: Patient completes end-to-end appointment booking using AI conversational intake, from slot search to confirmation.

#### Flow Sequence

```text
1. Entry: SCR-001 / Default
   Trigger: Patient navigates to platform URL
   |
   v
2. SCR-001: Login / Default → Loading → authenticated
   Action: Enter credentials, submit
   |
   v
3. SCR-003: Patient Home / Default
   Action: Click "Book appointment"
   |
   v
4. SCR-004: Slot Search / Default → Loading → Default (results)
   Action: Enter provider/location/date; view available slots
   |
   v
5. SCR-005: Slot Selection / Default
   Action: Select slot; optionally flag preferred slot (swap toggle)
   |
   Decision: Concurrent conflict?
   +-- YES (HTTP 409) → SCR-005 / Error (slot conflict toast) → re-select
   +-- NO → continue
   |
   v
6. SCR-007: AI Conversational Intake / Default → Loading (per AI response)
   Action: Patient responds to AI questions; fields populated
   |
   Decision: Switch to manual?
   +-- YES → SCR-008 / Default (fields pre-populated)
   +-- NO → continue AI flow
   |
   v
7. SCR-009: Intake Review / Default
   Action: Review responses; insurance pre-check result shown
   |
   Decision: Insurance pre-check
   +-- Valid → continue
   +-- Unknown → informational banner; patient can proceed
   |
   v
8. SCR-006: Booking Confirmation / Loading → Default
   Action: System confirms booking; PDF sent
   |
Exit: SCR-003 / Default (appointment visible in upcoming appointments)
```

#### Required Interactions

- Slot conflict toast dismissed on re-selection
- AI response typing animation (Skeleton state until response)
- Mode switch preserves all entered intake fields (UXR-004)
- Confirmation screen completable in single viewport at 1440px (UXR-503)

---

### Flow: FL-002 — Patient Books Appointment with Manual Intake

**Flow ID**: FL-002
**Derived From**: UC-001 (manual path), FR-004
**Personas Covered**: Patient
**Description**: Patient completes booking using the manual intake form without AI assistance.

#### Flow Sequence

```text
1. SCR-001 → SCR-003 → SCR-004 → SCR-005 (same as FL-001 steps 1–5)
   |
   v
2. SCR-008: Manual Intake Form / Default
   Action: Fill all required fields manually
   |
   Decision: Validation
   +-- Invalid → SCR-008 / Validation (inline field errors, UXR-603)
   +-- Valid → continue
   |
   v
3. SCR-009 → SCR-006 (same as FL-001 steps 7–8)
```

---

### Flow: FL-003 — Preferred Slot Swap Registration

**Flow ID**: FL-003
**Derived From**: UC-002, FR-008, FR-009
**Personas Covered**: Patient
**Description**: Patient selects unavailable preferred slot alongside fallback booking; system auto-swaps when preferred becomes available.

#### Flow Sequence

```text
1. SCR-005 / Default
   Action: Select available fallback slot; enable "Swap to preferred" toggle
   |
   v
2. Swap Preference Modal / Default
   Action: Search for and select unavailable preferred slot; confirm
   |
   v
3. Booking proceeds via FL-001 or FL-002 with preferredSlotId recorded
   |
   v
4. [Background] Swap job fulfils preference when preferred slot opens
   Action: SwapAlert toast delivered to patient on next login/session
   |
Exit: SCR-003 / Default (updated appointment card shows new slot)
```

---

### Flow: FL-004 — Clinical Document Upload

**Flow ID**: FL-004
**Derived From**: UC-005 steps 1–2, FR-015
**Personas Covered**: Patient
**Description**: Patient uploads clinical documents which trigger async AI extraction.

#### Flow Sequence

```text
1. SCR-003 / Default
   Action: Click "Upload medical documents"
   |
   v
2. SCR-010: Document Upload / Default
   Action: Drag-drop or browse files (PDF/DOCX/image)
   |
   Decision: MIME/size validation
   +-- Invalid → SCR-010 / Validation (inline error per file)
   +-- Valid → continue
   |
   v
3. SCR-010: Uploading / Loading state (progress per file)
   |
   v
4. SCR-011: Document Upload Status / Loading (processing)
   Action: View per-document extraction status
   |
   Decision: Extraction complete?
   +-- In progress → polling status (UXR-003)
   +-- Completed → SCR-011 / Default (checkmarks per document)
   +-- Failed → SCR-011 / Error (retry action)
```

---

### Flow: FL-005 — Staff Walk-In Registration and Queue Management

**Flow ID**: FL-005
**Derived From**: UC-004, FR-013, FR-014
**Personas Covered**: Staff
**Description**: Staff registers a walk-in patient and manages same-day queue and arrival status.

#### Flow Sequence

```text
1. SCR-001 / Default (Staff login) → SCR-012 / Default
   |
   v
2. SCR-013: Same-Day Queue / Default
   Action: View queue; click "Register walk-in"
   |
   v
3. Walk-In Registration Drawer / Default
   Action: Search for existing patient or enter new patient details
   |
   Decision: Patient found?
   +-- YES → pre-fill from existing profile; confirm
   +-- NO → enter new patient details; optionally create account
   |
   v
4. Decision: Same-day capacity?
   +-- Slot available → SCR-013 / Default (queue updated, position shown)
   +-- No capacity → SCR-013 / Default (overflow waitlist banner)
   |
   v
5. SCR-013 / Default
   Action: Click "Mark arrived" for patient at check-in
   |
Exit: SCR-013 / Default (patient status = Arrived)
```

---

### Flow: FL-006 — Staff Reviews Conflicts and Approves ICD-10/CPT Codes

**Flow ID**: FL-006
**Derived From**: UC-005 step 5, UC-006, FR-017, FR-018, FR-019
**Personas Covered**: Staff
**Description**: Staff reviews AI-extracted clinical conflicts and approves coding suggestions for a patient encounter.

#### Flow Sequence

```text
1. SCR-012 / Default
   Action: Click conflict alert badge → SCR-015 or click patient name → SCR-014
   |
   v
2. SCR-014: Patient Profile 360 / Default
   Action: Review consolidated patient data; navigate to Conflicts tab
   |
   v
3. SCR-015: Conflict Review Panel / Default
   Action: Review conflict list; click conflict for detail
   |
   v
4. SCR-017: Conflict Resolution Detail / Default
   Action: Review source evidence; enter resolution note; click "Resolve"
   |
   Decision: Resolution valid?
   +-- Validation error → SCR-017 / Validation
   +-- Confirmed → SCR-015 / Default (conflict removed from list)
   |
   v
5. SCR-016: ICD-10/CPT Coding Workspace / Default → Loading (suggestion generation)
   Action: Click "Generate suggestions"; view AI-proposed codes with evidence
   |
   Decision: AI available?
   +-- Available → codes displayed with AiBadge; evidence panel open
   +-- Circuit open → SCR-016 / Degraded mode banner; manual coding form
   |
   v
6. SCR-016 / Default
   Action: Review/edit codes; click "Approve"
   |
   v
7. Code Approval Confirm Dialog / Default
   Action: Confirm approval
   |
Exit: SCR-016 / Default (codes locked with Approved status badge)
```

---

## 12. Screen State Specifications

### SCR-001: Login / Authentication

| State | Description | Trigger |
|---|---|---|
| Default | Email + password fields enabled; "Sign in" CTA active; WCAG 2.2 AA focus indicators | Page load |
| Loading | "Sign in" shows spinner; fields disabled; "Authenticating…" sr-only text | Submit clicked |
| Error | Alert banner: "Invalid email or password — please try again"; retry available | Authentication failure |
| Validation | Inline errors: "Email is required" / "Password is required" adjacent to fields with red border | Submit with empty fields |

### SCR-007: AI Conversational Intake

| State | Description | Trigger |
|---|---|---|
| Default | Chat thread visible; AI prompt displayed; text input focused; mode switch button visible | Intake session start |
| Loading | Skeleton chat bubble appears while awaiting AI response (200ms max UXR-501) | Patient message sent |
| Error | Error banner: "AI temporarily unavailable — switch to manual form?" with CTA | AI endpoint failure |
| Empty | Welcome message: "Hi [name], I'll ask you a few questions to prepare for your visit." | Session start (no messages yet) |

### SCR-012: Staff Home / Operational Dashboard

| State | Description | Trigger |
|---|---|---|
| Default | Queue summary card, pending conflict badges, quick-action buttons | After Staff login |
| Loading | Skeleton cards while data fetches | Dashboard load |
| Empty | "No pending items for today." with "Register walk-in" CTA | No queue/conflict items |
| Error | Alert: "Unable to load dashboard — retry" | API failure |

### SCR-016: ICD-10/CPT Coding Workspace

| State | Description | Trigger |
|---|---|---|
| Default | Patient summary panel; "Generate suggestions" CTA | Coding workspace opened |
| Loading | Skeleton code suggestion cards with animated progress indicator | RAG suggestion generation in progress |
| Empty | "No suggestions generated yet — click Generate." | Before first suggestion call |
| Error | Circuit breaker degraded mode banner: "AI coding unavailable — manual entry required" | Polly circuit open |

---

## 13. Export Requirements

### JPG Export Settings

| Setting | Value |
|---|---|
| Format | JPG |
| Quality | High (85%) |
| Scale — Mobile | 2x |
| Scale — Web | 2x |
| Color Profile | sRGB |

### Export Naming Convention

`ClinIQ__<Platform>__<ScreenName>__<State>__v<Version>.jpg`

### Export Manifest (P0 Screens, 2 Key States Each)

| Screen | State | Platform | Filename |
|---|---|---|---|
| SCR-001 | Default | Web | ClinIQ__Web__Login__Default__v1.jpg |
| SCR-001 | Error | Web | ClinIQ__Web__Login__Error__v1.jpg |
| SCR-004 | Default | Web | ClinIQ__Web__SlotSearch__Default__v1.jpg |
| SCR-004 | Empty | Web | ClinIQ__Web__SlotSearch__Empty__v1.jpg |
| SCR-007 | Default | Web | ClinIQ__Web__AIIntake__Default__v1.jpg |
| SCR-007 | Loading | Web | ClinIQ__Web__AIIntake__Loading__v1.jpg |
| SCR-012 | Default | Web | ClinIQ__Web__StaffDashboard__Default__v1.jpg |
| SCR-013 | Default | Web | ClinIQ__Web__SameDayQueue__Default__v1.jpg |
| SCR-015 | Default | Web | ClinIQ__Web__ConflictPanel__Default__v1.jpg |
| SCR-016 | Default | Web | ClinIQ__Web__CodingWorkspace__Default__v1.jpg |
| SCR-016 | Error | Web | ClinIQ__Web__CodingWorkspace__Degraded__v1.jpg |
| SCR-020 | Default | Web | ClinIQ__Web__SessionTimeout__Default__v1.jpg |

### Total Export Count

- **Screens**: 21
- **States per screen**: 4–5 average
- **Total JPGs (full export)**: ~98

---

## 14. UXR Coverage Validation

| UXR-ID | Mapped Screens | Coverage Status |
|---|---|---|
| UXR-001 | SCR-001, SCR-003, SCR-004, SCR-005, SCR-006, SCR-009 | ✓ Covered |
| UXR-002 | SCR-003–SCR-019 (role-scoped nav) | ✓ Covered |
| UXR-003 | SCR-011, SCR-012, SCR-015, SCR-016 | ✓ Covered |
| UXR-004 | SCR-007, SCR-008 | ✓ Covered |
| UXR-101 | SCR-013, SCR-014, SCR-015, SCR-016, SCR-017 | ✓ Covered |
| UXR-201 | All screens | ✓ Covered |
| UXR-202 | All P0 screens | ✓ Covered |
| UXR-203 | All screens (via design tokens) | ✓ Covered |
| UXR-204 | SCR-020 (Session Timeout Modal) | ✓ Covered |
| UXR-301 | All screens | ✓ Covered |
| UXR-302 | SCR-013, SCR-015 | ✓ Covered |
| UXR-401 | All screens (via design tokens) | ✓ Covered |
| UXR-402 | SCR-015, SCR-016, SCR-017 | ✓ Covered |
| UXR-403 | SCR-012, SCR-016, SCR-017 | ✓ Covered |
| UXR-501 | All screens with async calls | ✓ Covered |
| UXR-502 | All screens with modals/drawers | ✓ Covered |
| UXR-503 | SCR-006 | ✓ Covered |
| UXR-601 | All screens | ✓ Covered |
| UXR-602 | All screens with error states | ✓ Covered |
| UXR-603 | SCR-003, SCR-005, SCR-007, SCR-008, SCR-013 | ✓ Covered |

**Result**: 0 orphaned UXR requirements. All 20 UXR-XXX requirements map to at least one screen.
