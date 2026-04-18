# Navigation Map — ClinIQ

> **Cross-screen navigation index.** All FL-XXX prototype flow connections are wired as hyperlinks in the corresponding HTML wireframes.

---

## Navigation Overview

| Screen | Incoming From | Outgoing To | Flow(s) | Notes |
|---|---|---|---|---|
| SCR-001 Login | Direct URL, SCR-020 (sign out) | SCR-003 (patient), SCR-012 (staff), SCR-018 (admin), SCR-002 | FL-001, FL-002, FL-005, FL-006 | Role-based redirect after auth |
| SCR-002 Forgot Password | SCR-001 | SCR-001 (back) | — | Success: email sent message; back to login |
| SCR-003 Patient Home | SCR-001, SCR-006 (done), SCR-011 (done) | SCR-004, SCR-010, SCR-001 (logout) | FL-001, FL-002, FL-004 | Patient entry point after login |
| SCR-004 Slot Search | SCR-003 | SCR-005, SCR-003 (back) | FL-001, FL-002 | Empty state: "Join waitlist" CTA |
| SCR-005 Slot Selection | SCR-004 | SCR-007 (AI intake), SCR-008 (manual), SCR-004 (back) | FL-001, FL-002, FL-003 | Swap toggle → Swap modal (inline) |
| SCR-006 Confirmation | SCR-009 | SCR-003 | FL-001, FL-002 | Terminal — exit back to dashboard |
| SCR-007 AI Intake | SCR-005 | SCR-009, SCR-008 (switch), SCR-005 (back) | FL-001 | Mode switch preserves fields |
| SCR-008 Manual Intake | SCR-005, SCR-007 (switch) | SCR-009, SCR-007 (switch), SCR-005 (back) | FL-002 | Mode switch preserves fields |
| SCR-009 Intake Review | SCR-007, SCR-008 | SCR-006, SCR-007 (edit AI), SCR-008 (edit manual) | FL-001, FL-002 | Insurance pre-check banner inline |
| SCR-010 Document Upload | SCR-003 | SCR-011, SCR-003 (back) | FL-004 | Async extraction after submit |
| SCR-011 Upload Status | SCR-010 | SCR-003, SCR-014 (view patient docs) | FL-004 | Polling; retry on failure |
| SCR-012 Staff Dashboard | SCR-001 | SCR-013, SCR-014, SCR-015, SCR-016, SCR-001 (logout) | FL-005, FL-006 | Staff entry point |
| SCR-013 Same-Day Queue | SCR-012 | SCR-014, SCR-012 (back) | FL-005 | Walk-in drawer inline |
| SCR-014 Patient Profile 360 | SCR-012, SCR-013 | SCR-015 (conflicts tab), SCR-016 (coding tab), SCR-012 (back) | FL-005, FL-006 | 4-tab navigation |
| SCR-015 Conflict Review | SCR-012, SCR-014 | SCR-017, SCR-014 (back) | FL-006 | Critical alert modal inline |
| SCR-016 Coding Workspace | SCR-014, SCR-012 | SCR-014 (back) | FL-006 | Approval dialog inline; degraded mode banner |
| SCR-017 Conflict Detail | SCR-015 | SCR-015 (back after resolve), SCR-016 (proceed) | FL-006 | Confirm dialog inline |
| SCR-018 User Management | SCR-001 (admin) | SCR-019, SCR-001 (logout) | — | Admin entry point |
| SCR-019 Audit Log | SCR-018 | SCR-018 (back) | — | Read-only; export to CSV |
| SCR-020 Session Timeout | Any auth screen | Extend (stay), SCR-001 (sign out) | — | Overlay; no full navigation |
| SCR-021 Not Found | Any broken URL | SCR-003 (home), SCR-001 (login) | — | Dead-end; recovery CTAs |

---

## Prototype Flow Navigation Wiring

### FL-001 — Patient Books Appointment with AI Intake

