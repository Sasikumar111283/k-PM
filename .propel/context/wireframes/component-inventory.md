---
title: "Component Inventory – Unified Patient Access & Clinical Intelligence Platform"
version: "1.0"
date: "2026-05-06"
status: "Draft"
source: ".propel/context/docs/figma_spec.md Section 10, designsystem.md"
template: "component-inventory-template"
---

# Component Inventory – UPACI Platform

## Summary

| Category | Component Count | Variants |
|----------|----------------|---------|
| Actions | 4 | 20+ |
| Inputs | 9 | 30+ |
| Navigation | 8 | 15+ |
| Content | 12 | 20+ |
| Badges & Chips | 7 | 18+ |
| Feedback | 9 | 15+ |
| Data Visualization | 3 | 6+ |
| **Total** | **52** | **120+** |

---

## 1. Actions

| Component | Naming (C/) | Variants | Screens Used | Interactive States | Responsive |
|-----------|------------|---------|--------------|-------------------|------------|
| Button | `C/Actions/Button` | Primary · Secondary · Ghost · Danger × S/M/L | All | Default · Hover · Focus · Active · Disabled · Loading (spinner) | Full-width on mobile |
| IconButton | `C/Actions/IconButton` | S/M/L | SCR-015, SCR-017, SCR-018 | Default · Hover · Focus · Active · Disabled | 44×44px min |
| Link | `C/Actions/Link` | Default · Visited · Inline | All | Default · Hover · Focus | Inline |
| ToggleLink | `C/Actions/ToggleLink` | AI↔Manual toggle | SCR-008, SCR-009 | Active · Inactive | Full-width on mobile |

---

## 2. Inputs

| Component | Naming (C/) | Variants | Screens Used | Interactive States | Responsive |
|-----------|------------|---------|--------------|-------------------|------------|
| TextField | `C/Inputs/TextField` | S/M/L | SCR-001, SCR-003, SCR-005, SCR-009, SCR-011, SCR-014, SCR-020, SCR-021 | Default · Focus · Error · Disabled | Full-width |
| PasswordField | `C/Inputs/PasswordField` | M/L with show/hide toggle | SCR-001, SCR-003 | Default · Focus · Error | Full-width |
| Select | `C/Inputs/Select` | M/L | SCR-005, SCR-009, SCR-011, SCR-014, SCR-020, SCR-021 | Default · Open · Focus · Error · Disabled | Full-width |
| DatePicker | `C/Inputs/DatePicker` | Calendar popover | SCR-005, SCR-014 | Default · Open · Focus · Disabled | Full-width; native on mobile |
| Textarea | `C/Inputs/Textarea` | Resizable / Fixed | SCR-009, SCR-021 | Default · Focus · Error | Full-width |
| Checkbox | `C/Inputs/Checkbox` | Single · In group | SCR-009 | Unchecked · Checked · Indeterminate · Focus · Disabled | — |
| CheckboxGroup | `C/Inputs/CheckboxGroup` | Vertical · Horizontal | SCR-009 | — | Stack on mobile |
| Toggle | `C/Inputs/Toggle` | M/L | SCR-014, SCR-020, SCR-021 | On · Off · Focus · Disabled | — |
| FileUpload | `C/Inputs/FileUpload` | Drag-drop zone + button fallback | SCR-010 | Default · Drag-active · Uploading · Success · Error | Full-width; button-only on mobile |

---

## 3. Navigation

