---
title: "Design System – Unified Patient Access & Clinical Intelligence Platform"
version: "1.0"
date: "2026-05-06"
status: "Draft"
source: ".propel/context/docs/figma_spec.md, .propel/context/docs/spec.md"
---

# Design System – Unified Patient Access & Clinical Intelligence Platform

## 1. Overview

This design system defines all design tokens, component specifications, and usage guidelines for the Unified Patient Access & Clinical Intelligence (UPACI) Platform. It is the single source of truth for all visual and interaction decisions in the React 18 SPA frontend.

**Design Philosophy**: Clinical clarity over decorative complexity. Every design decision prioritizes trust, readability of medical data, and operational efficiency for healthcare staff.

---

## 2. Source References

| Document | Path | Purpose |
|----------|------|---------|
| Figma Specification | `.propel/context/docs/figma_spec.md` | Screen inventory, UXR requirements |
| Requirements Spec | `.propel/context/docs/spec.md` | Persona goals, functional requirements |
| Architecture Design | `.propel/context/docs/design.md` | React 18 SPA, NFR-001 (performance), NFR-006 (security) |

---

## 3. Design Tokens

### 3.1 Color Tokens

#### Brand Palette

| Token | Hex | Usage |
|-------|-----|-------|
| `color.brand.primary` | `#1E3A5F` | Primary actions, sidebar, nav headers — deep clinical blue |
| `color.brand.primary.light` | `#2C5282` | Button hover states, focused interactive elements |
| `color.brand.accent` | `#2F855A` | Success states, confirmed data, positive indicators — clinical green |
| `color.brand.accent.light` | `#38A169` | Success hover, link accent |

#### Semantic Colors

| Token | Hex | Usage |
|-------|-----|-------|
| `color.semantic.success` | `#38A169` | Success toasts, confirmed badges, low-risk indicator |
| `color.semantic.success.bg` | `#F0FFF4` | Success alert background |
| `color.semantic.warning` | `#D69E2E` | Medium-risk indicator, amber warnings |
| `color.semantic.warning.bg` | `#FFFFF0` | Warning alert background |
| `color.semantic.critical` | `#C53030` | High-risk appointments, critical conflict alerts, error states |
| `color.semantic.critical.bg` | `#FFF5F5` | Error alert background |
| `color.semantic.info` | `#2B6CB0` | Info banners, AI-sourced data badges |
| `color.semantic.info.bg` | `#EBF8FF` | Info alert background |

#### Neutral Palette

| Token | Hex | Usage |
|-------|-----|-------|
| `color.neutral.900` | `#1A202C` | Primary text, headings |
| `color.neutral.700` | `#4A5568` | Secondary text, labels |
| `color.neutral.500` | `#718096` | Placeholder text, disabled labels |
| `color.neutral.300` | `#CBD5E0` | Borders, dividers |
| `color.neutral.100` | `#F7FAFC` | Page backgrounds |
| `color.neutral.white` | `#FFFFFF` | Card backgrounds, input backgrounds |

#### AI-Specific Tokens

| Token | Hex | Usage |
|-------|-----|-------|
| `color.ai.unreviewed` | `#718096` | Unreviewed AI suggestion chip (grey) |
| `color.ai.unreviewed.bg` | `#EDF2F7` | Unreviewed chip background |
| `color.ai.suggested` | `#2B6CB0` | AI-sourced data badge (blue) |
| `color.ai.suggested.bg` | `#EBF8FF` | AI badge background |
| `color.ai.confirmed` | `#2F855A` | Human-confirmed data badge (green) |
| `color.ai.confirmed.bg` | `#F0FFF4` | Confirmed badge background |

#### Confidence Score Colors

| Token | Range | Hex | Usage |
|-------|-------|-----|-------|
| `color.confidence.high` | ≥85% | `#38A169` | High confidence — green bar |
| `color.confidence.medium` | 70–84% | `#D69E2E` | Medium confidence — amber bar |
| `color.confidence.low` | <70% | `#C53030` | Low confidence — red bar + warning callout |

### 3.2 Typography Tokens

#### Font Families

| Token | Value | Usage |
|-------|-------|-------|
| `font.family.sans` | `'Inter', system-ui, -apple-system, sans-serif` | All UI text |
| `font.family.mono` | `'JetBrains Mono', 'Fira Code', 'Consolas', monospace` | Medical codes (ICD-10, CPT), audit log entries, timestamps |