```text
SCR-001 ──[Sign in]──────────────────────> SCR-003
SCR-003 ──[Book appointment]─────────────> SCR-004
SCR-004 ──[Select slot]──────────────────> SCR-005
SCR-005 ──[Proceed to intake (AI)]───────> SCR-007
SCR-007 ──[Continue to review]───────────> SCR-009
SCR-009 ──[Confirm booking]──────────────> SCR-006
SCR-006 ──[Back to dashboard]────────────> SCR-003
```

| Element | Action | Source Screen | Target Screen |
|---|---|---|---|
| `#sign-in-btn` | click | SCR-001 | SCR-003 |
| `#book-appointment-cta` | click | SCR-003 | SCR-004 |
| `.slot-card` (available) | click | SCR-004 | SCR-005 |
| `#proceed-intake-ai-btn` | click | SCR-005 | SCR-007 |
| `#continue-to-review-btn` | click | SCR-007 | SCR-009 |
| `#confirm-booking-btn` | click | SCR-009 | SCR-006 |
| `#back-to-dashboard-btn` | click | SCR-006 | SCR-003 |

---

### FL-002 — Patient Books Appointment with Manual Intake

```text
SCR-001 ──[Sign in]──────────────────────> SCR-003
SCR-003 ──[Book appointment]─────────────> SCR-004
SCR-004 ──[Select slot]──────────────────> SCR-005
SCR-005 ──[Proceed to intake (Manual)]───> SCR-008
SCR-008 ──[Next: review]─────────────────> SCR-009
SCR-009 ──[Confirm booking]──────────────> SCR-006
SCR-006 ──[Back to dashboard]────────────> SCR-003
```

| Element | Action | Source Screen | Target Screen |
|---|---|---|---|
| `#proceed-intake-manual-btn` | click | SCR-005 | SCR-008 |
| `#intake-next-btn` | click | SCR-008 | SCR-009 |
| `#confirm-booking-btn` | click | SCR-009 | SCR-006 |

---

### FL-003 — Preferred Slot Swap

```text
SCR-005 ──[Enable swap toggle]───────────> Swap Modal (inline SCR-005)
SCR-005 ──[Confirm swap preference]──────> SCR-009 (booking with preferredSlotId)
```

| Element | Action | Source Screen | Target Screen |
|---|---|---|---|
| `#swap-toggle` | toggle | SCR-005 | Swap modal (inline) |
| `#confirm-swap-btn` | click | SCR-005 modal | SCR-009 |

---

### FL-004 — Clinical Document Upload

```text
SCR-003 ──[Upload documents]─────────────> SCR-010
SCR-010 ──[Submit files]─────────────────> SCR-011
SCR-011 ──[Done]─────────────────────────> SCR-003
SCR-011 ──[View patient profile]─────────> SCR-014
```

| Element | Action | Source Screen | Target Screen |
|---|---|---|---|
| `#upload-docs-cta` | click | SCR-003 | SCR-010 |
| `#submit-upload-btn` | click | SCR-010 | SCR-011 |
| `#done-btn` | click | SCR-011 | SCR-003 |

---

### FL-005 — Staff Walk-In and Queue

```text
SCR-001 ──[Sign in (Staff)]──────────────> SCR-012
SCR-012 ──[View queue]───────────────────> SCR-013
SCR-013 ──[Register walk-in]─────────────> Walk-In Drawer (inline SCR-013)
SCR-013 ──[Click patient row]────────────> SCR-014
```

| Element | Action | Source Screen | Target Screen |
|---|---|---|---|
| `#sign-in-btn` (staff) | click | SCR-001 | SCR-012 |
| `#view-queue-btn` | click | SCR-012 | SCR-013 |
| `#register-walkin-btn` | click | SCR-013 | Walk-In Drawer |
| `.patient-row` | click | SCR-013 | SCR-014 |
| `#mark-arrived-btn` | click | SCR-013 row | SCR-013 (state update) |

---

### FL-006 — Staff Conflict Review and Coding Approval

```text
SCR-012 ──[Conflict alert badge]─────────> SCR-015
SCR-012 ──[Patient name link]────────────> SCR-014
SCR-014 ──[Conflicts tab]────────────────> SCR-015
SCR-015 ──[Click conflict]───────────────> SCR-017
SCR-017 ──[Resolve conflict]─────────────> SCR-015
SCR-014 ──[Coding tab]───────────────────> SCR-016
SCR-016 ──[Approve codes]────────────────> Approval Dialog (inline SCR-016)
```

