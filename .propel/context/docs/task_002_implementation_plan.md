# Task 002 Implementation Plan — Systematic Accessibility Fixes

**Status**: Planning Phase  
**Objective**: Zero WCAG 2.2 AA critical violations across all 23 screens  
**Target Completion**: All screens SCR-001–SCR-023

---

## Phase 1: Common Fixes (All Screens)

These fixes apply to most or all screens and should be implemented first to maximize impact.

### 1.1 Add `<main>` Landmark to All Pages

**Impact**: Fixes landmark structure violations (WCAG 2.4.1)  
**Scope**: All 23 pages  
**Effort**: Low (1-2 lines per page)

**Pattern**:
```tsx
// BEFORE
<section className="role-dashboard" aria-labelledby="title">
  <h1 id="title">Page Title</h1>
  {/* content */}
</section>

// AFTER
<main>
  <section className="role-dashboard" aria-labelledby="title">
    <h1 id="title">Page Title</h1>
    {/* content */}
  </section>
</main>
```

**Files to Update** (Priority Order):

**Public Auth Screens**:
- [ ] [app/src/pages/auth/RegisterPage.tsx](app/src/pages/auth/RegisterPage.tsx) — Wrap RegistrationForm in `<main>`
- [ ] [app/src/pages/auth/VerificationPendingPage.tsx](app/src/pages/auth/VerificationPendingPage.tsx) — Wrap auth-panel section in `<main>`
- [ ] [app/src/pages/auth/LoginPage.tsx](app/src/pages/auth/LoginPage.tsx) — Already has `<main class="public-page">`; verify it's semantic

**Patient Screens**:
- [ ] [app/src/pages/dashboard/PatientDashboardPage.tsx](app/src/pages/dashboard/PatientDashboardPage.tsx) — Wrap section in `<main>`
- [ ] [app/src/pages/booking/SlotSearchPage.tsx](app/src/pages/booking/SlotSearchPage.tsx) — Wrap slot-search-page section in `<main>`
- [ ] [app/src/pages/booking/BookingConfirmPage.tsx](app/src/pages/booking/BookingConfirmPage.tsx) — Add `<main>`
- [ ] [app/src/pages/booking/WaitlistStatusPage.tsx](app/src/pages/booking/WaitlistStatusPage.tsx) — Add `<main>`
- [ ] [app/src/pages/patient/MyAppointmentsPage.tsx](app/src/pages/patient/MyAppointmentsPage.tsx) — Add `<main>`
- [ ] [app/src/pages/intake/AiConversationalIntakePage.tsx](app/src/pages/intake/AiConversationalIntakePage.tsx) — Add `<main>`
- [ ] [app/src/pages/intake/ManualIntakePage.tsx](app/src/pages/intake/ManualIntakePage.tsx) — Add `<main>`
- [ ] [app/src/pages/documents/DocumentUploadPage.tsx](app/src/pages/documents/DocumentUploadPage.tsx) — Add `<main>`
- [ ] [app/src/pages/profile/ProfilePage.tsx](app/src/pages/profile/ProfilePage.tsx) — Add `<main>`

**Staff Screens**:
- [ ] [app/src/pages/staff/StaffDashboardPage.tsx](app/src/pages/staff/StaffDashboardPage.tsx) — Wrap section in `<main>`
- [ ] [app/src/pages/staff/SameDayQueuePage.tsx](app/src/pages/staff/SameDayQueuePage.tsx) — Add `<main>`
- [ ] [app/src/pages/staff/AppointmentDetailPage.tsx](app/src/pages/staff/AppointmentDetailPage.tsx) — Add `<main>`
- [ ] [app/src/pages/staff/WalkInBookingPage.tsx](app/src/pages/staff/WalkInBookingPage.tsx) — Add `<main>`
- [ ] [app/src/pages/staff/Patient360Page.tsx](app/src/pages/staff/Patient360Page.tsx) — Add `<main>`
- [ ] [app/src/pages/staff/CodeVerificationPage.tsx](app/src/pages/staff/CodeVerificationPage.tsx) — Add `<main>`

