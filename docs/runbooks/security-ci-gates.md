# Security CI Gates Runbook

## Purpose
This runbook documents CI policy gates that enforce OWASP-aligned injection and dependency security checks.

## Blocking Gates
- SQL interpolation guard script: blocks unsafe raw SQL interpolation patterns in backend C# query contexts.
- NuGet vulnerability gate: blocks HIGH/CRITICAL package vulnerabilities.
- npm vulnerability gate: blocks HIGH/CRITICAL vulnerabilities.
- Secret scan gate: blocks committed secrets.

## Workflow Coverage
- Pull request and push validation: `.github/workflows/ci.yml`
- Monthly drift detection: `.github/workflows/security-audit.yml` (runs at 03:00 UTC on day 1 of each month)

## SQL Injection Guard Rules
Guard script path: `tools/security/check-efcore-query-interpolation.ps1`

Blocked anti-patterns include:
- `FromSqlRaw($"...")`
- `ExecuteSqlRaw($"...")`
- `SqlQueryRaw($"...")`
- String concatenation or `string.Format(...)` as arguments to raw SQL APIs.

Allowed safe patterns include:
- LINQ EF Core queries.
- `FromSqlInterpolated(...)` / `ExecuteSqlInterpolated(...)`.
- Parameterized APIs and query composition that does not build SQL through interpolation.

## Dependency Vulnerability Policy
- HIGH and CRITICAL findings are merge blockers.
- LOW/MODERATE findings are tracked but non-blocking by default.

Backend policy is enforced by:
- CI step parsing `dotnet list ... --vulnerable --include-transitive` output.
- Build warning escalation for NU1903/NU1904 via `Directory.Build.props`.

Frontend policy is enforced by:
- `npm audit --audit-level=high`

## Remediation Workflow
1. Review failed gate output and identify package or code location.
2. Prefer package upgrade to patched versions.
3. Re-run local checks:
   - `dotnet restore src/PropelIQ.slnx /p:NuGetAudit=true /p:NuGetAuditMode=all`
   - `dotnet list src/PropelIQ.Api/PropelIQ.Api.csproj package --vulnerable --include-transitive`
   - `npm audit --prefix app --audit-level=high`
4. Submit PR with remediation and evidence of clean gate output.

## Suppression Governance
- SQL guard suppressions require explicit inline token and justification in PR:
  - token: `security-ci: allow-sql-interpolation`
- Suppressions are temporary and must include issue/ticket reference and expiration date.
- Dependency risk acceptances require security reviewer approval and documented compensating controls.
