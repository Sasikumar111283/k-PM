# Bug Fix Task — Confirmation Details Not Displaying Under My Appointments

## Bug Report Reference

- **Bug ID**: `bug_confirm_not_in_my_appointments` (no tracking ID provided)
- **Source**: User report — "I have booked the appointment but, the final confirmation details not displaying under the My Appointments tab."
- **Reported Against URL**: `http://localhost:5173/patient/appointments/confirm`
- **Wireframe Reference**: `wireframe-SCR-007-my-appointments.html`

---

## Bug Summary

### Issue Classification

- **Priority**: High
- **Severity**: Core booking flow broken — confirmed appointments silently absent from the appointments list
- **Affected Version**: Current HEAD (`app/src/pages/booking/BookingConfirmPage.tsx`)
- **Environment**: React 18 + TypeScript, browser localStorage persistence, React Router v6, Vite dev server

### Steps to Reproduce

1. Log in as a patient and navigate to **Book Appointment** (`/patient/appointments/slots`)
2. Select an available slot and proceed to the confirmation screen (`/patient/appointments/confirm`)
3. Observe the page renders "Appointment booked successfully." with appointment details
4. Click **Back to dashboard** or navigate directly to **My Appointments** (`/patient/appointments`)

**Expected**: The newly booked appointment appears as an upcoming appointment card (Confirmed badge, date block, type, provider, ref number, intake / reschedule / cancel actions) exactly as shown in `wireframe-SCR-007-my-appointments.html`.

**Actual**: My Appointments tab is empty — no appointment cards are displayed.

**Error Output**:

```text
No visible JS error. The page renders silently with an empty appointment list.
BookingContext.appointmentSummaries === [] throughout the session.
```

---

### Root Cause Analysis

**Immediate trigger**: The user arrives at `/patient/appointments/confirm` with `selectedSlot` set in `BookingContext`, sees the pre-emptive success UI ("Appointment booked successfully."), then navigates away without the booking ever having been submitted to the API.

**Underlying cause**: `BookingConfirmPage.tsx` declares `autoSubmittedSlotIdRef = useRef<string | null>(null)` (line 54) as an idempotency guard for auto-submission, but **no `useEffect` ever reads this ref or calls `handleSubmit()`** on page load. As a result:

- `confirmBooking()` (or `reschedulePatientAppointment()`) is **never called automatically**
- `upsertAppointmentSummary()` is **never called** for the happy path
- `BookingContext.appointmentSummaries` remains `[]`
- `MyAppointmentsPage` reads exclusively from `appointmentSummaries` — it has no server-side fetch to hydrate the list on mount

The only paths that call `handleSubmit` are:
| Call site | Condition |
|---|---|
| `handleDownloadConfirmation()` line 393 | Only when user clicks "Download PDF" with no `resolvedAppointmentId` |
| Retry button line 665 | Only when `errorMessage && !canDownloadConfirmation` |

Neither fires in the standard happy-path flow.

**Why it wasn't caught earlier**: The page renders a complete success UI (date, time, provider, insurance badge) using data from `selectedSlot` and `insuranceDraft` — both available in `BookingContext` before any API call. The UI _looks_ correct, so the missing API call is invisible until the user checks My Appointments.

- **File**: `app/src/pages/booking/BookingConfirmPage.tsx:54`
- **Component**: `BookingConfirmPage`
- **Function**: No function — a `useEffect` is entirely absent
- **Cause**: `autoSubmittedSlotIdRef` guard ref declared but never wired to an auto-submit effect

**Secondary issue** — no "View My Appointments" CTA on the confirmation page. The wireframe (`wireframe-SCR-007-my-appointments.html`) defines the My Appointments list as the canonical post-booking destination. After the primary fix lands, users still cannot navigate there from the confirm page without knowing the route — the current action row only provides "Complete health intake" and "Back to dashboard".

---

### Impact Assessment

- **Affected Features**: Appointment booking (new + reschedule), My Appointments list, health intake entry (relies on `appointmentSummaries` to resolve the next intake appointment)
- **User Impact**: 100% of patients who complete the booking flow — no appointment appears in their list after booking
- **Data Integrity Risk**: No — data is correct on the server; only the client-side cache (`appointmentSummaries` in localStorage) is never populated
- **Security Implications**: None

---

## Fix Overview

1. **Add the missing auto-submit `useEffect`** in `BookingConfirmPage.tsx` that fires `handleSubmit(true)` once per unique slot on mount, using `autoSubmittedSlotIdRef` as the idempotency guard so the API is not called twice if the component re-renders.
2. **Add a "View My Appointments" navigation link** to the confirmation action row, aligned with the SCR-007 wireframe destination.

---

## Fix Dependencies

- None — both changes are fully self-contained within `BookingConfirmPage.tsx`

---

## Impacted Components

### Frontend — React / TypeScript

| File | Action | Change |
|---|---|---|
| `app/src/pages/booking/BookingConfirmPage.tsx` | MODIFY | Add auto-submit `useEffect`; add "View My Appointments" `<Link>` |

No other files require changes.

---

## Expected Changes

| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `app/src/pages/booking/BookingConfirmPage.tsx` | Add `useEffect` (after the existing guard effects) to call `handleSubmit(true)` when `selectedSlot` is set and `autoSubmittedSlotIdRef.current !== selectedSlot.slotId`; add `<Link to="/patient/appointments">` in the action row |

---

## Implementation Plan

### Step 1 — Add the auto-submit `useEffect`

Insert the following effect **after** the existing `useEffect` that handles the `insuranceDraft.patientName` pre-fill (approximately line 145 in `BookingConfirmPage.tsx`):