#### Type Scale

| Token | Size | Line Height | Weight | Usage |
|-------|------|-------------|--------|-------|
| `font.size.xs` | 12px | 16px | 400 | Legal/disclaimer text, timestamps |
| `font.size.sm` | 14px | 20px | 400 | Body text secondary, table content |
| `font.size.base` | 16px | 24px | 400 | Body text primary, form labels |
| `font.size.lg` | 18px | 28px | 500 | Section subheadings |
| `font.size.xl` | 20px | 28px | 600 | Card headings, modal titles |
| `font.size.2xl` | 24px | 32px | 700 | Page headings |
| `font.size.3xl` | 30px | 36px | 700 | Dashboard metric numbers |
| `font.size.code.sm` | 13px | 20px | 400 | ICD-10 / CPT code values (mono) |
| `font.size.code.base` | 14px | 20px | 500 | Medical code primary display |

### 3.3 Spacing Tokens

**Base unit**: 4px

| Token | Value | Usage |
|-------|-------|-------|
| `space.1` | 4px | Icon padding, tight gaps |
| `space.2` | 8px | Input internal padding, chip padding |
| `space.3` | 12px | List item padding, small card padding |
| `space.4` | 16px | Standard content padding |
| `space.5` | 20px | Form field gap |
| `space.6` | 24px | Card padding, section gap |
| `space.8` | 32px | Page section spacing |
| `space.10` | 40px | Large section gaps |
| `space.12` | 48px | Page top padding |
| `space.16` | 64px | Hero section spacing |

### 3.4 Border Radius Tokens

| Token | Value | Usage |
|-------|-------|-------|
| `radius.sm` | 4px | Chips, badges, small inputs |
| `radius.base` | 8px | Cards, buttons, form fields |
| `radius.lg` | 12px | Modals, drawers, large cards |
| `radius.xl` | 16px | Feature cards |
| `radius.full` | 9999px | Avatar, pills, toggle switches |

### 3.5 Elevation / Shadow Tokens

| Token | Value | Usage |
|-------|-------|-------|
| `shadow.xs` | `0 1px 2px rgba(0,0,0,0.05)` | Inline inputs on focus |
| `shadow.sm` | `0 1px 3px rgba(0,0,0,0.10), 0 1px 2px rgba(0,0,0,0.06)` | Cards at rest |
| `shadow.base` | `0 4px 6px rgba(0,0,0,0.07), 0 2px 4px rgba(0,0,0,0.06)` | Dropdowns, slot cards |
| `shadow.lg` | `0 10px 15px rgba(0,0,0,0.10), 0 4px 6px rgba(0,0,0,0.05)` | Modals, drawers |
| `shadow.xl` | `0 20px 25px rgba(0,0,0,0.10), 0 10px 10px rgba(0,0,0,0.04)` | Full-screen overlays |

### 3.6 Grid & Layout Tokens

| Token | Value | Usage |
|-------|-------|-------|
| `grid.columns.desktop` | 12 columns | 1024px+ layouts |
| `grid.columns.tablet` | 8 columns | 768px layouts |
| `grid.columns.mobile` | 4 columns | 320px+ layouts |
| `grid.gutter.desktop` | 24px | Column gutter desktop |
| `grid.gutter.tablet` | 16px | Column gutter tablet |
| `grid.gutter.mobile` | 16px | Column gutter mobile |
| `grid.margin.desktop` | 32px | Page margin desktop |
| `grid.margin.tablet` | 24px | Page margin tablet |
| `grid.margin.mobile` | 16px | Page margin mobile |
| `layout.sidebar.width` | 240px | Left sidebar width (desktop) |
| `layout.content.maxWidth` | 1280px | Max content width |

---

## 4. Component Specifications

### 4.1 Button

| Variant | Background | Text | Border | Hover | Disabled |
|---------|-----------|------|--------|-------|----------|
| Primary | `color.brand.primary` | white | none | `color.brand.primary.light` | opacity 40% |
| Secondary | white | `color.brand.primary` | `color.brand.primary` (1px) | `color.brand.primary` bg 8% opacity | opacity 40% |
| Ghost | transparent | `color.brand.primary` | none | bg 6% opacity | opacity 40% |
| Danger | `color.semantic.critical` | white | none | darker 10% | opacity 40% |

**Sizes:**

