# Bug Fix Task - AI Chat Selection Locked to Manual

## Bug Report Reference
- Bug ID: bug_confirm_not_in_my_appointments
- Source: User report - "AI chat not working still, not able to select"

## Bug Summary

### Issue Classification
- Priority: High
- Severity: Core intake mode selection blocked
- Affected Version: Current frontend HEAD
- Environment: Web app at http://localhost:5173, patient intake pages

### Steps to Reproduce
1. Open manual intake route: `/patient/intake/:appointmentId/manual`.
2. Click `AI Chat` in the intake toggle.
3. Expected: User can remain on AI screen and interact with AI chat (or see controlled fallback without hard lock).
4. Actual: Route returns to manual and AI mode cannot be selected persistently.

### Root Cause Analysis
- File: `app/src/pages/intake/AiConversationalIntakePage.tsx`
- Component: `AiConversationalIntakeInner`
- Function/effect: AI availability fallback effects
- Cause:
  - The effect watching `showAiUnavailableBanner` hard-redirects to manual whenever AI status is degraded/unhealthy:
    - `navigate(/patient/intake/${appointmentId}/manual, { replace: true })`
  - Another effect checks `getManualIntakeAvailability()` and redirects to manual when backend reports `activeMode === 'manual'`.
  - Together, these force a mode lock and override explicit user selection.
- Related file: `app/src/pages/intake/ManualIntakePage.tsx`
  - `handleSwitchToAi` sets manual fallback state when availability call fails and then navigates to AI route, which is immediately redirected back by the AI page effect.
- Why this was not caught earlier:
  - Unit tests do not cover degraded AI health / availability endpoint failure behavior in live routing transitions.

### Impact Assessment
- Affected Features: Intake mode toggle, AI conversational intake
- User Impact: Patients cannot choose AI chat during degraded states; mode toggle appears broken
- Data Integrity Risk: No direct data corruption
- Security Implications: None

## Fix Overview
Convert AI outage handling from forced route redirection to non-blocking UX when user explicitly chooses AI mode.

## Fix Dependencies
- None outside frontend intake pages/state handling

## Impacted Components
### Frontend
- `app/src/pages/intake/AiConversationalIntakePage.tsx` (update)
- `app/src/pages/intake/ManualIntakePage.tsx` (update)
- `app/src/state/systemHealthStore.ts` (optional update if introducing stricter health-state semantics)
- `app/src/pages/intake/AiConversationalIntakePage.test.tsx` (add/update tests)

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `app/src/pages/intake/AiConversationalIntakePage.tsx` | Remove unconditional auto-redirect to manual; show fallback banner but keep user on AI route when explicitly selected |
| MODIFY | `app/src/pages/intake/ManualIntakePage.tsx` | Adjust `handleSwitchToAi` to preserve user choice and avoid re-lock loop on transient availability failures |
| MODIFY | `app/src/pages/intake/AiConversationalIntakePage.test.tsx` | Add regression tests for toggle behavior under degraded health and availability failure |

## Implementation Plan
1. Replace hard redirect in AI page health effect with soft fallback state:
   - Keep `setManualFallback(...)` for messaging.
   - Do not navigate automatically unless AI route is inaccessible due missing appointment context.
2. Update availability check behavior:
   - Treat availability API failure as non-blocking warning, not forced mode switch.
   - Keep forced manual only when backend explicitly requires manual and user has not explicitly chosen AI.
3. Add explicit user-selection guard:
   - Track user intent (e.g., `isUserForcedAiMode`) in intake context or route state.
   - Prevent automatic mode override once user selects AI until they switch back manually.
4. Add regression tests:
   - Manual -> AI click does not bounce back to manual when availability call fails.
   - AI route shows warning banner under degraded health but remains on AI screen.

## Regression Prevention Strategy
- [x] Unit test for manual->AI toggle when availability endpoint returns non-OK
- [x] Unit test for AI page degraded-health state (banner shown, no redirect)
- [ ] Unit test for explicit manual fallback when backend explicitly sets activeMode=manual

## Rollback Procedure
1. Revert changes in `AiConversationalIntakePage.tsx` and `ManualIntakePage.tsx`.
2. Re-run intake smoke tests to confirm prior behavior restored.

## Build Commands
- `cd app ; npx tsc --noEmit`
- `cd app ; npx vitest run --reporter=verbose`

## Implementation Validation Strategy
- [x] Bug no longer reproducible: user can select AI Chat from manual screen
- [x] AI route remains selected after toggle click under degraded AI status
- [x] Manual fallback messaging still appears when AI is unavailable
- [ ] Existing tests pass
- [ ] New regression tests pass

## Implementation Checklist
- [x] Update AI page fallback redirect logic
- [x] Update manual page toggle-to-AI failure handling
- [x] Add/adjust regression tests for selection lock scenario
- [x] Validate in browser with seeded appointment
- [x] Run type-check and tests
