# Responsive CI Gates Runbook

## Purpose
This runbook defines responsive CI gates that block regressions for breakpoint overflow, patient mobile flow operability, and 44x44 touch target compliance.

## Blocking Gates
- Breakpoint overflow gate: blocks merges when horizontal overflow is detected at 320px, 768px, or 1024px.
- Patient mobile flow gate: blocks merges when required patient flow selectors are missing on booking, intake, or upload routes at 320px.
- Dense-table fallback gate: blocks merges when dense table screens do not render mobile card fallback at 320px.
- Touch-target gate: blocks merges when audited interactive controls are smaller than 44x44px.

## Workflow Coverage
- Merge gate on pull requests and pushes: [.github/workflows/ci.yml](.github/workflows/ci.yml)
- Scheduled drift detection and pull request audit: [.github/workflows/responsive-audit.yml](.github/workflows/responsive-audit.yml)

## Scripts and Inputs
- Breakpoint audit script: [tools/responsive/run-breakpoint-audit.mjs](tools/responsive/run-breakpoint-audit.mjs)
- Touch target script: [tools/responsive/check-touch-targets.mjs](tools/responsive/check-touch-targets.mjs)
- Route baselines: [app/src/router/AppRouter.tsx](app/src/router/AppRouter.tsx)
- Shared responsive styles baseline: [app/src/styles/tokens.css](app/src/styles/tokens.css), [app/src/styles/layout.css](app/src/styles/layout.css)

## Local Validation
Run locally before opening a pull request:

```bash
npm --prefix app ci --legacy-peer-deps
npm --prefix app run build
npx --prefix app playwright install chromium
npm --prefix app run preview -- --host 127.0.0.1 --port 4173
npm --prefix app run responsive:breakpoints
npm --prefix app run responsive:touch-targets
```

## Adding New Screen Coverage
1. Add route entry to the relevant screen map in [tools/responsive/run-breakpoint-audit.mjs](tools/responsive/run-breakpoint-audit.mjs).
2. If the route is part of booking, intake, or upload patient journeys, add or update selector checks in `PATIENT_FLOW_CHECKS`.
3. If the route contains dense tables, add expected mobile card-fallback selector checks in `DENSE_TABLE_CARD_FALLBACK_CHECKS`.
4. Add route entry to [tools/responsive/check-touch-targets.mjs](tools/responsive/check-touch-targets.mjs) for touch target validation.
5. Run local validation commands and review generated JSON reports in `artifacts/responsive`.

## Failure Triage
1. Identify failing screen, breakpoint, and failure type from CI logs and artifact reports.
2. Reproduce locally with the same route and viewport width.
3. Fix root cause in route/component styles or shared responsive primitives.
4. Re-run breakpoint and touch target audits locally.
5. Push remediation and verify green CI.

## Ownership
- Frontend owner: route-level and component-level responsive fixes.
- Design system owner: shared breakpoint/touch-target token compliance.
- DevOps owner: workflow execution reliability and artifact retention.
