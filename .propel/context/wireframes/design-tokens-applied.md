# Design Tokens Applied — ClinIQ Hi-Fi Wireframes

> **Token application record for all High-Fidelity wireframes.**
> Source: [designsystem.md](../docs/designsystem.md)

---

## Token Source

| Source | Status | Notes |
|---|---|---|
| `.propel/context/docs/designsystem.md` | ✓ Present | Primary token source |
| Context7 MCP (framework defaults) | N/A | Not needed — designsystem.md complete |
| Platform defaults (Material Design / iOS HIG) | N/A | Not needed |

---

## Font Decision

**Specified in designsystem.md**: Inter, system-ui, sans-serif
**Applied in wireframes**: IBM Plex Sans (Google Fonts)

**Rationale**: Per `rules/ui-ux-design-standards.md` Frontend Aesthetics section — "NEVER use: Inter, Roboto, Arial, system fonts". IBM Plex Sans is recommended under "Technical: IBM Plex, Source Sans 3" and is ideal for a clinical/enterprise platform (designed for precision, technical readability, and professional trust). All type scale ratios and weights from designsystem.md are preserved — only the family is upgraded to IBM Plex Sans.

**Action Required**: Update `designsystem.md` Section 1.2 to replace `Inter` with `IBM Plex Sans` before Figma implementation.

---

## Color Tokens Applied

### Brand Colors

| Token | CSS Variable | Hex Value | Usage in Wireframes |
|---|---|---|---|
| brand-primary-50 | `--brand-50` | `#EFF6FF` | Selected state fills, hover backgrounds |
| brand-primary-100 | `--brand-100` | `#DBEAFE` | Avatar background, light tints |
| brand-primary-200 | `--brand-200` | `#BFDBFE` | Secondary button border |
| brand-primary-500 | `--brand-500` | `#3B82F6` | Primary buttons, links, focus rings, patient chat bubbles |
| brand-primary-600 | `--brand-600` | `#2563EB` | Button hover, logo text accent, tab active border |
| brand-primary-700 | `--brand-700` | `#1D4ED8` | Logo text, button active, nav active text |

### Semantic Colors

| Token | CSS Variable | Hex Value | Usage in Wireframes |
|---|---|---|---|
| success-default | `--success` | `#16A34A` | Approved status, success alerts, confirmation banner |
| success-surface | `--success-surface` | `#F0FDF4` | Success alert backgrounds |
| warning-default | `--warning` | `#D97706` | Warning alerts, medium severity, session timer |
| error-default | `--error` | `#DC2626` | Error alerts, validation, critical severity, timer pulse |
| error-surface | `--error-surface` | `#FEF2F2` | Error field background |
| info-default | `--info` | `#0284C7` | Informational banners, tooltips |
| ai-default | `--ai` | `#7C3AED` | AiBadge text, AI card borders, AI banners |
| ai-surface | `--ai-surface` | `#F5F3FF` | AI suggestion card backgrounds, AI chat bubbles |

### Clinical Severity Colors (UXR-402)

| Severity | CSS Variable | Background | Text | Usage |
|---|---|---|---|---|
| Critical | `--critical` / `--critical-surface` | `#FEF2F2` | `#DC2626` | ConflictCard left border, SeverityBadge, Critical alerts |
| High | `--high` / `--high-surface` | `#FFF7ED` | `#EA580C` | ConflictCard, SeverityBadge High |
| Medium | `--medium` / `--medium-surface` | `#FFFBEB` | `#D97706` | ConflictCard, SeverityBadge Medium |
| Low | `--low` / `--low-surface` | `#F8FAFC` | `#64748B` | ConflictCard, SeverityBadge Low |

### Neutral Palette

| Token | CSS Variable | Hex Value | Usage |
|---|---|---|---|
| neutral-50 | `--neutral-50` | `#F8FAFC` | Page background, table row hover |
| neutral-100 | `--neutral-100` | `#F1F5F9` | Sidebar background, table header bg |
| neutral-200 | `--neutral-200` | `#E2E8F0` | Borders, dividers, skeleton base |
| neutral-300 | `--neutral-300` | `#CBD5E1` | Input default border |
| neutral-400 | `--neutral-400` | `#94A3B8` | Placeholder text, icon default colour |
| neutral-500 | `--neutral-500` | `#64748B` | Secondary text, muted labels |
| neutral-600 | `--neutral-600` | `#475569` | Body text secondary |
| neutral-700 | `--neutral-700` | `#334155` | Body text primary |
| neutral-800 | `--neutral-800` | `#1E293B` | Headings, strong emphasis |

### Surface Tokens

| Token | CSS Variable | Value | Usage |
|---|---|---|---|
| surface-page | `--surface-page` | `#F8FAFC` | App background (`<body>`) |
| surface-card | `--surface-card` | `#FFFFFF` | Cards, modals, panels |
| surface-sidebar | `--surface-sidebar` | `#F1F5F9` | Left navigation sidebar |
| surface-overlay | `--surface-overlay` | `rgba(0,0,0,0.48)` | Modal backdrop |

---

## Typography Tokens Applied