| Component | Naming (C/) | Variants | Screens Used | Interactive States | Responsive |
|-----------|------------|---------|--------------|-------------------|------------|
| AppShell | `C/Navigation/AppShell` | Patient · Staff · Admin | All authenticated | — | Sidebar→Bottom nav (mobile) |
| Sidebar | `C/Navigation/Sidebar` | Patient · Staff · Admin | All authenticated | Nav item active/hover | Overlay on tablet; hidden on mobile |
| Header | `C/Navigation/Header` | Public · Authenticated | All | — | Persistent |
| Breadcrumb | `C/Navigation/Breadcrumb` | Default | SCR-005, SCR-008, SCR-009 | Link hover/focus | Hidden on mobile (stepper replaces) |
| Tabs | `C/Navigation/Tabs` | Underline · Pill | SCR-017, SCR-018 | Active · Hover · Focus | Scrollable on mobile |
| StepIndicator | `C/Navigation/StepIndicator` | 5-step horizontal | SCR-005 | Active · Complete · Upcoming | Dots-only on mobile |
| Pagination | `C/Navigation/Pagination` | Default | SCR-018, SCR-022 | Page active · Prev/Next disabled | Compact on mobile |
| BottomNav | `C/Navigation/BottomNav` | Patient (4 items) | SCR-004–SCR-012 (mobile) | Active · Default | Mobile only (< 768px) |

---

## 4. Content

| Component | Naming (C/) | Variants | Screens Used | Notes | Responsive |
|-----------|------------|---------|--------------|-------|------------|
| Card | `C/Content/Card` | Default · Hover | SCR-004, SCR-006, SCR-012 | Base card shell | Full-width on mobile |
| AppointmentCard | `C/Content/AppointmentCard` | Upcoming · Past · Cancelled | SCR-004, SCR-007 | Includes date block + risk badge + actions | Stack on mobile |
| CodeSuggestionCard | `C/Content/CodeSuggestionCard` | Pending · Accepted · Rejected · Substituted | SCR-018 | Source citation MUST appear before action buttons (UXR-103) | Full-width |
| DataPointCard | `C/Content/DataPointCard` | Default · Conflict-highlighted | SCR-017 | AI/Confirmed badge overlay | Full-width |
| WaitlistCard | `C/Content/WaitlistCard` | Active · Fulfilled | SCR-012 | Position indicator | Full-width |
| QueueListItem | `C/Content/QueueListItem` | Default · Arrived · High-Risk | SCR-015 | Drag handle + keyboard arrows | Full-width |
| DataTable | `C/Content/DataTable` | Sortable · Filterable | SCR-013, SCR-019, SCR-022 | Horizontal scroll on mobile | Responsive scroll |
| DefinitionList | `C/Content/DefinitionList` | 2-col | SCR-016 | Term/value pairs | Stack on mobile |
| MetricCard | `C/Content/MetricCard` | Large number + trend | SCR-023 | Agreement rate display | Full-width on mobile |
| ChatBubble | `C/Content/ChatBubble` | Patient (right) · AI (left) · System (center) | SCR-008 | ARIA live region on container (UXR-204) | Full-width |
| SourceCitation | `C/Content/SourceCitation` | Default | SCR-018 | Filename + page + snippet blockquote | Full-width |
| CalendarGrid | `C/Content/CalendarGrid` | Available · Booked · Selected | SCR-005 | Touch-friendly cells (44×44px) | Horizontal scroll on mobile |

---

## 5. Badges & Chips

| Component | Naming (C/) | Variants | Screens Used | Accessibility |
|-----------|------------|---------|--------------|---------------|
| RiskBadge | `C/Badges/RiskBadge` | High (red+⚠) · Medium (amber+●) · Low (green+✓) | SCR-013, SCR-016 | Color + icon + text (UXR-205) |
| StatusBadge | `C/Badges/StatusBadge` | Draft · Confirmed · Arrived · Completed · Cancelled | SCR-007, SCR-016 | Color + text |
| AiBadge | `C/Badges/AiBadge` | AI (blue) · Confirmed (green) · Pending (grey) | SCR-008, SCR-017, SCR-018 | Color + icon (UXR-403) |
| ConfirmedBadge | `C/Badges/ConfirmedBadge` | ✓ green | SCR-008, SCR-009, SCR-017 | Color + icon |
| InsuranceStatusChip | `C/Badges/InsuranceStatusChip` | Verified · Unverified · Not Found | SCR-005, SCR-016 | Color + text |
| FilterChip | `C/Badges/FilterChip` | Active · Inactive | SCR-013, SCR-019, SCR-022 | Active state persists on keyboard focus |
| ProcessingStatusBadge | `C/Badges/ProcessingStatusBadge` | Queued · Processing · Completed · Failed | SCR-010 | Color + text + icon |

