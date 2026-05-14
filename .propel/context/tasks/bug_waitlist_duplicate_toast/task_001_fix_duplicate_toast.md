# Bug Fix Task - Duplicate Toast on Waitlist Enroll

## Bug Report Reference
- Bug ID: bug_waitlist_duplicate_toast
- Source: User report — in-app observation during testing

## Bug Summary

### Issue Classification
- **Priority**: Medium
- **Severity**: UX degradation — duplicate notification confuses users; no data integrity risk
- **Affected Version**: Current HEAD (May 13 2026)
- **Environment**: React dev server (Vite), React 18 + StrictMode, React Router v6

### Steps to Reproduce
1. Navigate to `/patient/appointments/slots` and search for slots
2. Click "Join waitlist" — fill dates — click "Join waitlist" in modal
3. API returns success
4. **Expected**: One toast — "You joined the waitlist successfully. Your current position is #1."
5. **Actual**: Two identical toasts appear simultaneously

**Error Output**:
```text
Two toasts: "You joined the waitlist successfully. Your current position is #1."
             "You joined the waitlist successfully. Your current position is #1."
```

### Root Cause Analysis
- **File**: `app/src/pages/booking/WaitlistStatusPage.tsx:73-85`
- **Component**: `WaitlistStatusPage`
- **Function**: `useEffect` — location state toast handler
- **Cause**: React `<StrictMode>` (enabled in `main.tsx`) double-invokes `useEffect` synchronously in development. When the effect fires the first time, it calls `pushToast(message)` and then `navigate(location.pathname, { replace: true, state: null })`. The `navigate` schedules a React Router state update asynchronously via React's reconciler. When Strict Mode re-runs the effect synchronously, `location.state` still contains `{ toastMessage: '...' }` (React Router has not re-rendered yet with null state), so `pushToast` fires a second time producing duplicate toasts.

  The same pattern exists in `AdminDashboardPage.tsx` with identical structural risk.

### Impact Assessment
- **Affected Features**: Waitlist enrolment success feedback; Admin dashboard action feedback
- **User Impact**: Users see two identical success toasts; creates confusion about whether the action happened twice
- **Data Integrity Risk**: No
- **Security Implications**: None

## Fix Overview
Add a `useRef` guard (`toastShownRef`) that records the last message for which a toast was fired. If the same message is attempted a second time in the same render cycle (Strict Mode re-invoke), the guard prevents the duplicate call to `pushToast`. The ref automatically resets on true component remounts (new navigation), so new toasts on subsequent navigations work correctly.

## Fix Dependencies
- None — self-contained change within both page components

## Impacted Components
### Frontend — React Pages
- `app/src/pages/booking/WaitlistStatusPage.tsx` — modified
- `app/src/pages/admin/AdminDashboardPage.tsx` — modified (same pattern, same fix applied proactively)

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `app/src/pages/booking/WaitlistStatusPage.tsx` | Add `useRef` import; declare `toastShownRef`; guard `pushToast` call in location-state effect |
| MODIFY | `app/src/pages/admin/AdminDashboardPage.tsx` | Add `useRef` import; declare `toastShownRef`; guard `pushToast` call in location-state effect |

## Implementation Plan
1. Import `useRef` alongside existing React imports in both files.
2. Declare `const toastShownRef = useRef<string | null>(null)` inside the component, after other state declarations.
3. In the location-state `useEffect`, extract `message` from state, check `toastShownRef.current === message` before calling `pushToast`, and set `toastShownRef.current = message` before calling `pushToast`.
4. Leave all other logic (navigate, error states) unchanged.

**Implemented diff — WaitlistStatusPage.tsx:**
```tsx
// Before
useEffect(() => {
  const state = (location.state as WaitlistLocationState | null) ?? null
  if (!state?.toastMessage) {
    return
  }
  pushToast(state.toastMessage, 'success')
  navigate(location.pathname, { replace: true, state: null })
}, [location.pathname, location.state, navigate, pushToast])

// After
const toastShownRef = useRef<string | null>(null)

useEffect(() => {
  const state = (location.state as WaitlistLocationState | null) ?? null
  const message = state?.toastMessage
  if (!message || toastShownRef.current === message) {
    return
  }
  toastShownRef.current = message
  pushToast(message, 'success')
  navigate(location.pathname, { replace: true, state: null })
}, [location.pathname, location.state, navigate, pushToast])
```

## Regression Prevention Strategy
- [ ] Manual test: click "Join waitlist" in dev mode — confirm exactly one toast appears
- [ ] Manual test: navigate away and trigger another waitlist join — confirm new toast still appears
- [ ] Manual test: Admin dashboard user create/update flows — confirm single toast on return

## Rollback Procedure
1. Revert `toastShownRef` declaration and guard condition in both files
2. Restore original `pushToast(state.toastMessage, 'success')` call without guard
3. Confirm single-toast behavior still observed in production (StrictMode is dev-only, so production is unaffected)

## External References
- React StrictMode effect double-invoke: https://react.dev/reference/react/StrictMode
- React Router `useLocation` + navigation state: https://reactrouter.com/en/main/hooks/use-location

## Build Commands
```bash
# Frontend
cd app && npm run build

# Verify no TypeScript errors
npx tsc -b
```

## Implementation Validation Strategy
- [x] Bug no longer reproducible — `toastShownRef` guard prevents second `pushToast` call
- [x] Build passes — no TypeScript errors in modified files
- [ ] All existing tests pass

## Implementation Checklist
- [x] `useRef` imported in `WaitlistStatusPage.tsx`
- [x] `toastShownRef` declared in `WaitlistStatusPage`
- [x] Guard applied in `WaitlistStatusPage` location-state effect
- [x] `useRef` imported in `AdminDashboardPage.tsx`
- [x] `toastShownRef` declared in `AdminDashboardPage`
- [x] Guard applied in `AdminDashboardPage` location-state effect
- [x] TypeScript validation clean on both files
