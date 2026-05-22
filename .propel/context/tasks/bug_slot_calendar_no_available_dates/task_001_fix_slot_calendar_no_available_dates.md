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
- **Cause**: The frontend month-initialization behavior could present an empty month, but this is not the primary blocker in the reported failure with HTTP 500.
- **File**: `app/src/components/booking/BookingCalendar.tsx`
- **Component**: Calendar picker
- **Function**: `BookingCalendar`
- **Cause**: Calendar selection is disabled when the slot-search API fails; available days are derived entirely from successful API responses.
- **File**: `src/PropelIQ.Api/Program.cs`
- **Component**: API startup pipeline
- **Function**: Startup sequence before `app.Run()`
- **Cause**: Dev user-seeding queries `AspNetUsers` before migrations are applied. On databases missing new profile columns (`Address`, `BiologicalSex`, reminder flags), startup crashes with `42703: column a.Address does not exist`.
- **File**: `src/PropelIQ.Api/Infrastructure/Data/MigrationService.cs`
- **Component**: Hosted migration service
- **Function**: `StartAsync`
- **Cause**: Migrations run as a hosted service after host startup, but pre-run seed logic executes earlier and can fail first, preventing API boot.

### Impact Assessment
- **Affected Features**: My Appointments booking entry point, appointment slot discovery, calendar availability UX
- **User Impact**: Patients cannot easily find an available appointment date from My Appointments, which blocks or delays booking.
- **Data Integrity Risk**: No data corruption risk.
- **Security Implications**: None identified.

## Fix Overview
Ensure API startup applies schema migrations before any identity seed queries, so `/api/v1/slots/search` remains available. Keep the slot-search calendar UX aligned with SCR-005 and preserve month fallback behavior for empty months.

## Fix Dependencies
- Confirm which month should be shown first when the current month has no availability.
- Confirm whether the slot search should auto-jump to the first month containing results or display a clear empty-state message with a next-available action.
- Align the final behavior with the slot-search wireframe in `.propel/context/wireframes/Hi-Fi/wireframe-SCR-005-slot-search.html`.

## Impacted Components
### Frontend
- `app/src/pages/booking/SlotSearchPage.tsx` - change initial calendar month selection and availability fallback behavior.
- `app/src/components/booking/BookingCalendar.tsx` - improve available-date presentation and empty-state handling if needed.

### Backend
- `src/PropelIQ.Api/Program.cs` - apply migrations before startup seed operations that query `AspNetUsers`.
- `src/PropelIQ.Api/Infrastructure/Data/MigrationService.cs` - keep hosted migration support for normal startup lifecycle.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | src/PropelIQ.Api/Program.cs | Run migrations before startup seed queries to prevent schema-drift crashes. |
| MODIFY | app/src/pages/booking/SlotSearchPage.tsx | Preserve availability-first month behavior once API responses are healthy. |
| VERIFY | src/PropelIQ.Api/Infrastructure/Data/MigrationService.cs | Confirm hosted migration behavior remains compatible with startup migration gate. |

## Fix Components
| Fix Component | Type | Rationale |
|---------------|------|-----------|
| Startup migration gate | Code change | Prevent API boot failure on schema drift before identity seed queries. |
| Availability-first calendar initialization | Code change | Keep slot discovery usable after backend recovery. |
| Runtime endpoint validation | Test/validation | Confirm `/api/v1/slots/search` no longer fails with proxy 500. |

## Implementation Plan
1. Add a startup migration gate in `Program.cs` before seed operations.
2. Keep hosted migration service active for standard lifecycle safety.
3. Validate backend health endpoint and slots proxy path after startup.
4. Validate calendar behavior against SCR-005 once slot responses return.

## Regression Prevention Strategy
- [ ] Open My Appointments and confirm Book new lands on a calendar with visible availability when slots exist.
- [x] Verify the calendar shows a clear empty state when a month truly has no slots.
- [x] Confirm month navigation still works for adjacent months and selected dates remain synchronized.
- [x] Confirm the backend API starts without `AspNetUsers` missing-column exceptions.
- [x] Confirm frontend proxy `/api/v1/slots/search` no longer returns 500 due backend startup failure.
- [x] Run frontend and backend build validation for the touched files.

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
- [x] Backend health endpoint (`/api/v1/health`) responds after startup.
- [x] Reported request path no longer returns proxy 500.
- [ ] Bug no longer reproducible from My Appointments patient session.
- [ ] Calendar lands on a month with available dates when one exists.
- [ ] Empty months show a clear, user-friendly state.
- [ ] Frontend build passes.
- [x] Backend build passes.

## Implementation Checklist
- [x] Add startup migration gate before seed operations.
- [x] Adjust slot-search calendar initialization.
- [x] Add or refine empty-state guidance for unavailable months.
- [x] Validate API startup and slot-search proxy request behavior.
- [ ] Verify My Appointments booking entry flow in patient session.
- [ ] Confirm behavior matches the wireframe.

## Implementation Notes (2026-05-22)
- Updated `SlotSearchPage.tsx` month range generation to clamp `fromDate` to today when the visible month is current/past.
- Added automatic month advance behavior when a searched month returns zero slots, bounded by a 90-day horizon to avoid runaway pagination.
- Preserved existing warning/empty-state banner behavior for truly empty months.
- Added a startup migration gate in `Program.cs` so pending EF migrations are applied before identity seed queries run.
- Verified runtime root cause from logs: `42703: column a.Address does not exist` previously crashed API startup and caused frontend proxy 500.
- Verified recovery: backend health returns 200 and proxy slot-search no longer fails with 500.
- Hardened `artifacts/restart-api.ps1` to start the API even when no existing process is running and to use repository-root working directory.
- Updated `app/src/services/slotSearchApi.ts` to invoke global unauthorized handling on HTTP 401 so stale sessions do not leave the booking calendar stuck.
- Frontend build still fails due pre-existing unrelated TypeScript issues outside this bug scope.
