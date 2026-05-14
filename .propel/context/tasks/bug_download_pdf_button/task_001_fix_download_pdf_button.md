# Bug Fix Task - [BUG_DOWNLOAD_PDF_BUTTON]

## Bug Report Reference
- Bug ID: bug_download_pdf_button
- Source: User report in chat (Download PDF button disabled, button position mismatch, PDF expectation mismatch)

## Bug Summary

### Issue Classification
- Priority: High
- Severity: Core booking confirmation workflow degradation
- Affected Version: Current booking confirmation shell on /patient/appointments/confirm
- Environment: Web frontend (React + TypeScript, Vite)

### Steps to Reproduce
1. Book appointment and navigate to booking confirmation page.
2. Observe Download PDF button state and position.
3. Attempt to download confirmation PDF.
4. Expected: Button enabled, right-aligned above back-to-dashboard action, PDF downloads with confirmation details.
5. Actual: Button can be disabled unexpectedly and placement is left aligned.

Error Output:
```text
No runtime crash. Behavior issue caused by UI state guard and style alignment.
```

### Root Cause Analysis
- File: app/src/pages/booking/BookingConfirmPage.tsx
- Component: BookingConfirmPage
- Function: confirmation state derivation + download button render
- Cause: Download button disabled state depended on a strict confirmation object gate and UI state could diverge from displayed confirmation shell expectations.

### Impact Assessment
- Affected Features: Booking confirmation, PDF confirmation retrieval
- User Impact: Users cannot reliably download confirmation PDF after booking and see misaligned CTA
- Data Integrity Risk: No
- Security Implications: None identified

## Fix Overview
Use latest persisted booking confirmation as source of truth for PDF availability, keep Download PDF enabled in normal mode, and right-align the button above dashboard CTA to match expected confirmation layout.

Fix components:

| Fix Component | Type | Rationale |
|---------------|------|-----------|
| Confirmation state source correction | Code change | Prevent false disabled state caused by strict slot coupling |
| Download button state update | Code change | Keep button enabled for expected user flow |
| Download button placement style | CSS update | Match expected right-corner visual position |

## Fix Dependencies
- Existing confirmation API endpoint and document download path behavior
- Existing booking confirmation state persisted in booking context

## Impacted Components
### Frontend (React + CSS)
- app/src/pages/booking/BookingConfirmPage.tsx (updated)
- app/src/components/booking/slot-search.css (updated)

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/booking/BookingConfirmPage.tsx | Use latest confirmation state for PDF UI logic and enable Download PDF button in normal mode |
| MODIFY | app/src/components/booking/slot-search.css | Add right-aligned positioning class for Download PDF button |

## Implementation Plan
- Update confirmation reference logic to use latest confirmation snapshot.
- Remove strict disabled guard from Download PDF button (keep loading disable only).
- Add dedicated class for right alignment.
- Validate with focused diagnostics and runtime dev server verification.

## Regression Prevention Strategy
- [ ] Unit test for confirmation-state-dependent button enabled state
- [ ] Integration test for booking-confirmation PDF download click path
- [ ] Edge case test for delayed confirmation state hydration

## Rollback Procedure
1. Revert modified files to previous revision in BookingConfirmPage and slot-search CSS.
2. Validate original confirmation flow behavior and re-assess state guard strategy.

## External References
- SCR-006 wireframe: .propel/context/wireframes/Hi-Fi/wireframe-SCR-006-booking-confirmation.html

## Build Commands
- npm run dev --prefix app -- --host 0.0.0.0 --port 5174
- npm run build --prefix app

## Implementation Validation Strategy
- [ ] Bug no longer reproducible
- [ ] Download PDF button enabled in confirmation screen normal state
- [ ] Button appears right-aligned above Back to dashboard
- [ ] PDF downloads successfully when confirmation exists

## Implementation Checklist
- [x] Root cause identified and documented
- [x] UI logic fix applied
- [x] Styling fix applied
- [x] Focused diagnostics executed
- [ ] End-to-end user validation confirmed in browser