| Size | Height | Padding (H) | Font Size |
|------|--------|-------------|-----------|
| S | 32px | 12px | `font.size.sm` |
| M | 40px | 16px | `font.size.base` |
| L | 48px | 20px | `font.size.lg` |

**States**: Default · Hover · Focus (ring 2px `color.brand.primary.light` + 2px offset) · Active · Disabled · Loading (spinner replaces label)

**Touch target**: Minimum 44×44px on mobile (padding added if component smaller)

---

### 4.2 TextField

**Anatomy**: Label (above) → Input field → Helper text / Error message (below)

| State | Border | Label Color | Helper Color |
|-------|--------|-------------|--------------|
| Default | `color.neutral.300` (1px) | `color.neutral.700` | `color.neutral.500` |
| Focus | `color.brand.primary` (2px) | `color.brand.primary` | `color.neutral.500` |
| Error | `color.semantic.critical` (2px) | `color.semantic.critical` | `color.semantic.critical` |
| Disabled | `color.neutral.100` bg | `color.neutral.500` | — |

- **Label**: Always visible above the input; `font.size.sm`, `font.weight.500`
- **Placeholder**: `color.neutral.500` only when field is empty
- **Error message**: Inline below field, prefixed with ⚠ icon; `font.size.sm`
- **Height**: 40px (M size); 36px (S); 48px (L)

---

### 4.3 Risk Badge

**Purpose**: Communicate appointment no-show risk level (UXR-205, UXR-402)

| Level | Background | Text Color | Icon | Label |
|-------|-----------|------------|------|-------|
| High | `color.semantic.critical` | white | ⚠ | "High Risk" |
| Medium | `color.semantic.warning` | `color.neutral.900` | ● | "Medium Risk" |
| Low | `color.semantic.success` | white | ✓ | "Low Risk" |

- **Anatomy**: [Icon] [Label Text]
- **Border radius**: `radius.sm`
- **Padding**: `space.1` vertical, `space.2` horizontal
- **Font**: `font.size.sm`, `font.weight.600`
- **ARIA**: `role="status"`, `aria-label="Risk level: [High/Medium/Low]"`

---

### 4.4 AI Data Badges (UXR-403)

**Purpose**: Distinguish AI-extracted data from human-confirmed data in 360° view and intake.

| State | Token | Background | Border | Label |
|-------|-------|-----------|--------|-------|
| AI Suggested (Unreviewed) | `color.ai.suggested` | `color.ai.suggested.bg` | 1px `color.ai.suggested` | "AI" |
| Human Confirmed | `color.ai.confirmed` | `color.ai.confirmed.bg` | 1px `color.ai.confirmed` | ✓ |
| Pending Review | `color.ai.unreviewed` | `color.ai.unreviewed.bg` | 1px `color.ai.unreviewed` | ⏱ |

- **Shape**: Pill / `radius.full`
- **Font**: `font.size.xs`, `font.weight.600`
- **ARIA**: `aria-label="[AI suggested / Staff confirmed / Pending review]"`

---

### 4.5 Confidence Bar (UXR-404)

**Purpose**: Display AI confidence score for medical code suggestions with color + numeric indicator.

**Anatomy**: [Colored bar (fill %)] [Numeric %] [Low confidence warning icon if <70%]

| Confidence | Color Token | Bar Fill | Behavior |
|-----------|------------|----------|----------|
| ≥85% | `color.confidence.high` | [Score]% width | None |
| 70–84% | `color.confidence.medium` | [Score]% width | None |
| <70% | `color.confidence.low` | [Score]% width | ⚠ icon + tooltip: "Low confidence – verify carefully" |

- **Bar height**: 6px; `radius.full`
- **Bar background**: `color.neutral.100`
- **Numeric**: `font.size.sm`, `font.weight.600`, same color as bar
- **ARIA**: `role="progressbar"`, `aria-valuenow="[score]"`, `aria-label="Confidence: [score]%"`

---

### 4.6 Appointment Card (Patient Dashboard)

**Anatomy**: Date/Time block | Appointment Type | Status Badge | Risk Badge | Action Button(s)

| Element | Token | Notes |
|---------|-------|-------|
| Card background | `color.neutral.white` | `shadow.sm` at rest |
| Date block | `color.brand.primary` bg, white text | Left accent strip |
| Type label | `font.size.base`, `color.neutral.900` | |
| Status badge | Matches appointment status colors | Draft/Confirmed/Arrived/Completed/Cancelled |
| Risk badge | `RiskBadge` component | Visible to Patient only for context |

