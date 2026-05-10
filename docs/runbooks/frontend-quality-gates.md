# Frontend Quality Gates Runbook

## Purpose
This runbook defines merge-blocking frontend quality gates for design token enforcement and loading-state regressions.

## Blocking Gates
- Form error gate: blocks merges when inline `.field-error` nodes are absent after invalid submit, when submit is not blocked by client-side errors, or when ARIA attributes (`aria-invalid`, `aria-describedby`, `role="alert"`) are missing on invalid fields.
- Booking conflict gate: blocks merges when the SCR-005 conflict banner lacks a manual refresh action, when form values are wiped by conflict recovery, or when auto-retry failure surfaces a blocking critical overlay instead of a non-blocking banner.
- Navigation depth gate: blocks merges when any primary feature destination exceeds three clicks from its role dashboard, or when new routes are added to AppRouter without a corresponding depth entry in the manifest.

## Workflow Coverage
- Merge gate workflow: [.github/workflows/ci.yml](.github/workflows/ci.yml)
- Scheduled drift detection workflow: [.github/workflows/frontend-quality-audit.yml](.github/workflows/frontend-quality-audit.yml)
- Scheduled form quality audit workflow: [.github/workflows/form-quality-audit.yml](.github/workflows/form-quality-audit.yml)

## Scripts and Inputs
- Hard-coded color scan script: [tools/frontend/check-hardcoded-colors.mjs](tools/frontend/check-hardcoded-colors.mjs)
- Loading-state audit script: [tools/frontend/run-loading-state-audit.mjs](tools/frontend/run-loading-state-audit.mjs)
- Form error audit script: [tools/frontend/run-form-error-audit.mjs](tools/frontend/run-form-error-audit.mjs)
- Booking conflict audit script: [tools/frontend/run-booking-conflict-audit.mjs](tools/frontend/run-booking-conflict-audit.mjs)
- Navigation depth audit script: [tools/frontend/check-navigation-depth.mjs](tools/frontend/check-navigation-depth.mjs)
- Token manifest baseline: [app/src/styles/tokens.css](app/src/styles/tokens.css)
- Representative route definitions: [tools/frontend/run-loading-state-audit.mjs](tools/frontend/run-loading-state-audit.mjs)
- Navigation depth manifest: [tools/frontend/check-navigation-depth.mjs](tools/frontend/check-navigation-depth.mjs) — `ROUTE_DEPTH_MAP` array

## Local Validation
Run locally before opening a pull request:

```bash
npm --prefix app ci --legacy-peer-deps
npm --prefix app run frontend:token-lint
npm --prefix app run build
npx --prefix app playwright install chromium
npm --prefix app run preview -- --host 127.0.0.1 --port 4173
npm --prefix app run frontend:loading-audit
npm --prefix app run frontend:form-audit
npm --prefix app run frontend:conflict-audit
npm --prefix app run frontend:nav-depth
```

## Adding New Coverage
1. Add new audited routes to `ROUTE_AUDITS` in [tools/frontend/run-loading-state-audit.mjs](tools/frontend/run-loading-state-audit.mjs).
2. Include stable skeleton selectors and post-load selectors for each new route.
3. Set `verifyFastResponseMinimum` to `true` for routes where minimum skeleton visibility must be protected against fast responses.
4. Run both frontend quality scripts locally and inspect generated reports in `artifacts/frontend-quality`.
5. When adding new form screens, verify they use `InlineFieldError` with `aria-invalid` / `aria-describedby` — `run-form-error-audit.mjs` checks the contract on the registration form as a representative baseline.
6. When adding new primary navigation destinations, add the route and its depth to `ROUTE_DEPTH_MAP` in `check-navigation-depth.mjs` so the gate stays current.
7. Booking conflict coverage is validated via DOM structure checks in `run-booking-conflict-audit.mjs`; update the selectors and class names if the BookingConflictBanner is restructured.

## Failure Triage
1. Inspect CI logs and `frontend-quality-reports` artifacts for failure category and route/file details.
2. Reproduce locally with the same route/file and rerun scripts.
3. Fix root cause:
   - Replace hard-coded hex literals with token references.
   - Restore skeleton rendering on initial load.
   - Re-apply minimum skeleton timing hook where regressions were introduced.
4. Re-run local validation and push remediation.
5. Form error failures: ensure the failing form uses `InlineFieldError` (not a raw `<p>`), sets `aria-invalid` and `aria-describedby` correctly, and blocks submit while `Object.keys(errors).length > 0`.
6. Conflict audit failures: verify `BookingConflictBanner` uses `role="status"` (not `role="alert"`) and the "Refresh slots" button text is present; confirm auto-retry failure path sets `conflictMessage` state, not `pageError`.
7. Navigation depth failures: check which route exceeds three clicks and either flatten the navigation hierarchy or update the depth manifest entry if the path was mis-classified.

## Ownership
- Frontend owner: route-level loading state and token-consumption fixes.
- Design system owner: token manifest and semantic token consistency.
- DevOps owner: workflow reliability, scheduling, and artifact retention.
- Form validation owner: inline error renderer (`InlineFieldError`), hook (`useFormValidation`), and ARIA contract on all form screens.
- Navigation owner: `ROUTE_DEPTH_MAP` manifest in `check-navigation-depth.mjs` must be updated when routes are added or restructured.
