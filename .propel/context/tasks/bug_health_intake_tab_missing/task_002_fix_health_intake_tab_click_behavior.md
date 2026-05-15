# Bug Fix Task - Health Intake Tab Not Clickable/Selectable From Patient Navigation

## Bug Report Reference
- Bug ID: bug_health_intake_tab_missing
- Source: User report via plan-bug-resolution prompt arguments
- Input Summary: Health Intake tab under patient dashboard cannot be clicked/selected and does not behave per Figma
- Figma Reference: .propel/context/wireframes/Hi-Fi/wireframe-SCR-008-intake-ai-chat.html

## Bug Summary

### Issue Classification
- Priority: High
- Severity: Major navigation flow regression
- Affected Version: Current workspace frontend state
- Environment: Patient role, web app, React Router v6.24.x

### Steps to Reproduce
1. Sign in as a patient user.
2. Open the left sidebar and click Health Intake.
3. Observe the resulting route/page.
4. Expected: User lands on a Health Intake experience aligned with SCR-008 and the tab can be selected as the active destination.
5. Actual: Navigation to `/patient/intake` immediately redirects to `/patient/appointments`, making Health Intake appear non-functional/non-selectable.

Error Output:
```text
No runtime exception. Deterministic route behavior causes immediate redirect away from Health Intake target.
```

### Root Cause Analysis
- File: app/src/components/navigation/PrimaryNav.tsx:36
- Component: PrimaryNav
- Function: navItems configuration
- Cause: Health Intake nav target is configured as `/patient/intake`.

- File: app/src/router/AppRouter.tsx:200
- Component: AppRouter
- Function: route declaration for `/patient/intake`
- Cause: Route is hard-wired to `<Navigate to="/patient/appointments" replace />`, so clicking Health Intake never opens intake.

- File: app/src/pages/booking/BookingConfirmPage.tsx:772
- Component: BookingConfirmPage
- Function: Complete health intake CTA link
- Cause: CTA also points to `/patient/intake`, so the same redirect regression impacts booking confirmation flow.

Multi-hypothesis analysis:
1. Sidebar item ordering/styling defect prevents click handling.
2. NavLink active matching issue (`end` behavior) causes apparent non-selection only.
3. Route mapping mismatch: sidebar target points to a route that redirects away from intake.

Resolution of hypotheses:
- Rejected: Hypothesis 1 (item is rendered and clickable in DOM path).
- Rejected: Hypothesis 2 as primary cause (active styling alone does not explain page redirect).
- Confirmed: Hypothesis 3 (route-level redirect is immediate trigger).

Why this was not caught earlier:
- Prior fix introduced visibility/order for Health Intake but used redirect fallback for `/patient/intake`.
- No regression test verifies click-through from sidebar/booking CTA reaches an intake screen.

Git history signal:
- No local git history output was available from the current workspace for the affected files.

Registry signal:
- `.propel/learnings/findings-registry.md` was not present in this repository snapshot.

### Impact Assessment
- Affected Features: Patient sidebar navigation, booking confirmation CTA to intake, intake discoverability.
- User Impact: Patients cannot directly access Health Intake from the primary nav as designed, creating UX friction and potential missed intake completion.
- Data Integrity Risk: No.
- Security Implications: None identified.

## Fix Overview
Replace the redirect-only `/patient/intake` behavior with deterministic intake entry routing that resolves a valid appointment context and forwards to `/patient/intake/:appointmentId` (or manual variant when appropriate). Ensure sidebar and booking CTA both land on a functional intake route and preserve expected active navigation state.

### Fix Components
| Fix Component | Type | Rationale |
|---|---|---|
| Add intake entry resolver for `/patient/intake` | Code change | Convert non-functional redirect path into actionable intake landing behavior |
| Update route behavior in AppRouter | Code change | Prevent automatic bounce back to appointments |
| Reuse existing appointment/intake data source to choose target appointment | Code change | Keep logic consistent with existing patient appointment flows |
| Add regression tests for sidebar and booking CTA intake navigation | Test | Prevent recurrence of click-through regression |
| Validate active nav styling behavior for intake routes | Test | Ensure "selectable" UX expectation is met after route fix |

## Fix Dependencies
- app/src/router/AppRouter.tsx routing structure
- app/src/components/navigation/PrimaryNav.tsx patient nav definitions
- app/src/pages/booking/BookingConfirmPage.tsx CTA behavior
- Existing appointment retrieval/service logic for patient context