---

### 4.7 Code Suggestion Card (Trust-First — SCR-018, UXR-103)

**Critical UX Constraint**: Source citation and extracted text snippet MUST render before action buttons are visible (UXR-103).

**Anatomy (top-to-bottom)**:
1. Code value (monospace) + Description
2. Code type chip (ICD-10 | CPT)
3. Confidence bar with percentage
4. Source document reference (filename + page)
5. Extracted text snippet (blockquote style)
6. Action buttons: [✓ Accept] [✗ Reject] [⇄ Substitute]

**States**:
- **Pending**: Full card visible with all elements
- **Accepted**: Card collapses to summary row with ✓ icon, green left border
- **Rejected**: Card collapses to summary row with ✗ icon, red left border, optional reason
- **Substituted**: Card collapses to summary row with ⇄ icon, showing staff code

---

### 4.8 Chat Bubble (AI Intake — SCR-008)

**Anatomy**: Avatar | Bubble text | AI badge (for AI messages) | Confidence indicators (for extracted items)

| Sender | Alignment | Background | Text Color |
|--------|-----------|-----------|------------|
| Patient | Right | `color.brand.primary` | white |
| AI | Left | `color.neutral.100` | `color.neutral.900` |
| System | Center | `color.semantic.info.bg` | `color.semantic.info` |

- **Max width**: 80% of chat container
- **Border radius**: `radius.lg` with directional tail
- **ARIA**: `aria-live="polite"` on chat container; each new AI message announced
- **Typing indicator**: Three animated dots in AI bubble background

---

### 4.9 Empty State

**Anatomy**: Illustration (flat SVG) | Heading | Description | CTA button (optional)

| Context | Illustration | Heading | CTA |
|---------|-------------|---------|-----|
| No appointments | Calendar with plus | "No appointments yet" | "Book Appointment" |
| No documents | Upload cloud | "No documents uploaded" | "Upload Documents" |
| No queue entries | Queue icon | "No patients in queue" | "Add Walk-In" |
| No audit logs | Shield icon | "No audit events match filters" | "Clear Filters" |
| 360° view empty | Profile outline | "Upload documents to generate patient view" | "Upload Documents" |

- **Max width**: 400px centered
- **Illustration size**: 120×120px
- **Heading**: `font.size.xl`, `color.neutral.700`
- **Description**: `font.size.base`, `color.neutral.500`

---

### 4.10 Modal

**Anatomy**: Backdrop (dim) | Dialog | Header (title + close ×) | Body | Footer (actions)

| Property | Value |
|----------|-------|
| Backdrop | `rgba(0,0,0,0.5)` |
| Max width | 480px (default); 640px (wide) |
| Border radius | `radius.lg` |
| Shadow | `shadow.xl` |
| Z-index | 1000 |
| Focus trap | Required — Tab cycles within modal |
| Close trigger | × button, Escape key, backdrop click (non-destructive only) |

**ARIA**: `role="dialog"`, `aria-modal="true"`, `aria-labelledby` pointing to title

---

### 4.11 Alert Banner

| Type | Background Token | Border-left Color | Icon | Dismissible |
|------|-----------------|------------------|------|-------------|
| Info | `color.semantic.info.bg` | `color.semantic.info` | ℹ | Optional |
| Success | `color.semantic.success.bg` | `color.semantic.success` | ✓ | Yes (4s auto) |
| Warning | `color.semantic.warning.bg` | `color.semantic.warning` | ⚠ | Yes |
| Critical | `color.semantic.critical.bg` | `color.semantic.critical` | ⛔ | No (must be explicitly dismissed) |

**ARIA**: `role="alert"` (critical/error); `role="status"` (success); `aria-live="assertive"` (critical)

---

### 4.12 Skeleton Loader

- **Appearance**: Animated gradient shimmer (`color.neutral.100` → `color.neutral.300` → `color.neutral.100`)
- **Animation**: 1.5s ease-in-out loop
- **Usage**: Replaces content placeholders within 200ms of data fetch initiation (UXR-501)
- **Shapes**: Rectangular (text lines), Square (avatar), Circular (icon), Card (full card)

---

## 5. Interaction Patterns

### 5.1 Loading States

| Trigger | Response | Timing |
|---------|----------|--------|
| Page navigation | Full skeleton of expected layout | Within 200ms |
| Form submission | Button enters Loading state (spinner) | Immediately on click |
| Slot calendar refresh | Calendar section shows skeleton | Within 200ms; refreshes within 30s |
| AI chat response | Typing indicator appears | Within 1s of patient message |
| Document processing | Per-document progress bar | Real-time poll updates |

