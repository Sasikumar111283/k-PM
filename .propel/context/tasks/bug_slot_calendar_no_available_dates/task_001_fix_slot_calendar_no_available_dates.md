# Bug Fix Task - Slot Calendar Does Not Show Available Dates from My Appointments

## Bug Report Reference
- Bug ID: bug_slot_calendar_no_available_dates
- Source: User report from prompt input
- Reported issue: No date appears available in the calendar when checking appointment booking from the My Appointments tab.
- Affected flow: My Appointments -> Book new -> Slot search calendar
- Wireframe reference: .propel/context/wireframes/Hi-Fi/wireframe-SCR-005-slot-search.html
- Affected route: /patient/appointments/slots

## Bug Summary

### Issue Classification
- **Priority**: High
- **Severity**: Major UX / appointment-booking discoverability issue
- **Affected Version**: Current workspace head
- **Environment**: Web frontend (React + TypeScript) with ASP.NET Core slot search API

### Steps to Reproduce
1. Sign in as a patient.
2. Open My Appointments.
3. Click Book new.
4. Observe the slot search calendar.
5. **Expected**: The calendar shows an available date or lands on a month with available slots, matching the slot-search wireframe.
6. **Actual**: The calendar appears to have no available date to select, so the user cannot confidently proceed with booking.

**Error Output**:
```text
N/A - UX/calendar availability issue with no runtime exception.
```

### Root Cause Analysis
- **File**: `app/src/pages/booking/SlotSearchPage.tsx`
- **Component**: Slot search page
- **Function**: `SlotSearchPage`
- **Cause**: The page initializes the calendar to the current month and auto-searches only that month. If the current month has no available slots, the UI does not proactively jump to the next available month or otherwise surface a selectable date, so the calendar looks empty to the user.
- **File**: `app/src/components/booking/BookingCalendar.tsx`
- **Component**: Calendar picker
- **Function**: `BookingCalendar`
- **Cause**: The calendar only marks dates as available when they exist in the returned slot list. It does not provide any fallback guidance when the active month has zero available days.
- **File**: `app/src/pages/patient/MyAppointmentsPage.tsx`
- **Component**: My Appointments page
- **Function**: `MyAppointmentsPage`
- **Cause**: The page only links into the booking flow with a generic Book new action. It does not preserve a booking context or help users land on an available date when they are initiating booking from My Appointments.
- **File**: `src/PropelIQ.Api/Modules/Scheduling/Services/SlotSearchService.cs`
- **Component**: Slot search backend service
- **Function**: `SearchAvailableSlotsAsync`
- **Cause**: The backend correctly filters by the requested date range, but the frontend currently requests the visible month range only. If that month has no slots, the UI presents no visible availability even though other months may have slots.

### Impact Assessment
- **Affected Features**: My Appointments booking entry point, appointment slot discovery, calendar availability UX
- **User Impact**: Patients cannot easily find an available appointment date from My Appointments, which blocks or delays booking.
- **Data Integrity Risk**: No data corruption risk.
- **Security Implications**: None identified.

## Fix Overview
Update the slot search experience so it reliably lands on a month with available dates or otherwise highlights the first available slot date when a patient starts booking from My Appointments. Keep the calendar behavior aligned with the SCR-005 wireframe and preserve the existing booking flow.

## Fix Dependencies
- Confirm which month should be shown first when the current month has no availability.
- Confirm whether the slot search should auto-jump to the first month containing results or display a clear empty-state message with a next-available action.
- Align the final behavior with the slot-search wireframe in `.propel/context/wireframes/Hi-Fi/wireframe-SCR-005-slot-search.html`.

## Impacted Components
### Frontend
- `app/src/pages/booking/SlotSearchPage.tsx` - change initial calendar month selection and availability fallback behavior.
- `app/src/components/booking/BookingCalendar.tsx` - improve available-date presentation and empty-state handling if needed.
- `app/src/pages/patient/MyAppointmentsPage.tsx` - ensure the booking CTA sends users into the slot search flow cleanly.
- `app/src/components/booking/SlotSearchForm.tsx` - keep the preferred date inputs and filters aligned with the selected month.