## Impacted Components
### Frontend Layer
- app/src/router/AppRouter.tsx (modify)
- app/src/components/navigation/PrimaryNav.tsx (verify/update if route target strategy changes)
- app/src/pages/booking/BookingConfirmPage.tsx (verify/update target if needed)
- app/src/pages/patient/MyAppointmentsPage.tsx or shared appointment service used for intake target resolution (modify if needed)
- app/src/components/navigation/PrimaryNav.test.tsx (add/update assertions)
- app/src/pages/booking/BookingConfirmPage.test.tsx or route-level integration test (add/update assertions)

## Expected Changes
| Action | File Path | Description |
|---|---|---|
| MODIFY | app/src/router/AppRouter.tsx | Replace `/patient/intake` redirect-to-appointments with deterministic resolver to a valid intake route |
| MODIFY | app/src/components/navigation/PrimaryNav.tsx | Keep Health Intake nav path aligned with resolver strategy and active-state expectations |
| MODIFY | app/src/pages/booking/BookingConfirmPage.tsx | Ensure Complete health intake CTA follows the same resolver/target strategy |
| MODIFY/CREATE | app/src/components/navigation/PrimaryNav.test.tsx | Add assertions that clicking Health Intake lands on intake-capable route and remains selectable |
| MODIFY/CREATE | app/src/**/**.test.tsx | Add booking CTA regression test for intake click-through |

## Implementation Plan
1. Implement an intake entry strategy for `/patient/intake`:
   - Resolve the patient's next appointment eligible for intake.
   - Redirect to `/patient/intake/:appointmentId` (or `/patient/intake/:appointmentId/manual` when AI is unavailable policy applies).
   - If no eligible appointment exists, show an explicit empty-state page with action to Book Appointment or My Appointments (do not silently bounce).
2. Update AppRouter `/patient/intake` route to use the above strategy instead of hard redirect to appointments.
3. Ensure sidebar Health Intake item still points to `/patient/intake` as stable entry URL.
4. Verify booking confirmation CTA uses the same route strategy and does not regress.
5. Add regression tests for:
   - Sidebar Health Intake click-through behavior.
   - Booking confirmation CTA click-through behavior.
   - Intake nav active state during `/patient/intake/:appointmentId` and `/patient/intake/:appointmentId/manual`.
6. Run targeted lint/tests on touched files and document outcomes.

## Regression Prevention Strategy
- [ ] Unit/integration test for patient sidebar Health Intake click navigation.
- [ ] Route test confirming `/patient/intake` no longer redirects directly to `/patient/appointments`.
- [ ] Booking confirmation CTA test for intake entry route.
- [ ] Active-state test for Health Intake nav item on appointment-scoped intake routes.

## Rollback Procedure
1. Revert changes to intake resolver and `/patient/intake` route logic.
2. Restore previous routing behavior only if critical production issues occur.
3. Re-run patient navigation smoke checks and appointment booking flow checks.
4. Remove/adjust newly added tests if rollback is retained.

## External References
- React Router v6 NavLink matching and `end` behavior (Context7): /websites/reactrouter_6_30_3
- React Router route/index/redirect guidance (Context7): /websites/reactrouter_6_30_3
- SCR-008 wireframe reference: .propel/context/wireframes/Hi-Fi/wireframe-SCR-008-intake-ai-chat.html

## Build Commands
- npm run test -- src/components/navigation/PrimaryNav.test.tsx
- npm run lint -- src/components/navigation/PrimaryNav.tsx src/router/AppRouter.tsx src/pages/booking/BookingConfirmPage.tsx
- npm run build

## Implementation Validation Strategy
- [ ] Health Intake sidebar click lands on intake-capable experience.
- [ ] Booking confirmation Complete health intake CTA lands on intake-capable experience.
- [ ] Health Intake remains visibly selectable/active while user is on intake routes.
- [ ] No regression to patient/staff/admin primary navigation behaviors.
- [ ] Touched-file lint and targeted tests pass.

## Implementation Checklist
- [ ] Replace `/patient/intake` redirect behavior with deterministic intake entry strategy
- [ ] Confirm sidebar Health Intake path and active-state behavior
- [ ] Align booking CTA intake destination behavior
- [ ] Add regression tests for sidebar and booking entry points
- [ ] Execute validation commands and capture evidence