### 5.2 Toast Notifications

| Type | Auto-dismiss | Position | Max visible |
|------|-------------|----------|-------------|
| Success | 4 seconds | Top-right | 3 stacked |
| Info | 6 seconds | Top-right | 3 stacked |
| Warning | Persistent | Top-right | 1 |
| Error | Persistent | Top-right | 1 |

### 5.3 Session Timeout (UXR-604)

- **Warning trigger**: 13 minutes of inactivity (2 minutes before 15-min timeout)
- **Modal content**: Countdown timer (mm:ss) + "Stay Signed In" + "Save & Sign Out"
- **"Stay Signed In"**: Resets session timer via `/api/v1/auth/refresh`
- **"Save & Sign Out"**: Persists any in-progress form draft to sessionStorage, then logs out

### 5.4 Slot Swap Notification (UXR-505)

- **Mechanism**: Polling every 60 seconds on SCR-004 and SCR-007 (no WebSocket required for Phase 1)
- **Display**: Persistent banner at top of patient dashboard + badge on "My Appointments" nav item
- **Banner content**: "Your appointment has been moved to [new date/time]. [View Details]"
- **Dismissal**: User clicks "Got It" or navigates to appointment detail

---

## 6. Accessibility Standards

### WCAG 2.2 AA Compliance

| Criterion | Requirement | Implementation |
|-----------|-------------|----------------|
| 1.4.1 Use of Color | Color must not be the only visual indicator | All badges use color + icon + text label |
| 1.4.3 Contrast (Minimum) | 4.5:1 for text; 3:1 for UI elements | All tokens validated against requirement |
| 1.4.4 Resize Text | Text resizable to 200% without loss | Fluid typography using rem units |
| 2.1.1 Keyboard | All functionality keyboard accessible | Focus trap in modals; drag handle keyboard alt |
| 2.4.7 Focus Visible | Visible focus indicator | 2px focus ring, `color.brand.primary.light`, 2px offset |
| 4.1.2 Name, Role, Value | ARIA for all custom components | ARIA roles on badges, modals, chat, table |
| 4.1.3 Status Messages | Status messages announced | `aria-live="polite"` on AI chat, toast container |

### Focus Management

- Modals: Focus moves to first interactive element on open; returns to trigger on close
- Form validation: Focus moves to first error field on submit failure
- AI chat: Focus moves to input field after AI response completes
- Multi-step booking: Focus moves to step heading when advancing

### ARIA Live Regions

| Region | Level | Content |
|--------|-------|---------|
| AI chat new messages | `polite` | New AI response text |
| Toast container | `polite` | Success/info toasts |
| Error banner | `assertive` | Critical errors |
| Slot swap notification | `polite` | Swap alert text |
| Queue position updates | `polite` | Queue change announcements |

---

## 7. Responsive Behavior

### Breakpoint Definitions

| Breakpoint | Width | Layout |
|-----------|-------|--------|
| Mobile | 320px–767px | 4-column grid; bottom navigation; stacked layout |
| Tablet | 768px–1023px | 8-column grid; hidden sidebar (hamburger); 2-column forms |
| Desktop | 1024px+ | 12-column grid; persistent sidebar (240px); full data tables |

### Navigation Adaptation

| Width | Pattern | Notes |
|-------|---------|-------|
| Desktop (1024px+) | Persistent left sidebar | Always visible; role-specific items |
| Tablet (768px) | Collapsible sidebar (hamburger) | Overlay on open |
| Mobile (<768px) | Bottom navigation bar | Max 4 icons; dashboard, appointments, profile, more |

### Staff Screens – Desktop Priority (UXR-302)

Staff queue management (SCR-015), 360° view (SCR-017), and code verification (SCR-018) are desktop-primary:
- **Desktop**: Full feature set with drag-and-drop queue, multi-column data, full code cards
- **Tablet**: Functional with reduced columns; drag handles replaced by up/down buttons
- **Mobile**: Read-only summary mode with banner: "For full access, open on a desktop browser"

---

## 8. Design Token CSS Variables Reference