---

## 6. Feedback

| Component | Naming (C/) | Variants | Screens Used | Behavior |
|-----------|------------|---------|--------------|---------|
| Modal | `C/Feedback/Modal` | Default (480px) · Wide (640px) | All | Focus trap; ESC closes non-destructive; `role="dialog"` |
| AlertBanner | `C/Feedback/AlertBanner` | Info · Success · Warning · Critical | All | Critical: persistent; Success: auto-dismiss 4s; `role="alert"` |
| Toast | `C/Feedback/Toast` | Success · Info · Warning · Error | All | Success/Info: auto-dismiss 4s; Error: persistent; top-right stack |
| ProgressBar | `C/Feedback/ProgressBar` | Determinate · Indeterminate | SCR-010 | `role="progressbar"` with `aria-valuenow` |
| Skeleton | `C/Feedback/Skeleton` | Text · Card · Table · Full-page | All data screens | Shimmer animation; appears within 200ms (UXR-501) |
| TypingIndicator | `C/Feedback/TypingIndicator` | 3-dot animated | SCR-008 | Appears within 1s of patient message (UXR-503) |
| EmptyState | `C/Feedback/EmptyState` | With illustration + CTA | SCR-004, SCR-007, SCR-010, SCR-012, SCR-015, SCR-017, SCR-022 | Illustration 120×120px; centered max-width 400px |
| ConfidenceBar | `C/Feedback/ConfidenceBar` | High (green) · Medium (amber) · Low (red) | SCR-018 | Bar + numeric % (UXR-404); `role="progressbar"` |
| AgreementRateMeter | `C/Feedback/AgreementRateMeter` | Circular gauge | SCR-018, SCR-023 | Updates in real-time per code review |

---

## 7. Data Visualization

| Component | Naming (C/) | Variants | Screens Used | Notes |
|-----------|------------|---------|--------------|-------|
| LineChart | `C/DataViz/LineChart` | Time series | SCR-023 | Agreement rate trend over time |
| CalendarGrid | `C/DataViz/CalendarGrid` | Slot heatmap | SCR-005 | Dual-use with Content/CalendarGrid |
| ConfidenceBar | `C/DataViz/ConfidenceBar` | Inline bar | SCR-018 | Dual-listed under Feedback |

---

## 8. Component State Matrix

| Component | Default | Hover | Focus | Active | Disabled | Loading | Error | Empty |
|-----------|---------|-------|-------|--------|----------|---------|-------|-------|
| Button | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | — | — |
| TextField | ✓ | — | ✓ | — | ✓ | — | ✓ | — |
| DataTable | ✓ | ✓ row | ✓ cell | — | — | ✓ skeleton | ✓ | ✓ empty |
| AppointmentCard | ✓ | ✓ | ✓ | — | — | ✓ skeleton | — | — |
| CodeSuggestionCard | Pending | — | ✓ | — | — | ✓ | — | — |
| Modal | ✓ | — | ✓ (trap) | — | — | ✓ | — | — |
| FileUpload | ✓ | Drag-active | ✓ | — | ✓ | ✓ progress | ✓ | — |
| RiskBadge | High/Med/Low | — | ✓ | — | — | — | — | — |

---

## 9. Responsive Behavior Summary

| Component | Desktop | Tablet | Mobile |
|-----------|---------|--------|--------|
| AppShell/Sidebar | Persistent 240px | Collapsible (hamburger) | Bottom nav bar |
| DataTable | Full columns visible | Horizontal scroll | Horizontal scroll |
| CalendarGrid | 7-column grid | 7-column grid | 3-column compact |
| StepIndicator | Full text labels | Short labels | Dots only |
| Modal | Centered, 480px max | Centered, 90% width | Full-screen bottom sheet |
| QueueListItem | Full drag-drop | Up/down arrows | Tap reorder |
| FileUpload | Drag-drop zone | Drag-drop zone | Button only |
| ChatBubble | 80% max-width | 85% max-width | 90% max-width |
