# Accessibility CI Gates Runbook

## Purpose
This runbook defines CI accessibility gates that block regressions against WCAG 2.2 AA expectations for route coverage and design-token contrast.

## Blocking Gates
- Screen audit gate: blocks merges when critical WCAG AA violations are detected in the automated 23-screen route coverage set.
- Focus regression gate: blocks merges when serious/critical focus-related WCAG AA violations are detected.
- Contrast token gate: blocks merges when required design-token pairs fall below thresholds (4.5:1 for text, 3:1 for UI indicators such as focus rings).

## Workflow Coverage
- Merge gate on pull requests and pushes: `.github/workflows/ci.yml`
- Scheduled drift detection and PR audit: `.github/workflows/accessibility-audit.yml`

## Scripts and Inputs
- Screen audit script: `tools/accessibility/run-screen-audit.mjs`
- Contrast check script: `tools/accessibility/check-color-contrast.mjs`
- Design token source: `.propel/context/docs/designsystem.md`
- Route coverage source: `app/src/router/AppRouter.tsx` and screen map embedded in `run-screen-audit.mjs`

## Local Validation
Run locally before opening a pull request:

```bash
npm --prefix app ci --legacy-peer-deps
npm --prefix app run build
npm --prefix app run a11y:contrast
npx --prefix app playwright install chromium
npm --prefix app run preview -- --host 127.0.0.1 --port 4173
npm --prefix app run a11y:audit
```

## Failure Triage
1. Identify failing screen and violation ID from CI logs and `artifacts/accessibility/screen-audit-report.json`.
2. Reproduce locally on the same route and role context.
3. Fix root cause in UI code or token definitions; do not suppress by default.
4. Re-run contrast and screen audits locally.
5. Push remediation and verify green CI.

## Waiver and Exception Governance
- Accessibility waivers are temporary and require Product + Engineering approval.
- Every waiver must include: violation ID, impacted routes, risk explanation, compensating controls, and expiry date.
- Waivers must be tracked in the pull request description and linked to a remediation issue.
- Expired waivers are treated as blocking failures.

## Ownership
- Frontend owner: resolves route-level and component-level accessibility violations.
- Design system owner: resolves token contrast failures.
- DevOps owner: maintains workflows and audit execution reliability.

## Reporting
- CI stores audit output as `accessibility-audit-report` artifact.
- Scheduled workflow history acts as regression trend evidence.
