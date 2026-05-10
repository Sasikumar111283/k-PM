# Frontend Quality Gates Runbook

## Purpose
This runbook defines merge-blocking frontend quality gates for design token enforcement and loading-state regressions.

## Blocking Gates
- Hard-coded color gate: blocks merges when hex color literals are detected in frontend source files (CSS, SCSS, TS, TSX, JS, JSX) outside the token manifest.
- Loading-state gate: blocks merges when representative API-driven routes do not render a skeleton within 200ms.
- Fast-response gate: blocks merges when audited routes fail minimum skeleton visibility duration in fast-success/error response scenarios.
- No-blank-panel gate: blocks merges when audited routes do not transition from skeleton state to visible post-load content or fallback UI.

## Workflow Coverage
- Merge gate workflow: [.github/workflows/ci.yml](.github/workflows/ci.yml)
- Scheduled drift detection workflow: [.github/workflows/frontend-quality-audit.yml](.github/workflows/frontend-quality-audit.yml)

## Scripts and Inputs
- Hard-coded color scan script: [tools/frontend/check-hardcoded-colors.mjs](tools/frontend/check-hardcoded-colors.mjs)
- Loading-state audit script: [tools/frontend/run-loading-state-audit.mjs](tools/frontend/run-loading-state-audit.mjs)
- Token manifest baseline: [app/src/styles/tokens.css](app/src/styles/tokens.css)
- Representative route definitions: [tools/frontend/run-loading-state-audit.mjs](tools/frontend/run-loading-state-audit.mjs)

## Local Validation
Run locally before opening a pull request:

```bash
npm --prefix app ci --legacy-peer-deps
npm --prefix app run frontend:token-lint
npm --prefix app run build
npx --prefix app playwright install chromium
npm --prefix app run preview -- --host 127.0.0.1 --port 4173
npm --prefix app run frontend:loading-audit
```

## Adding New Coverage
1. Add new audited routes to `ROUTE_AUDITS` in [tools/frontend/run-loading-state-audit.mjs](tools/frontend/run-loading-state-audit.mjs).
2. Include stable skeleton selectors and post-load selectors for each new route.
3. Set `verifyFastResponseMinimum` to `true` for routes where minimum skeleton visibility must be protected against fast responses.
4. Run both frontend quality scripts locally and inspect generated reports in `artifacts/frontend-quality`.

## Failure Triage
1. Inspect CI logs and `frontend-quality-reports` artifacts for failure category and route/file details.
2. Reproduce locally with the same route/file and rerun scripts.
3. Fix root cause:
   - Replace hard-coded hex literals with token references.
   - Restore skeleton rendering on initial load.
   - Re-apply minimum skeleton timing hook where regressions were introduced.
4. Re-run local validation and push remediation.

## Ownership
- Frontend owner: route-level loading state and token-consumption fixes.
- Design system owner: token manifest and semantic token consistency.
- DevOps owner: workflow reliability, scheduling, and artifact retention.
