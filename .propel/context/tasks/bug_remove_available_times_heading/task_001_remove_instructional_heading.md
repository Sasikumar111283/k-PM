# Bug Fix Task - Remove Instructional Heading Text From Booking Results Area

## Bug Report Reference
- Bug ID: bug_remove_available_times_heading
- User Report: "Available appointment times - Run a search to view open times for your selected appointment type and date range. These text not to display in book an appointment page."
- Source: Figma wireframe SCR-005 slot-search
- Priority: High (visual/UX consistency)

## Triage Summary

### Issue Classification
- Priority: High
- Severity: UX inconsistency (non-functional)
- Environment: Booking page `/patient/appointments/slots`
- Compliance: Wireframe mismatch

### Reproduction Steps
1. Open booking page `/patient/appointments/slots`
2. Observe results panel on right side
3. Expected: No instructional heading text (per Figma wireframe)
4. Actual: "Available appointment times" and "Run a search to view open times..." displayed

### Root Cause Analysis
- **Immediate Trigger**: SlotSearchPage renders placeholder heading + subtitle when no search results yet
- **Underlying Cause**: Instructional text was added for UX guidance but conflicts with final Figma design
- **Why Not Caught Earlier**: Audit originally validated presence of heading; now validates absence per wireframe

### Impact Assessment
- Affected Feature: Booking flow visual presentation
- User Impact: Minor - visual clutter only, no functional impact
- Data/Security Impact: None
- Wireframe Compliance: Currently non-compliant

## Fix Components
| Fix Component | Type | Rationale |
|---|---|---|
| Remove slot-results-header div from SlotSearchPage | Code change | Remove instructional text; keep calendar display |
| Update audit to validate absence of heading | Test change | Reflect new wireframe requirements |
| Maintain calendar and slots visibility | Code preservation | Ensure calendar still displays without heading |

## Expected File Changes
- `app/src/pages/booking/SlotSearchPage.tsx`
  - Remove `<div className="slot-results-header">` with h2 and p elements
  - Keep calendar outlet and legend intact
- `tools/frontend/run-booking-shell-audit.mjs`
  - Remove check for "Available appointment times" heading
  - Reduce total checks from 22 to 21
  - Keep all other checks unchanged

## Validation Evidence
- Frontend build: ✅ Passed
- Booking shell audit: ✅ 21/21 checks pass (0 failures)
- Wireframe compliance: ✅ Matches SCR-005 design (calendar visible, no instructional text)

## Testing Scenarios
| Scenario | Expected | Actual | Status |
|---|---|---|---|
| Page load, no search yet | Calendar visible, no heading | Calendar visible, no heading | ✅ PASS |
| After search with slots | Calendar + time slots visible | Calendar + time slots visible | ✅ PASS |
| After search, no slots | Calendar + waitlist message | Calendar + waitlist message | ✅ PASS |
| All other form elements | Unchanged | Unchanged | ✅ PASS |

## Rollback Procedure
1. Restore slot-results-header div in SlotSearchPage.tsx (lines 491-493)
2. Restore available-times-section check in audit
3. Run build and audit to validate rollback
4. Deploy

## Checklist
- [x] Bug reproduced and verified
- [x] Wireframe design confirmed
- [x] Code changes implemented
- [x] Build validation passed
- [x] Audit validation passed (21/21)
- [x] No regressions detected
- [x] Rollback procedure documented
