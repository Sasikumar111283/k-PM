---
title: "Task 002 – Staff Dashboard Risk Badges and Auto-Refresh Experience"
task_id: "task_002"
story_id: "us_025"
epic: "EP-003"
layer: "Frontend"
status: "Not Started"
estimated_effort_hours: 6
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_025 — High-Risk Appointment Flag on Staff Dashboard
- **Story Location:** .propel/context/tasks/EP-003/us_025/us_025.md
- **Acceptance Criteria:**
  - AC-1: `High` risk renders red badge with warning icon and `High Risk` text.
  - AC-2: `Medium` risk renders amber badge with medium indicator icon and `Medium Risk` text.
  - AC-3: `Low` risk renders green badge with check indicator icon and `Low Risk` text.
  - AC-4: High-risk reminder behavior is surfaced through UI status/log fields where available.
  - AC-5: Staff slot/appointment display auto-refreshes within 30 seconds without manual reload.
- **Requirement Tags:** FR-023, NFR-002, UXR-402, UXR-205, UXR-502
- **Edge Cases:**
  - Null risk value renders `Pending` in neutral style with text label.
  - Refresh failures show non-blocking error notice while retaining last known appointment list.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-013-staff-dashboard.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-013 |
| **UXR Requirements** | UXR-402, UXR-205, UXR-502 |
| **Design Tokens** | .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens, .propel/context/docs/designsystem.md#47-badge, .propel/context/docs/designsystem.md#48-toast--alerts |

> SCR-013 requires risk communication by color plus icon plus text label and periodic refresh behavior.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe (default, loading, empty, error, conflict)
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run /analyze-ux after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + staff dashboard context/store | React 18 |
| Backend Dependency | ASP.NET Core staff dashboard APIs | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Auto Refresh | Timed polling / realtime equivalent | Project standard |
| Mobile | Responsive web | 320px+ |

> Extend existing SCR-013 tables/cards and avoid introducing a separate dashboard page.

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
Implement SCR-013 risk indicators and refresh behavior so staff can quickly identify high-risk appointments and see up-to-date slot changes without manual reload. The UI must satisfy accessibility constraints by combining color, icon, and text for every risk state and preserving usability during transient refresh failures.

This task consumes risk and refresh contracts from task_001.

## Dependent Tasks
- **EP-003/us_024/task_001** — Mandatory — risk score/level persistence on appointments.
- **EP-003/us_025/task_001** — Mandatory — high-risk reminder policy and refresh contracts.
- **EP-TECH/us_001/task_001** — Mandatory — staff routing and shared app shell.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/pages/staff/StaffDashboardPage.tsx | Add risk badge rendering and 30-second refresh loop |
| CREATE | app/src/components/staff/RiskLevelBadge.tsx | Encapsulate high/medium/low/pending badge styles with icon+text |
| CREATE | app/src/services/staffDashboardApi.ts | Fetch staff appointments/slots with risk metadata |
| CREATE | app/src/types/staffDashboard.ts | Define risk and refresh payload contracts |
| MODIFY | app/src/hooks/useAutoRefresh.ts | Support staff dashboard 30-second refresh cadence |
| MODIFY | app/src/context/StaffDashboardContext.tsx | Preserve last-known data on refresh failures |
| MODIFY | app/src/components/common/ErrorBanner.tsx | Show non-blocking refresh failure notice |
| MODIFY | app/src/components/common/TableRowAppointment.tsx | Display risk badge in appointment rows |

## Implementation Plan
1. Add staff dashboard API/types for appointment risk and slot freshness metadata.
2. Implement `RiskLevelBadge` component with explicit text/icon semantics for all risk states.
3. Integrate badges into SCR-013 rows/cards and include `Pending` fallback for null values.
4. Add auto-refresh polling loop at 30-second interval for slot/appointment data.
5. Preserve last successful payload during refresh errors and show dismissible non-blocking warning.
6. Ensure high-risk items remain visually prominent and accessible at all breakpoints.
7. Verify reminder-related status indicators if exposed by backend response.
8. Sequential execution checklist:
   - Add contracts and API integration.
   - Build risk badge component and row integration.
   - Add timed refresh and failure handling.
   - Validate wireframe and accessibility alignment.
   - Validate responsive behavior.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── designsystem.md
│       │   └── figma_spec.md
│       ├── tasks/
│       │   └── EP-003/
│       │       ├── us_024/
│       │       │   └── task_001_be_no_show_risk_scoring_pipeline.md
│       │       └── us_025/
│       │           ├── task_001_be_high_risk_reminder_policy_and_slot_refresh_contracts.md
│       │           └── us_025.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-013-staff-dashboard.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes SCR-013 base appointment list exists and can be extended with risk badges.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/staff/StaffDashboardPage.tsx | Add risk-aware row rendering and refresh orchestration |
| CREATE | app/src/components/staff/RiskLevelBadge.tsx | Implement accessible color+icon+text risk badges |
| CREATE | app/src/services/staffDashboardApi.ts | Add staff dashboard risk/slot refresh API client |
| CREATE | app/src/types/staffDashboard.ts | Define risk level and refresh data contracts |
| MODIFY | app/src/hooks/useAutoRefresh.ts | Add/adjust 30-second dashboard polling behavior |
| MODIFY | app/src/context/StaffDashboardContext.tsx | Retain stale-safe data on refresh errors |
| MODIFY | app/src/components/common/ErrorBanner.tsx | Render non-blocking refresh warnings |
| MODIFY | app/src/components/common/TableRowAppointment.tsx | Embed `RiskLevelBadge` in appointment row UI |

## External References
- https://react.dev/learn/rendering-lists
- https://react.dev/reference/react/useEffect
- https://www.w3.org/WAI/WCAG22/quickref/

## Build Commands
```bash
cd app
npm install
npm run build
npm run lint
```

## Implementation Validation Strategy
- [ ] npm run build succeeds for SPA
- [ ] High, Medium, Low risk badges render with correct color, icon, and text labels
- [ ] Null risk values render as `Pending` in neutral style
- [ ] SCR-013 auto-refresh updates data within 30 seconds without manual reload
- [ ] Refresh failures show non-blocking warning while preserving last known data
- [ ] Badge rendering remains accessible and readable at key breakpoints
- [ ] Visual comparison completed at 375px, 768px, and 1440px
- [ ] /analyze-ux executed after implementation

## Implementation Checklist
- [ ] Add staff dashboard risk contracts and API integration
- [ ] Create `RiskLevelBadge` component with accessible semantics
- [ ] Integrate risk badges into staff appointment list rows
- [ ] Implement 30-second auto-refresh behavior
- [ ] Add non-blocking refresh error handling with stale data retention
- [ ] Implement `Pending` risk fallback state rendering
- [ ] Validate SCR-013 wireframe and design token alignment
- [ ] Validate responsiveness and accessibility behavior