**Admin Screens**:
- [ ] [app/src/pages/admin/AdminDashboardPage.tsx](app/src/pages/admin/AdminDashboardPage.tsx) — Add `<main>`
- [ ] [app/src/pages/admin/UserAccountPage.tsx](app/src/pages/admin/UserAccountPage.tsx) — Add `<main>`
- [ ] [app/src/pages/admin/ReminderConfigurationPage.tsx](app/src/pages/admin/ReminderConfigurationPage.tsx) — Add `<main>`
- [ ] [app/src/pages/admin/AiAgreementReportPage.tsx](app/src/pages/admin/AiAgreementReportPage.tsx) — Add `<main>` or use existing main element
- [ ] [app/src/features/admin/audit-log/AuditLogPage.tsx](app/src/features/admin/audit-log/AuditLogPage.tsx) — Add `<main>`

---

### 1.2 Import Accessibility CSS on All Pages

**Impact**: Ensures focus ring (#1E3A5F, 13.8:1 contrast) available across all pages  
**Scope**: All 23 pages  
**Effort**: Low (1 line per page)

**Pattern**:
```tsx
// Add at top of page file (near other CSS imports)
import '../../styles/accessibility.css'
```

**Files to Update**: Add to all 23 page files listed above

---

### 1.3 Verify All Error Messages Have role="alert" and aria-describedby

**Impact**: Screen readers announce errors immediately  
**Scope**: All forms (13 pages with forms)  
**Effort**: Medium (review + update)

**Pattern**:
```tsx
{error && (
  <p id={errorId} className="error-class" role="alert">
    {error}
  </p>
)}

// Input references error
<input
  id="email-field"
  aria-invalid={Boolean(error)}
  aria-describedby={error ? errorId : undefined}
/>
```

**Form Pages**:
- [ ] RegisterPage (RegistrationForm) — Audit error handling
- [ ] LoginPage — Audit error banners
- [ ] SlotSearchPage (SlotSearchForm) — Audit error messages
- [ ] BookingConfirmPage — Audit insurance form errors
- [ ] MyAppointmentsPage — Audit modals
- [ ] ManualIntakePage (ManualIntakeForm) — Audit field errors
- [ ] WalkInBookingPage (WalkInBookingForm) — Audit field errors
- [ ] AppointmentDetailPage — Audit button states
- [ ] UserAccountPage (UserLifecycleForm) — Audit field errors
- [ ] ReminderConfigurationPage (ReminderTemplateEditor) — Audit form errors
- [ ] DocumentUploadPage — Audit upload errors
- [ ] ProfilePage (ProfileEditForm) — Audit field errors

---

## Phase 2: Screen-by-Screen Fixes (23 Screens)

After Phase 1 is complete, proceed with screen-specific fixes.

### Group A: Public Auth Screens (Priority: P0)

#### SCR-001: Registration
**Current Issues**:
- [ ] RegistrationForm lacks proper fieldset/legend for grouped fields
- [ ] Verify aria-describedby on all validation errors
- [ ] Check password requirements hint accessibility

**Fixes**:
1. Ensure all form fields have labels with htmlFor
2. Add aria-describedby to all inputs with error messages
3. Verify password hint is linked via aria-describedby
4. Check field required indicators (*) are announced properly

**Test Checklist**:
- Tab through all fields → confirm Tab order is logical
- Enter invalid email → confirm error announced
- Check NVDA announcement of required fields

---

#### SCR-002: Email Verification Pending
**Current Issues**:
- [ ] Verify role="status" and aria-live working
- [ ] Check links are descriptive (avoid "Click here")

**Fixes**:
1. Ensure status messages use role="status" aria-live="polite"
2. Verify link text is descriptive

**Test Checklist**:
- Check that status messages are announced
- Verify link text is descriptive

---

#### SCR-003: Login
**Current Issues**:
- [ ] Verify error banner accessibility
- [ ] Check "Account locked" message is announced

**Fixes**:
1. Ensure error and info banners use role="alert" (for errors) and role="status" (for info)
2. Verify all banners have aria-live="assertive" or "polite"

**Test Checklist**:
- Tab through login form
- Verify locked account message is announced
- Check Tab order is logical

---

### Group B: Patient Booking Screens (Priority: P0)

#### SCR-004: Patient Dashboard
**Current Issues**:
- [ ] Verify all links are descriptive
- [ ] Check status announcements work

**Fixes**:
1. Review all CTA links and ensure text is descriptive
2. Verify role="status" aria-live="polite" on sync indicator
3. Check "Resume" link text is clear

**Test Checklist**:
- Tab to all links and verify they're descriptive
- Check sync status is announced

---

#### SCR-005: Slot Search & Selection
**Current Issues**:
- [ ] SlotResultsGrid may need button role or proper semantics
- [ ] Verify slot selection is keyboard accessible

**Fixes**:
1. Audit SlotResultsGrid for proper button/link semantics on slots
2. Ensure all slots are keyboard-selectable (Tab or arrow keys)
3. Verify slot selection is announced

**Test Checklist**:
- Fill in search form and Tab through results
- Verify focus is visible on each result
- Check result selection is announced

---

#### SCR-006: Booking Confirmation
**Current Issues**:
- [ ] InsurancePreCheckPanel form fields need labels
- [ ] Verify aria-describedby on all validation errors

**Fixes**:
1. Ensure all insurance form fields have proper labels
2. Add aria-describedby to error states
3. Verify button disabled states are announced

**Test Checklist**:
- Tab through insurance form
- Verify all fields have labels
- Check error messages are announced

---

#### SCR-007: My Appointments
**Current Issues**:
- [ ] Tab list semantics may need fixing (role="tablist", role="tab", aria-selected)
- [ ] Appointment status badges may use color-only
- [ ] CancelAppointmentConfirmModal may need FocusScope check

**Fixes**:
1. Audit tab list structure and add missing ARIA
2. Verify AppointmentStatusBadge uses color + icon + text
3. Ensure CancelAppointmentConfirmModal has FocusScope wrapper
4. Verify modal aria-labelledby and aria-describedby

**Test Checklist**:
- Tab through tabs and verify arrow key navigation works
- Check appointment status badges (color + text)
- Open cancel modal and verify focus trap works

---

#### SCR-012: Waitlist Status
**Current Issues**:
- [ ] WaitlistEntryCard may need role="listitem"
- [ ] RemoveWaitlistConfirmModal may need FocusScope check
- [ ] Verify empty state is announced

**Fixes**:
1. Ensure waitlist entries have proper list semantics
2. Verify RemoveWaitlistConfirmModal has FocusScope wrapper
3. Check empty state is announced as role="status"

**Test Checklist**:
- Verify list structure (role="list", role="listitem")
- Open remove modal and check focus trap
- Check empty state announcement

---

### Group C: Patient Intake Screens (Priority: P0)

#### SCR-008: AI Conversational Intake
**Current Issues**:
- [ ] AiChatThread may need role="log" for message history
- [ ] Verify send button is keyboard accessible
- [ ] ConfirmedItemCard may need proper semantics

**Fixes**:
1. Audit chat message structure (may need role="log" or role="region")
2. Ensure textarea has label and proper aria-describedby
3. Verify send button is keyboard accessible (Enter key)
4. Audit ConfirmedItemCard semantics

**Test Checklist**:
- Type message and verify Tab + Enter sends
- Check new messages are announced
- Verify confirmed items are announced properly

---

#### SCR-009: Manual Intake Form
**Current Issues**:
- [ ] Verify all textareas have labels
- [ ] Check error messages are announced
- [ ] IntakeValidationSummary needs role="alert"

**Fixes**:
1. Ensure all form fields have proper labels
2. Add aria-describedby to all validation errors
3. Verify IntakeValidationSummary has role="alert" and aria-live="assertive"

**Test Checklist**:
- Tab through all fields
- Submit without filling required fields
- Verify validation summary is announced

---

### Group D: Patient Content Screens

#### SCR-010: Document Upload
**Current Issues**:
- [ ] DocumentUploadZone needs proper drop zone semantics
- [ ] Progress indicators need aria-valuenow/min/max
- [ ] UploadQueueList may need role="list"

**Fixes**:
1. Audit drop zone labeling (may need aria-label describing usage)
2. Add ARIA to progress bars
3. Ensure upload queue has list semantics
4. Verify error messages are announced

**Test Checklist**:
- Tab to upload zone
- Check file list structure
- Verify progress indicators are announced

---

#### SCR-011: My Profile
**Current Issues**:
- [ ] Verify all form fields have labels
- [ ] Check error messages are announced
- [ ] Toast notifications need proper role/aria-live

**Fixes**:
1. Audit ProfileEditForm labels
2. Add aria-describedby to validation errors
3. Verify ToastHost has role="region" aria-live="polite"

**Test Checklist**:
- Tab through all fields
- Submit invalid data
- Verify toasts are announced

---

### Group E: Staff Dashboard & Management (Priority: P0)

#### SCR-013: Staff Dashboard
**Current Issues**:
- [ ] Filter chip buttons should have aria-pressed
- [ ] RiskLevelBadge already has good semantics ✅
- [ ] Appointment list may need role="list"

**Fixes**:
1. Verify filter chips have aria-pressed (should already be there)
2. Ensure appointment items have proper structure
3. Check error banner is announced

**Test Checklist**:
- Tab through filter buttons
- Check aria-pressed is announced
- Verify appointments are in a list

---

#### SCR-014: Walk-In Booking
**Current Issues**:
- [ ] WalkInBookingForm needs fieldset/legend for patient match mode
- [ ] WalkInPatientMatchPicker may need proper list semantics
- [ ] Account creation checkbox group needs fieldset/legend

**Fixes**:
1. Add fieldset/legend for link mode radio buttons
2. Ensure patient picker results have list semantics
3. Add fieldset/legend for account creation options
4. Verify all inputs have labels

**Test Checklist**:
- Tab through form
- Search for patient and verify results are announced
- Check all fields have labels

---

#### SCR-015: Same-Day Queue
**Current Issues**:
- [ ] KeyboardReorderListbox needs proper ARIA (role="listbox" or role="list")
- [ ] Reorder direction (up/down) should be keyboard accessible
- [ ] QueueRemoveConfirmModal should have FocusScope (needs verification)

**Fixes**:
1. Audit KeyboardReorderListbox for proper listbox/list semantics
2. Ensure up/down arrow keys work for reordering
3. Verify QueueRemoveConfirmModal has FocusScope wrapper
4. Check AppointmentStatusBadge pattern (color + text + icon)

**Test Checklist**:
- Tab through queue items
- Use arrow keys to reorder
- Open remove modal and check focus trap
- Verify status badges use color + text

---

#### SCR-016: Appointment Detail
**Current Issues**:
- [ ] Appointment details may need table or description list semantics
- [ ] Status, insurance, and risk badges need verification
- [ ] LateArrivalNoteModal may need FocusScope check

**Fixes**:
1. Structure appointment details properly (table or dl/dt/dd)
2. Verify all badges use color + icon + text
3. Ensure LateArrivalNoteModal has FocusScope wrapper
4. Check modal aria-labelledby and aria-describedby

**Test Checklist**:
- Verify appointment details structure
- Check all badges (status, insurance, risk)
- Open confirm modal and check focus trap

---

#### SCR-017: Patient 360°
**Current Issues**:
- [ ] Tab list semantics may need fixing
- [ ] DataPointCard structure and link semantics need audit
- [ ] ConflictAlertBanner needs role="alert"
- [ ] Expandable panels need aria-expanded and aria-controls

**Fixes**:
1. Fix tab list ARIA (role="tablist", role="tab", aria-selected)
2. Ensure data point links are descriptive
3. Verify ConflictAlertBanner has role="alert"
4. Add aria-expanded and aria-controls to expandable sections
5. Check source expansion keyboard accessibility

**Test Checklist**:
- Tab through tabs and use arrow keys
- Check expandable panels work with keyboard
- Verify conflict alerts are announced

---

#### SCR-018: Code Verification (Trust-First)
**Current Issues**:
- [ ] TrustFirstCodeSuggestionCard structure needs audit
- [ ] AI confidence indicator needs to be color + text + icon (AC-3)
- [ ] SubstituteCodeInput needs label and error handling
- [ ] Agreement rate percentage needs text (not color-only)

**Fixes**:
1. Audit card structure and ensure proper semantics
2. Verify confidence indicator is color + icon + text (never color-only)
3. Add label to substitute code input
4. Add aria-describedby for input errors
5. Ensure agreement rate has text label (not percentage color alone)

**Test Checklist**:
- Tab through cards and inputs
- Check confidence indicators
- Verify substitute code input is labelled
- Check agreement rate display

---

### Group F: Admin Management Screens

#### SCR-019: Admin Dashboard
**Current Issues**:
- [ ] User list may need role="list"
- [ ] UserSearchPanel input needs label verification
- [ ] Action links need descriptive text

**Fixes**:
1. Ensure user list has proper list semantics
2. Verify search input has label
3. Check "Create User", "Edit", "Resend" links are descriptive

**Test Checklist**:
- Tab through search form
- Verify search input has label
- Check action link text is descriptive

---

#### SCR-020: User Account
**Current Issues**:
- [ ] UserLifecycleForm needs verification
- [ ] DeactivateUserModal needs FocusScope check
- [ ] Disabled fields (edit mode) need proper announcement

**Fixes**:
1. Audit UserLifecycleForm labels and error handling
2. Verify DeactivateUserModal has FocusScope wrapper
3. Ensure disabled identity fields are announced as disabled
4. Check modal aria-labelledby and aria-describedby

**Test Checklist**:
- Tab through form fields
- Verify disabled fields are announced
- Open deactivate modal and check focus trap

---

#### SCR-021: Reminder Configuration
**Current Issues**:
- [ ] ReminderConfigTable may need proper table header scope
- [ ] ReminderTemplateEditor form fields need label verification
- [ ] Token insertion UI needs accessibility audit

**Fixes**:
1. Audit table headers (scope="col" and scope="row")
2. Verify form fields have labels
3. Check token insertion buttons are keyboard accessible

**Test Checklist**:
- Tab through table controls
- Verify table headers are announced
- Check form field labels

---

#### SCR-022: Audit Log Viewer
**Current Issues**:
- [ ] AuditLogFilterBar form needs label verification
- [ ] AuditLogTable needs proper table semantics
- [ ] Pagination buttons need aria-label
- [ ] Sorting headers need aria-sort

**Fixes**:
1. Verify filter form fields have labels
2. Audit table headers (scope="col", aria-sort)
3. Add aria-label to pagination buttons
4. Verify column sort indicators are announced

**Test Checklist**:
- Tab through filters
- Check table headers
- Verify pagination buttons
- Test sorting indicators

---

#### SCR-023: AI Agreement Rate Report
**Current Issues**:
- [ ] Agreement percentage needs text (not color-only)
- [ ] Confidence bars need ARIA (aria-valuenow/min/max)
- [ ] Severity indicators need color + text + icon
- [ ] Data tables need proper header scope

**Fixes**:
1. Ensure agreement rates have text labels (percentage + text)
2. Add ARIA attributes to confidence bars
3. Verify severity indicators use color + icon + text
4. Audit table headers (scope="col", aria-sort if sortable)

**Test Checklist**:
- Check agreement rate display
- Verify confidence bars are announced
- Verify severity indicators
- Check table headers

---

## Phase 3: Modal Focus Trap Verification

**Modals to Verify/Update**:
- [ ] SessionTimeoutModal (✅ Already has FocusScope)
- [ ] QueueRemoveConfirmModal (✅ Already has FocusScope)
- [ ] DeactivateUserModal (✅ Already has FocusScope)
- [ ] CancelAppointmentConfirmModal — Needs verification
- [ ] RemoveWaitlistConfirmModal — Needs verification
- [ ] LateArrivalNoteModal — Needs verification
- [ ] WaitlistEnrollModal — Needs verification

**Pattern for Modal with FocusScope**:
```tsx
import FocusScope from '../accessibility/FocusScope'

function MyModal({ open, onClose }: Props) {
  const submitButtonRef = useRef<HTMLButtonElement>(null)
  
  if (!open) return null
  
  return (
    <div className="modal-overlay" role="presentation" onClick={onClose}>
      <FocusScope
        initialFocus={submitButtonRef}
        onEscape={onClose}
      >
        <section
          role="dialog"
          aria-modal="true"
          aria-labelledby="modal-title"
          aria-describedby="modal-description"
          className="modal"
          onClick={(e) => e.stopPropagation()}
        >
          <h2 id="modal-title">Title</h2>
          <p id="modal-description">Description</p>
          <button ref={submitButtonRef} type="button">Submit</button>
          <button type="button" onClick={onClose}>Cancel</button>
        </section>
      </FocusScope>
    </div>
  )
}
```

---

## Phase 4: Testing & Validation

### 4.1 Keyboard Traversal Test
For each screen:
- [ ] Tab through all interactive elements
- [ ] Verify focus is visible (should show #1E3A5F outline)
- [ ] Verify Tab order is logical (left-to-right, top-to-bottom)
- [ ] Verify Shift+Tab works (backward navigation)
- [ ] For modals: verify Escape key closes and focus returns
- [ ] For custom widgets (tabs, listbox): verify arrow keys work

### 4.2 Screen Reader Test (NVDA on Windows)
For each screen:
- [ ] All headings are announced correctly
- [ ] Page title is announced
- [ ] Form labels are announced with inputs
- [ ] Error messages are announced as alerts
- [ ] Status changes are announced (role="status" aria-live)
- [ ] Modal opening/closing is announced
- [ ] Modal focus trap works (Tab doesn't escape)
- [ ] Buttons are announced with their state (disabled, aria-pressed, etc.)

### 4.3 Automated Scan (axe DevTools)
For each screen:
- [ ] Run axe DevTools scan
- [ ] Record critical violations
- [ ] Record warnings
- [ ] Document any custom widgets that need manual testing

---

## Success Criteria

✅ **Phase Complete When**:
1. All 23 screens have `<main>` landmark
2. All 23 screens have accessibility.css imported
3. All forms have proper labels and aria-describedby on errors
4. All modals have FocusScope wrapper
5. All screens pass axe DevTools scan (zero critical violations)
6. All screens support keyboard navigation (Tab, Shift+Tab, Escape)
7. NVDA screen reader announces all content correctly
8. Focus is visible and contrasts 3:1 minimum on all focusable elements
9. No color-only status/badge indicators
10. All task checklist items marked ✅

---

## Remediation Checklist (Edit as you progress)

- [ ] Phase 1.1: Add `<main>` landmarks (all 23 pages)
- [ ] Phase 1.2: Import accessibility.css (all 23 pages)
- [ ] Phase 1.3: Verify error message ARIA (all forms)
- [ ] Phase 2A: Fix SCR-001, SCR-002, SCR-003 (Auth)
- [ ] Phase 2B: Fix SCR-004, SCR-005, SCR-006, SCR-007, SCR-012 (Patient Booking)
- [ ] Phase 2C: Fix SCR-008, SCR-009 (Patient Intake)
- [ ] Phase 2D: Fix SCR-010, SCR-011 (Patient Content)
- [ ] Phase 2E: Fix SCR-013–SCR-018 (Staff)
- [ ] Phase 2F: Fix SCR-019–SCR-023 (Admin)
- [ ] Phase 3: Verify/update all modals
- [ ] Phase 4: Keyboard & screen reader testing
- [ ] Documentation & task file update

---

**Next Action**: Begin Phase 1.1 — Add `<main>` landmarks to all 23 pages