### Backend
- `src/PropelIQ.Api/Modules/Scheduling/Services/SlotSearchService.cs` - verify search range semantics and ensure the frontend request window matches the available slot horizon.
- `src/PropelIQ.Api/Modules/Scheduling/Models/SlotSearchResponse.cs` - use metadata, if needed, to expose the next available slot month or guidance.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/booking/SlotSearchPage.tsx | Auto-select a month with availability or otherwise initialize the calendar to the first month containing results. |
| MODIFY | app/src/components/booking/BookingCalendar.tsx | Improve the no-availability state so users can tell whether the month is empty versus the booking flow failed. |
| MODIFY | app/src/pages/patient/MyAppointmentsPage.tsx | Keep the Book new entry point and reschedule flow aligned with the slot search route and expected booking context. |
| MODIFY | app/src/components/booking/SlotSearchForm.tsx | Ensure the preferred date field and month filters stay synchronized with the visible calendar month. |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Services/SlotSearchService.cs | Confirm search range behavior supports the frontend availability jump or empty-state guidance. |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Models/SlotSearchResponse.cs | Add availability guidance metadata only if the frontend needs next-available hints from the API. |

## Fix Components
| Fix Component | Type | Rationale |
|---------------|------|-----------|
| Availability-first calendar initialization | Code change | Prevent users from landing on a month with no visible dates to select. |
| Empty-state guidance | Code change | Make it obvious when the active month has no slots and what to do next. |
| My Appointments booking entry alignment | Code change | Keep the booking CTA consistent with the calendar flow and user expectation. |
| Slot search range validation | Code change | Ensure the frontend requests a range that can actually surface available slots. |
| Regression validation | Test/validation | Prevent the calendar from regressing back to an unusable empty first month. |

## Implementation Plan
1. Review the slot-search page initialization logic and determine the earliest available month from the search response.
2. Update the calendar initialization so the first visible month contains available slots when possible.
3. Improve the calendar empty state or month navigation when no slots exist in the active month.
4. Confirm the Book new action from My Appointments still opens the booking flow correctly.
5. Validate the slot search request/response handling against the wireframe and the backend date range rules.

## Regression Prevention Strategy
- [ ] Open My Appointments and confirm Book new lands on a calendar with visible availability when slots exist.
- [x] Verify the calendar shows a clear empty state when a month truly has no slots.
- [x] Confirm month navigation still works for adjacent months and selected dates remain synchronized.
- [ ] Confirm the backend slot search response still matches the frontend month-range request.
- [ ] Run frontend and backend build validation for the touched files.

## Rollback Procedure
1. Revert the calendar initialization changes in `SlotSearchPage.tsx`.
2. Restore the previous booking calendar month behavior.
3. Re-run the My Appointments booking smoke check to confirm the prior UX is restored.

## External References
- `.propel/context/wireframes/Hi-Fi/wireframe-SCR-005-slot-search.html`
- `app/src/pages/patient/MyAppointmentsPage.tsx`
- `app/src/pages/booking/SlotSearchPage.tsx`

## Build Commands
- `cd app && npm run build`
- `dotnet build src/PropelIQ.Api/PropelIQ.Api.csproj -c Release`

## Implementation Validation Strategy
- [ ] Bug no longer reproducible from My Appointments.
- [ ] Calendar lands on a month with available dates when one exists.
- [ ] Empty months show a clear, user-friendly state.
- [ ] Frontend build passes.
- [ ] Backend build passes.

## Implementation Checklist
- [x] Adjust slot-search calendar initialization.
- [x] Add or refine empty-state guidance for unavailable months.
- [ ] Verify My Appointments booking entry flow.
- [x] Validate date selection and month navigation.
- [ ] Confirm behavior matches the wireframe.

## Implementation Notes (2026-05-22)
- Updated `SlotSearchPage.tsx` month range generation to clamp `fromDate` to today when the visible month is current/past.
- Added automatic month advance behavior when a searched month returns zero slots, bounded by a 90-day horizon to avoid runaway pagination.
- Preserved existing warning/empty-state banner behavior for truly empty months.
- Frontend build was executed; it still fails due to pre-existing unrelated TypeScript issues outside this bug scope.
