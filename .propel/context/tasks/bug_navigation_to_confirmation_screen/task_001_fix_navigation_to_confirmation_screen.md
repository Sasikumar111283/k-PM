# Bug Fix Task - Wrong Page After Continue To Review

## Bug Report Reference
- Bug ID: bug_navigation_to_confirmation_screen
- Source: User report from prompt input
- Reported issue: Clicking Continue to Review opens `http://localhost:5173/patient/appointments/confirm`, but expected output should match SCR-006 wireframe confirmation screen.
- Wireframe reference: `file:///D:/PropelIQ_CK_AB/.propel/context/wireframes/Hi-Fi/wireframe-SCR-006-booking-confirmation.html`
- Mode: Delta update to existing task document

## Bug Summary

### Issue Classification
- Priority: High
- Severity: Major UX/flow mismatch
- Affected Version: Current local frontend dev branch
- Environment: Windows, localhost frontend route flow

### Steps to Reproduce
1. Sign in and navigate to `http://localhost:5173/patient/appointments/slots`.
2. Fill mandatory fields and click Continue to Review.
3. **Expected**: SCR-006 style booking confirmation page ("Appointment booked successfully", summary card, intake/dashboard actions).
4. **Actual**: Route opens `http://localhost:5173/patient/appointments/confirm`, rendering a review-and-confirm workflow page instead of SCR-006 confirmation outcome.

**Error Output**:
```text
No runtime crash on transition; behavior mismatch is functional/UX-level.
```

### Root Cause Analysis
- **File**: `app/src/pages/booking/SlotSearchPage.tsx:585`
- **Component**: Booking step navigation
- **Function**: Continue button `onClick` handler
- **Cause**: Continue action hard-routes to `/patient/appointments/confirm` and passes review state; this route currently hosts a review-and-confirm screen, not SCR-006 final confirmation content.

- **File**: `app/src/pages/booking/BookingConfirmPage.tsx:511`
- **Component**: Booking confirmation page
- **Function**: Main page render section
- **Cause**: The page heading/content is "Review and confirm booking" (step workflow), which does not match SCR-006 final confirmation wireframe semantics.

- **File**: `app/src/router/AppRouter.tsx:210`
- **Component**: Route mapping
- **Function**: Patient appointments route config
- **Cause**: `/patient/appointments/confirm` is mapped to `BookingConfirmPage`, combining review and confirmation concerns into one route/state.

### Impact Assessment
- **Affected Features**: Booking progression from slot selection to confirmation
- **User Impact**: Users perceive wrong page after Continue and cannot align workflow with expected SCR-006 confirmation experience
- **Data Integrity Risk**: No direct data corruption risk identified
- **Security Implications**: None identified

## Fix Overview
Split review and final confirmation concerns so Continue lands on a SCR-006-compliant confirmation experience. Keep route semantics and state handoff deterministic and testable.

Planned fix components:
- Route separation for review vs final confirmation to remove page-role ambiguity.
- Continue-button target update so SCR-005 always lands on SCR-006-aligned destination.
- SCR-006 confirmation UI parity update for content/structure alignment.
- Flow regression checks to prevent wrong-target navigation recurrence.

## Fix Dependencies
- Existing booking context state (`selectedSlot`, insurance snapshot)
- Router state/URL handoff contract between step pages

## Impacted Components
### Frontend (React + Router)
- `app/src/pages/booking/SlotSearchPage.tsx` (update transition target)
- `app/src/pages/booking/BookingConfirmPage.tsx` (review vs confirmation responsibility)
- `app/src/router/AppRouter.tsx` (introduce/adjust route mapping)
- `app/src/components/booking/slot-search.css` (if SCR-006 styles need parity updates)
- `tools/frontend/run-booking-shell-audit.mjs` (extend with confirmation-route assertions)

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/booking/SlotSearchPage.tsx | Change Continue navigation to target SCR-006-aligned route/state |
| MODIFY | app/src/pages/booking/BookingConfirmPage.tsx | Ensure page role is either pure review or pure final confirmation, not mixed |
| MODIFY | app/src/router/AppRouter.tsx | Add explicit route separation for review and final confirmation if needed |
| MODIFY | tools/frontend/run-booking-shell-audit.mjs | Add assertion for expected destination route and confirmation heading/content |

## Implementation Plan
1. Define route contract:
   - `/patient/appointments/review` for review/submit OR
   - `/patient/appointments/confirm` for final SCR-006 success screen.
2. Update SCR-005 Continue handler to navigate to the route that must match SCR-006 expectation.
3. Refactor `BookingConfirmPage`:
   - If used as final screen, render SCR-006 outcome state at entry.
   - If used as review, move success screen to dedicated page component.
4. Align titles and key content with wireframe:
   - Success banner, booking reference, summary fields, reminder, CTA buttons.
5. Extend automated checks to validate post-Continue destination and expected screen identity.
6. Validate with live click-through and frontend quality audit.

## Regression Prevention Strategy
- [ ] Unit test for route transition state mapping from slot page
- [ ] Integration test for Continue to Review -> expected confirmation destination
- [ ] Edge case test for missing slot/state payload fallback behavior

## Rollback Procedure
1. Revert route and page-role split commits.
2. Restore previous route mapping in `AppRouter`.
3. Re-run frontend build and audit to confirm baseline behavior restored.

## External References
- React Router docs (Context7 `/remix-run/react-router`): route state and `navigate(..., { replace })` usage in multi-step flows.
- SCR-006 wireframe: `file:///D:/PropelIQ_CK_AB/.propel/context/wireframes/Hi-Fi/wireframe-SCR-006-booking-confirmation.html`

## Build Commands
- `C:\Progra~1\nodejs\npm.cmd --prefix d:\PropelIQ_CK_AB\app run build`
- `C:\Progra~1\nodejs\npm.cmd --prefix d:\PropelIQ_CK_AB\app run frontend:booking-shell-audit`

## Implementation Validation Strategy
- [x] Continue click from SCR-005 lands on the intended SCR-006-equivalent page
- [x] Confirmation screen heading/content matches wireframe intent
- [x] No forced redirect to unrelated review state
- [x] Existing booking shell tests remain green

## Implementation Checklist
- [x] Route contract finalized (review vs final confirmation)
- [x] Continue button target updated
- [x] Confirmation page content aligned with SCR-006
- [x] Automated tests/audit updated for destination + screen parity
- [x] Manual localhost validation completed