```tsx
// Auto-submit the booking once per slot on mount to persist the confirmation
// and populate appointmentSummaries for My Appointments.
useEffect(() => {
  if (!selectedSlot || latestConfirmation?.slotId === selectedSlot.slotId) {
    return
  }

  if (autoSubmittedSlotIdRef.current === selectedSlot.slotId) {
    return
  }

  autoSubmittedSlotIdRef.current = selectedSlot.slotId
  void handleSubmit(true)
  // eslint-disable-next-line react-hooks/exhaustive-deps
}, [selectedSlot?.slotId])
```

**Guard logic explained**:

| Guard | Purpose |
|---|---|
| `!selectedSlot` | No slot selected — nothing to submit |
| `latestConfirmation?.slotId === selectedSlot.slotId` | This slot is already confirmed in persistent state — skip re-submit |
| `autoSubmittedSlotIdRef.current === selectedSlot.slotId` | Already triggered in this render lifecycle — prevent double-fire |

The dependency array intentionally contains only `selectedSlot?.slotId` (primitive). The `eslint-disable` comment is required because `handleSubmit` is a non-memoised `async function` inside the component; including it would create an infinite loop. This pattern matches the existing `autoSubmittedSlotIdRef` declaration intent.

### Step 2 — Add "View My Appointments" link to the action row

Locate the `booking-confirm-actions` div (end of the JSX, approximately line 785):

```tsx
<div className="booking-confirm-actions booking-confirm-actions-wide">
  <Link to="/patient/intake" className="slot-button-primary">
    Complete health intake
  </Link>
  <Link to="/patient/dashboard" className="slot-button-secondary">
    Back to dashboard
  </Link>
</div>
```

Change to:

```tsx
<div className="booking-confirm-actions booking-confirm-actions-wide">
  <Link to="/patient/intake" className="slot-button-primary">
    Complete health intake
  </Link>
  <Link to="/patient/appointments" className="slot-button-secondary">
    View My Appointments
  </Link>
  <Link to="/patient/dashboard" className="slot-button-secondary">
    Back to dashboard
  </Link>
</div>
```

This aligns the confirmation screen navigation with the SCR-007 wireframe, where the expected user journey post-booking is to verify the appointment card in the My Appointments list.

---

## Regression Prevention Strategy

- [ ] **Unit test — auto-submit fires on mount**: Render `BookingConfirmPage` with a mocked `selectedSlot` and no `latestConfirmation`; assert `confirmBooking` mock is called exactly once with the slot ID
- [ ] **Unit test — no double-submit**: Trigger two re-renders with the same `selectedSlot`; assert `confirmBooking` mock is called exactly once total
- [ ] **Unit test — skip submit if already confirmed**: Render with `latestConfirmation.slotId === selectedSlot.slotId`; assert `confirmBooking` mock is never called
- [ ] **Unit test — upsert persists to appointmentSummaries**: After successful `handleSubmit`, assert `appointmentSummaries` contains the new appointment item
- [ ] **Integration test — My Appointments shows new booking**: Complete the booking flow end-to-end; navigate to `/patient/appointments`; assert appointment card is visible with Confirmed badge

---

## Rollback Procedure

1. Revert the `useEffect` addition in `BookingConfirmPage.tsx` — the page reverts to showing the success UI without submitting
2. The `latestConfirmation` and `appointmentSummaries` in localStorage are unaffected by the revert
3. No database changes; no migration needed

---

## External References

- Wireframe: `d:/PropelIQ_CK_AB/.propel/context/wireframes/Hi-Fi/wireframe-SCR-007-my-appointments.html`
- Booking context: `app/src/context/BookingContext.tsx` — `upsertAppointmentSummary`, `setLatestConfirmation`
- My Appointments page: `app/src/pages/patient/MyAppointmentsPage.tsx` — reads `appointmentSummaries` from `BookingContext`
- React `useEffect` with refs: https://react.dev/learn/synchronizing-with-effects#how-to-handle-the-effect-firing-twice-in-development

---

## Build Commands

```powershell
# Type-check
cd app ; npx tsc --noEmit

# Run unit tests
cd app ; npx vitest run --reporter=verbose

# Dev server (verify live)
cd app ; npm run dev
```

---

## Implementation Validation Strategy

- [ ] Navigate to `/patient/appointments/confirm` — confirm `confirmBooking` API call fires in Network tab within 1 second of page load (no user action required)
- [ ] After API call succeeds, navigate to `/patient/appointments` — confirm appointment card appears with Confirmed badge, date block, type, and action buttons
- [ ] Reload the page at `/patient/appointments` — confirm appointment persists (localStorage serialisation works)
- [ ] Repeat booking flow for reschedule path — confirm rescheduled appointment appears and old appointment status is Cancelled
- [ ] Bug no longer reproducible
- [ ] All existing booking tests pass (`npx vitest run`)
- [ ] New regression tests pass

---

## Implementation Checklist

- [ ] Add auto-submit `useEffect` in `BookingConfirmPage.tsx` after the insurance draft pre-fill effect
- [ ] Verify `autoSubmittedSlotIdRef` guard prevents double-submission on re-render
- [ ] Verify `latestConfirmation?.slotId` guard prevents re-submission when the slot is already confirmed in persisted state
- [ ] Add `<Link to="/patient/appointments">View My Appointments</Link>` to the action row
- [ ] Run `npx tsc --noEmit` — zero errors
- [ ] Run `npx vitest run` — all existing tests green
- [ ] Write and run the three new regression unit tests listed above
- [ ] Manual browser verification: appointment appears in My Appointments immediately after visiting the confirm page