| Element | Action | Source Screen | Target Screen |
|---|---|---|---|
| `.conflict-badge` | click | SCR-012 | SCR-015 |
| `.patient-link` | click | SCR-012 | SCR-014 |
| `#conflicts-tab` | click | SCR-014 | SCR-015 |
| `.conflict-card` | click | SCR-015 | SCR-017 |
| `#resolve-btn` | click | SCR-017 | SCR-015 |
| `#coding-tab` | click | SCR-014 | SCR-016 |
| `#approve-codes-btn` | click | SCR-016 | Approval Dialog |
| `#confirm-approval-btn` | click | SCR-016 dialog | SCR-016 (approved state) |

---

## Dead-End Screens

| Screen | Reason | Recovery Path |
|---|---|---|
| SCR-006 Booking Confirmation | Terminal confirmation — no further patient action | "Back to dashboard" → SCR-003 |
| SCR-021 Not Found | Invalid URL | "Return to dashboard" → SCR-003; "Sign in" → SCR-001 |

---

## Navigation Map per Screen

### SCR-001 (Login)

```html
<!-- Navigation Map
| Element        | Action | Target Screen          |
|----------------|--------|------------------------|
| #sign-in-btn   | click  | SCR-003 (patient home) |
| #staff-link    | click  | SCR-012 (staff dash)   |
| #forgot-pwd    | click  | SCR-002 (forgot pw)    |
-->
```

### SCR-003 (Patient Home)

```html
<!-- Navigation Map
| Element              | Action | Target Screen          |
|----------------------|--------|------------------------|
| #book-appointment    | click  | SCR-004 (slot search)  |
| #upload-docs-cta     | click  | SCR-010 (doc upload)   |
| #sign-out-link       | click  | SCR-001 (login)        |
-->
```

### SCR-005 (Slot Selection)

```html
<!-- Navigation Map
| Element                | Action | Target Screen           |
|------------------------|--------|-------------------------|
| #back-btn              | click  | SCR-004 (slot search)   |
| #proceed-ai-btn        | click  | SCR-007 (AI intake)     |
| #proceed-manual-btn    | click  | SCR-008 (manual intake) |
| #swap-toggle           | toggle | Swap modal (inline)     |
-->
```

### SCR-007 (AI Intake)

```html
<!-- Navigation Map
| Element              | Action | Target Screen            |
|----------------------|--------|--------------------------|
| #back-btn            | click  | SCR-005 (slot selection) |
| #switch-manual-btn   | click  | SCR-008 (manual intake)  |
| #continue-review-btn | click  | SCR-009 (intake review)  |
-->
```

### SCR-012 (Staff Dashboard)

```html
<!-- Navigation Map
| Element           | Action | Target Screen           |
|-------------------|--------|-------------------------|
| #view-queue-btn   | click  | SCR-013 (queue)         |
| .conflict-badge   | click  | SCR-015 (conflicts)     |
| .patient-link     | click  | SCR-014 (profile 360)   |
| #sign-out-link    | click  | SCR-001 (login)         |
-->
```

### SCR-014 (Patient Profile 360)

```html
<!-- Navigation Map
| Element           | Action | Target Screen            |
|-------------------|--------|--------------------------|
| #back-btn         | click  | SCR-012 (staff dash)     |
| #conflicts-tab    | click  | SCR-015 (conflicts)      |
| #coding-tab       | click  | SCR-016 (coding ws)      |
| #documents-tab    | click  | SCR-014 (docs subtab)    |
-->
```

---

## Wireframe Coverage vs. Screen Inventory