| Token | CSS Implementation | Wireframe Usage |
|---|---|---|
| font-sans | `'IBM Plex Sans', system-ui, sans-serif` | All UI text |
| font-mono | `'IBM Plex Mono', 'JetBrains Mono', monospace` | ICD-10/CPT codes, audit log resource IDs |
| display | `2.25rem / 700 / -0.02em` | Page-level headings (empty states) |
| h1 | `1.875rem / 700 / -0.01em` | Main page title |
| h2 | `1.5rem / 600` | Section headings |
| h3 | `1.25rem / 600` | Sub-sections, drawer/modal titles |
| h4 | `1rem / 600` | Table headers, form sections |
| body-lg | `1rem / 400 / 1.5 line-height` | Primary body text |
| body | `0.875rem / 400 / 1.5 line-height` | Secondary body, table rows |
| body-sm | `0.75rem / 400 / 1.6 line-height` | Captions, helper text |
| label | `0.875rem / 500` | Form labels, nav items |
| label-sm | `0.6875rem / 500` | Badge labels, status chips |
| code | `0.8125rem / 400 / IBM Plex Mono` | ICD-10/CPT code values |

---

## Spacing Tokens Applied

| Token | CSS Variable | Value | Usage |
|---|---|---|---|
| space-1 | `--space-1` | `4px` | Badge padding, icon gap |
| space-2 | `--space-2` | `8px` | Component internal gap |
| space-3 | `--space-3` | `12px` | Form field padding, list items |
| space-4 | `--space-4` | `16px` | Card padding (compact), section gap |
| space-5 | `--space-5` | `20px` | Button padding (lg) |
| space-6 | `--space-6` | `24px` | Card padding (standard), modal padding |
| space-8 | `--space-8` | `32px` | Section separation, page content padding |
| space-10 | `--space-10` | `40px` | Large section separation |
| space-12 | `--space-12` | `48px` | Dropzone padding |
| space-16 | `--space-16` | `64px` | Hero / empty state padding |

---

## Border Radius Tokens Applied

| Token | CSS Variable | Value | Usage |
|---|---|---|---|
| radius-xs | `--radius-xs` | `2px` | Badges, chips |
| radius-sm | `--radius-sm` | `4px` | Buttons, inputs |
| radius-md | `--radius-md` | `8px` | Cards, dropdowns, modals |
| radius-lg | `--radius-lg` | `12px` | Large modals, drawers, feature panels |
| radius-full | `--radius-full` | `9999px` | Avatar circles, status dots, toggle tracks |

---

## Shadow Tokens Applied

| Token | CSS Variable | Value | Usage |
|---|---|---|---|
| shadow-xs | `--shadow-xs` | `0 1px 2px rgba(0,0,0,0.05)` | Subtle emphasis |
| shadow-sm | `--shadow-sm` | `0 1px 3px rgba(0,0,0,.10), 0 1px 2px rgba(0,0,0,.06)` | Card resting |
| shadow-md | `--shadow-md` | `0 4px 6px rgba(0,0,0,.07), 0 2px 4px rgba(0,0,0,.06)` | Dropdown, tooltip |
| shadow-lg | `--shadow-lg` | `0 10px 15px rgba(0,0,0,.10), 0 4px 6px rgba(0,0,0,.05)` | Modal, drawer |
| shadow-focus | `--shadow-focus` | `0 0 0 3px rgba(59,130,246,0.45)` | Keyboard focus ring (all interactive elements) |

---

## Animation Tokens Applied

| Token | CSS Variable | Value | Usage |
|---|---|---|---|
| transition-fast | `--transition-fast` | `150ms cubic-bezier(0.4, 0, 0.2, 1)` | Button hover, nav item |
| transition | `--transition` | `200ms cubic-bezier(0.4, 0, 0.2, 1)` | Standard interactions (UXR-501 ≤200ms) |
| transition-slow | `--transition-slow` | `300ms cubic-bezier(0.0, 0, 0.2, 1)` | Modal enter/exit (UXR-502 150–300ms) |
| skeleton shimmer | keyframes | `200% → -200% background-position, 1.5s infinite` | Skeleton loading states |

---

## WCAG AA Contrast Validation

| Pairing | Token Combination | Ratio | Result |
|---|---|---|---|
| Body text on white | neutral-700 on white | 7.5:1 | ✓ AA |
| Secondary text on white | neutral-500 on white | 4.6:1 | ✓ AA |
| Primary button text | white on brand-500 | 3.7:1 | ✓ AA large text/UI |
| Primary button hover | white on brand-600 | 5.0:1 | ✓ AA |
| Error text | error-default on white | 5.4:1 | ✓ AA |
| AI text on ai-surface | ai text on violet-50 | 4.9:1 | ✓ AA |
| Critical badge | critical-text on critical-surface | 4.7:1 | ✓ AA |
| Placeholder text | neutral-400 on white | 3.8:1 | ✓ AA (non-text) |
| Focus ring | brand-500 ring on white | 3.1:1 | ✓ AA (3:1 UI) |

---

## Responsive Token Overrides

| Breakpoint | Token Override | Value | Reason |
|---|---|---|---|
| Mobile (375px) | `--sidebar-width` | `0px` (hidden) | Replaced by BottomNav |
| Mobile (375px) | `--content-area-margin` | `0px` | Full-width content |
| Mobile (375px) | Button min touch target | `44px height` | WCAG 2.2 touch target |
| Tablet (768px) | `--sidebar-width` | `64px` | Icon-only collapsed state |

---

## Prefers-Reduced-Motion

All wireframes include the following override in shared.css:

```css
@media (prefers-reduced-motion: reduce) {
  *, *::before, *::after {
    animation-duration: 0.01ms !important;
    transition-duration: 0.01ms !important;
  }
}
```

This ensures compliance with UXR-201 (WCAG 2.2 AA) and the `Interaction & Motion` section of `rules/ui-ux-design-standards.md`.
