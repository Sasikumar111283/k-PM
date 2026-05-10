# Uptime SLA Runbook

## Purpose
This runbook defines how PropelIQ core uptime SLI/SLO is measured and
operated, with strict separation from AI component availability.

## SLA Boundaries
- Core SLA scope: edge load-balancer reachability of booking/profile
  critical paths.
- AI SLA scope: AI sidecar/Ollama component availability only.
- Core SLA target: 99.9% over rolling 30 days.

## SLI Definitions
1. Core availability SLI:
   - Signal: `probe_success{job="propeliq-lb-core"}`
   - Probe paths:
     - `/patient/appointments/slots`
     - `/patient/profile`
   - Measurement point: load balancer / reverse proxy ingress.
2. AI availability SLI:
   - Signal:
     `propeliq_health_component_status{component="aiSidecar",status="healthy"}`
   - Source endpoint: `GET /api/v1/health` component payload.

## SLO Math
- Rolling 30-day core availability:

```promql
core:lb_probe_success:ratio30d
```

- Core downtime minutes in rolling 30 days:

```promql
core:lb_probe_downtime_minutes:rolling30d
```

- Error budget allowed for 99.9% over 30 days:

$$
(1 - 0.999) * 30 * 24 * 60 = 43.2\;\text{minutes}
$$

- Error budget remaining ratio:

```promql
core:error_budget_remaining:ratio30d
```

## Alerting Policy
- Core critical alerts:
  - `PropelIQCoreUptimeSloBreach`
  - `PropelIQDatabaseUnavailable`
- Core warning alerts:
  - `PropelIQCoreErrorBudgetExhaustingFast`
- AI warning alerts (must not page as core outage):
  - `PropelIQAiServiceDegraded`
  - `PropelIQAiAvailabilitySloWarning`

## Incident Classification
| Incident Type | Core SLA Impact | Typical Severity | Example Signal |
|---|---|---|---|
| Database outage | Yes | Critical | `database=unhealthy` |
| LB/edge outage on core routes | Yes | Critical | `probe_success=0` core job |
| AI sidecar degraded/unhealthy | No | Warning | `aiSidecar=degraded` |
| Redis degraded with DB fallback active | No (unless core routes fail) | Warning | `redis=degraded` |

## Monitoring and Dashboarding
- Recording rules: `ops/monitoring/sli-slo-rules.yml`
- Alerts: `ops/monitoring/alerts.yml`
- Probes: `ops/monitoring/probes.yml`
- Dashboard:
  `ops/monitoring/dashboards/platform-availability.json`

## Operational Response Workflow
1. Triage alert scope (`slo_scope=core` vs `slo_scope=ai`).
2. If core scope:
   - Treat as SLA-impacting incident.
   - Open incident bridge and page on-call immediately.
3. If AI scope only:
   - Validate manual intake/booking/queue remain healthy.
   - Create degraded-service incident without charging core SLA budget.
4. Record post-incident impact summary with:
   - start/end UTC,
   - affected scope,
   - estimated budget consumed (core only),
   - remediation actions.

## Validation Checklist
- Core SLI reflects load-balancer probe health only.
- AI degraded status appears in AI SLI and alerts, not core breach alerts.
- Database unhealthy triggers core critical alert.
- Dashboard presents both core and AI trends for same window.
