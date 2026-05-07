---
title: "Task 003 – Form Error and Navigation Regression Automation"
task_id: "task_003"
story_id: "us_056"
epic: "EP-011"
layer: "DevOps"
status: "Not Started"
estimated_effort_hours: 4
created: "2026-05-07"
---

# Task - task_003

## Requirement Reference
- **User Story:** us_056 — Form Validation and Booking Conflict Error Handling
- **Story Location:** .propel/context/tasks/EP-011/us_056/us_056.md
- **Acceptance Criteria:**
  - AC-1: Automated checks catch regressions where field validation no longer renders inline or submit blocking fails.
  - AC-2: Automated checks cover booking conflict recovery and preserved form values on SCR-005.
  - AC-3: Automated checks cover session-timeout recovery and expired-session redirect messaging.
  - AC-4: Dashboard click-depth remains at three clicks or fewer for primary feature paths.
- **Requirement Tags:** UXR-601, UXR-602, UXR-002, UXR-003
- **Edge Cases:**
  - Validation automation must verify API-returned field errors, not just client-side required-field checks.
  - Click-depth audit coverage must stay current as new dashboard destinations are added.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | No |
| **Figma URL** | N/A |
| **Wireframe Status** | N/A |
| **Wireframe Type** | N/A |
| **Wireframe Path/URL** | N/A |
| **Screen Spec** | N/A |
| **UXR Requirements** | N/A |
| **Design Tokens** | N/A |

> This task turns inline-error, conflict-recovery, timeout, and click-depth rules into repeatable gates.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| CI Platform | GitHub Actions | Current repo baseline |
| Frontend Build | Node.js + npm | Current repo baseline |
| Browser Automation | Playwright or equivalent | Current repo baseline |
| Static Validation | Custom route and interaction audit scripts | Current repo baseline |
| Design System | Internal modal and alert behavior | Current repo baseline |
| Backend API | ASP.NET Core | .NET 8 LTS |
| AI/ML | N/A | N/A |
| Mobile | N/A | N/A |

> CI should fail before merge when field-error placement, booking recovery, or dashboard navigation regress.

## AI References (AI Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **AI Impact** | No |
| **AIR Requirements** | N/A |
| **AI Pattern** | N/A |
| **Prompt Template Path** | N/A |
| **Guardrails Config** | N/A |
| **Model Provider** | N/A |

## Mobile References (Mobile Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **Mobile Impact** | No |
| **Platform Target** | N/A |
| **Min OS Version** | N/A |
| **Mobile Framework** | N/A |

## Task Overview
Add automated checks that lock in inline form validation behavior, SCR-005 booking conflict recovery, session-timeout flows, and dashboard navigation depth. This task operationalizes the story as merge-blocking tests and audit scripts instead of manual-only UX review.

This task owns regression coverage, click-depth auditing, and CI thresholds for frontend error-handling behavior.

## Dependent Tasks
- **EP-TECH/us_001/task_001** — Mandatory — frontend build and CI baseline.
- **EP-011/us_056/task_001** — Recommended — shared validation behavior defines expected error handling.
- **EP-011/us_056/task_002** — Recommended — route-level booking and session flows define audit coverage.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | .github/workflows/ci.yml | Add merge-blocking validation, conflict-flow, session-timeout, and click-depth checks |
| CREATE | .github/workflows/form-quality-audit.yml | Add scheduled or reusable frontend form-quality audit workflow |
| CREATE | tools/frontend/run-form-error-audit.mjs | Verify inline field errors and submit blocking across representative forms |
| CREATE | tools/frontend/run-booking-conflict-audit.mjs | Verify SCR-005 conflict recovery preserves form data and refresh paths |
| CREATE | tools/frontend/check-navigation-depth.mjs | Audit dashboard-to-feature click paths and fail when any exceed three clicks |
| MODIFY | docs/runbooks/frontend-form-quality-gates.md | Document thresholds, route coverage, and remediation guidance |

## Implementation Plan
1. Add automated form tests that verify inline errors render beneath invalid fields and submit is blocked.
2. Add API-validation coverage to verify server-returned errors map to specific fields.
3. Add SCR-005 conflict-flow tests covering automatic refresh, manual refresh fallback, and preserved field values.
4. Add session-timeout tests for warning modal, extend-session, and expired redirect messaging.
5. Add click-depth audit coverage for dashboard-to-feature navigation paths.
6. Make the audit suite merge-blocking and document how route coverage is maintained.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       └── tasks/
│           └── EP-011/
│               └── us_056/
│                   ├── us_056.md
│                   ├── task_001_fe_shared_form_validation_and_field_error_mapping.md
│                   └── task_002_fe_booking_conflict_session_timeout_and_navigation_depth.md
├── .github/
│   └── workflows/
├── tools/
│   └── frontend/
└── docs/
    └── runbooks/
```

> us_056 needs automated guardrails so inline error placement and recovery flows do not regress after future navigation or form changes.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | .github/workflows/ci.yml | Add merge-blocking form, conflict, timeout, and navigation-depth audits |
| CREATE | .github/workflows/form-quality-audit.yml | Add scheduled and reusable form-quality audit workflow |
| CREATE | tools/frontend/run-form-error-audit.mjs | Validate inline field errors and blocked submit behavior |
| CREATE | tools/frontend/run-booking-conflict-audit.mjs | Validate preserved form data and refresh behavior on SCR-005 conflicts |
| CREATE | tools/frontend/check-navigation-depth.mjs | Validate dashboard-to-feature paths stay within three clicks |
| MODIFY | docs/runbooks/frontend-form-quality-gates.md | Document form-quality gate coverage and triage workflow |

## External References
- https://playwright.dev/docs/test-assertions
- https://playwright.dev/docs/best-practices
- https://developer.mozilla.org/en-US/docs/Web/API/Window/sessionStorage

## Build Commands
```bash
cd app
npm install
npm run build
```

## Implementation Validation Strategy
- [ ] CI fails when inline form errors stop rendering beneath the correct field.
- [ ] CI covers server-returned validation error mapping to specific fields.
- [ ] CI covers SCR-005 conflict recovery, preserved values, and manual refresh fallback.
- [ ] CI covers session-timeout warning, extend-session, and expired redirect messaging.
- [ ] CI fails when dashboard-to-feature paths exceed three clicks.
- [ ] Scheduled form-quality audit workflow runs successfully.
- [ ] Runbook documents thresholds, covered routes, and maintenance expectations.

## Implementation Checklist
- [ ] Add inline form-error and submit-blocking audit coverage
- [ ] Add server-validation field-mapping coverage
- [ ] Add SCR-005 conflict recovery audit coverage
- [ ] Add session-timeout warning and expiry audit coverage
- [ ] Add dashboard navigation click-depth audit coverage
- [ ] Add scheduled workflow and runbook for frontend form-quality gates