```css
:root {
  /* Brand */
  --color-brand-primary: #1E3A5F;
  --color-brand-primary-light: #2C5282;
  --color-brand-accent: #2F855A;
  --color-brand-accent-light: #38A169;

  /* Semantic */
  --color-success: #38A169;
  --color-success-bg: #F0FFF4;
  --color-warning: #D69E2E;
  --color-warning-bg: #FFFFF0;
  --color-critical: #C53030;
  --color-critical-bg: #FFF5F5;
  --color-info: #2B6CB0;
  --color-info-bg: #EBF8FF;

  /* Neutrals */
  --color-neutral-900: #1A202C;
  --color-neutral-700: #4A5568;
  --color-neutral-500: #718096;
  --color-neutral-300: #CBD5E0;
  --color-neutral-100: #F7FAFC;
  --color-white: #FFFFFF;

  /* AI Tokens */
  --color-ai-suggested: #2B6CB0;
  --color-ai-suggested-bg: #EBF8FF;
  --color-ai-confirmed: #2F855A;
  --color-ai-confirmed-bg: #F0FFF4;
  --color-ai-unreviewed: #718096;
  --color-ai-unreviewed-bg: #EDF2F7;

  /* Typography */
  --font-sans: 'Inter', system-ui, -apple-system, sans-serif;
  --font-mono: 'JetBrains Mono', 'Fira Code', 'Consolas', monospace;

  /* Spacing (4px base grid) */
  --space-1: 4px;
  --space-2: 8px;
  --space-3: 12px;
  --space-4: 16px;
  --space-5: 20px;
  --space-6: 24px;
  --space-8: 32px;
  --space-10: 40px;
  --space-12: 48px;
  --space-16: 64px;

  /* Border Radius */
  --radius-sm: 4px;
  --radius-base: 8px;
  --radius-lg: 12px;
  --radius-xl: 16px;
  --radius-full: 9999px;

  /* Shadows */
  --shadow-xs: 0 1px 2px rgba(0,0,0,0.05);
  --shadow-sm: 0 1px 3px rgba(0,0,0,0.10), 0 1px 2px rgba(0,0,0,0.06);
  --shadow-base: 0 4px 6px rgba(0,0,0,0.07), 0 2px 4px rgba(0,0,0,0.06);
  --shadow-lg: 0 10px 15px rgba(0,0,0,0.10), 0 4px 6px rgba(0,0,0,0.05);
  --shadow-xl: 0 20px 25px rgba(0,0,0,0.10), 0 10px 10px rgba(0,0,0,0.04);

  /* Layout */
  --layout-sidebar-width: 240px;
  --layout-content-max-width: 1280px;
}
```

---

## 9. Figma File References

| Section | Figma Page | Status |
|---------|-----------|--------|
| Color tokens | 01_Foundations / Color tokens | Pending generation |
| Typography | 01_Foundations / Typography scale | Pending generation |
| Spacing | 01_Foundations / Spacing scale | Pending generation |
| Components | 02_Components | Pending generation |
| Screens | 04_Screens | Pending generation |
| Prototype flows | 05_Prototype | Pending generation |

*References will be updated with Figma URLs after `/generate-figma` workflow completes.*

---

## 10. Component Naming Convention

```
C/<Category>/<Name>/<Variant>/<Size>/<State>

Examples:
  C/Actions/Button/Primary/M/Default
  C/Actions/Button/Danger/L/Disabled
  C/Inputs/TextField/Error/M
  C/Badges/RiskBadge/High
  C/Feedback/AlertBanner/Critical/Persistent
  C/Content/CodeSuggestionCard/Pending
  C/Content/CodeSuggestionCard/Accepted
```

---

## 11. Healthcare-Specific Design Notes

- **PHI Display**: All PHI fields (name, DOB, phone) render with a subtle lock icon (🔒) in the header of clinical views to remind Staff they are viewing protected data
- **Audit Indicator**: A small "audit captured" chip appears briefly after Staff actions on patient records (check-in, code review) — visible for 2 seconds to confirm HIPAA audit logging is active
- **AI Attribution Footer**: All AI-generated content areas display a persistent footer: "AI suggestions generated by local clinical NLP model. Always verify against source documents."
- **Confidence Threshold Warning**: When all code suggestions for a patient have <70% confidence, an alert banner appears on SCR-018: "All suggestions are low confidence. Manual coding is recommended."
- **Drug Interaction Alert**: ClinicalConflict items of type `MedicationInteraction` with severity `Critical` render with a red pulsing border on the data point card in SCR-017 to draw immediate Staff attention