| Screen ID | Screen Name | Wireframe File | Status |
|---|---|---|---|
| SCR-001 | Login | [Hi-Fi/wireframe-SCR-001-login.html](Hi-Fi/wireframe-SCR-001-login.html) | ✓ Generated |
| SCR-002 | Forgot Password | [Hi-Fi/wireframe-SCR-002-forgot-password.html](Hi-Fi/wireframe-SCR-002-forgot-password.html) | ✓ Generated |
| SCR-003 | Patient Home | [Hi-Fi/wireframe-SCR-003-patient-home.html](Hi-Fi/wireframe-SCR-003-patient-home.html) | ✓ Generated |
| SCR-004 | Slot Search | [Hi-Fi/wireframe-SCR-004-slot-search.html](Hi-Fi/wireframe-SCR-004-slot-search.html) | ✓ Generated |
| SCR-005 | Slot Selection | [Hi-Fi/wireframe-SCR-005-slot-selection.html](Hi-Fi/wireframe-SCR-005-slot-selection.html) | ✓ Generated |
| SCR-006 | Booking Confirmation | [Hi-Fi/wireframe-SCR-006-booking-confirmation.html](Hi-Fi/wireframe-SCR-006-booking-confirmation.html) | ✓ Generated |
| SCR-007 | AI Intake | [Hi-Fi/wireframe-SCR-007-ai-intake.html](Hi-Fi/wireframe-SCR-007-ai-intake.html) | ✓ Generated |
| SCR-008 | Manual Intake | [Hi-Fi/wireframe-SCR-008-manual-intake.html](Hi-Fi/wireframe-SCR-008-manual-intake.html) | ✓ Generated |
| SCR-009 | Intake Review | [Hi-Fi/wireframe-SCR-009-intake-review.html](Hi-Fi/wireframe-SCR-009-intake-review.html) | ✓ Generated |
| SCR-010 | Document Upload | [Hi-Fi/wireframe-SCR-010-document-upload.html](Hi-Fi/wireframe-SCR-010-document-upload.html) | ✓ Generated |
| SCR-011 | Upload Status | [Hi-Fi/wireframe-SCR-011-upload-status.html](Hi-Fi/wireframe-SCR-011-upload-status.html) | ✓ Generated |
| SCR-012 | Staff Dashboard | [Hi-Fi/wireframe-SCR-012-staff-dashboard.html](Hi-Fi/wireframe-SCR-012-staff-dashboard.html) | ✓ Generated |
| SCR-013 | Same-Day Queue | [Hi-Fi/wireframe-SCR-013-same-day-queue.html](Hi-Fi/wireframe-SCR-013-same-day-queue.html) | ✓ Generated |
| SCR-014 | Patient Profile 360 | [Hi-Fi/wireframe-SCR-014-patient-profile-360.html](Hi-Fi/wireframe-SCR-014-patient-profile-360.html) | ✓ Generated |
| SCR-015 | Conflict Review | [Hi-Fi/wireframe-SCR-015-conflict-review.html](Hi-Fi/wireframe-SCR-015-conflict-review.html) | ✓ Generated |
| SCR-016 | Coding Workspace | [Hi-Fi/wireframe-SCR-016-coding-workspace.html](Hi-Fi/wireframe-SCR-016-coding-workspace.html) | ✓ Generated |
| SCR-017 | Conflict Detail | [Hi-Fi/wireframe-SCR-017-conflict-detail.html](Hi-Fi/wireframe-SCR-017-conflict-detail.html) | ✓ Generated |
| SCR-018 | User Management | [Hi-Fi/wireframe-SCR-018-user-management.html](Hi-Fi/wireframe-SCR-018-user-management.html) | ✓ Generated |
| SCR-019 | Audit Log | [Hi-Fi/wireframe-SCR-019-audit-log.html](Hi-Fi/wireframe-SCR-019-audit-log.html) | ✓ Generated |
| SCR-020 | Session Timeout | [Hi-Fi/wireframe-SCR-020-session-timeout.html](Hi-Fi/wireframe-SCR-020-session-timeout.html) | ✓ Generated |
| SCR-021 | Not Found | [Hi-Fi/wireframe-SCR-021-not-found.html](Hi-Fi/wireframe-SCR-021-not-found.html) | ✓ Generated |

**Coverage**: 21 / 21 screens — T1 Gate: ✓ PASS
