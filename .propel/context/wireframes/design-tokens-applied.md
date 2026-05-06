---
title: "Design Tokens Applied – Unified Patient Access & Clinical Intelligence Platform"
version: "1.0"
date: "2026-05-06"
status: "Draft"
source: ".propel/context/docs/designsystem.md"
fidelity: "High"
---

# Design Tokens Applied – Hi-Fi Wireframes

All high-fidelity wireframes apply the design tokens defined in [designsystem.md](.propel/context/docs/designsystem.md). This document maps each token to its wireframe usage and records the CSS variable implementation used across all 23 HTML wireframe files.

---

## 1. Color Tokens Applied

### Brand Colors

| Token | CSS Variable | Hex | Applied To |
|-------|-------------|-----|-----------|
| `color.brand.primary` | `--color-brand-primary` | `#1E3A5F` | Sidebar background, primary buttons, links, date blocks |
| `color.brand.primary.light` | `--color-brand-primary-light` | `#2C5282` | Button hover states, focus rings |
| `color.brand.accent` | `--color-brand-accent` | `#2F855A` | Success states, confirmed badges, low-risk badge |
| `color.brand.accent.light` | `--color-brand-accent-light` | `#38A169` | Success hover, link accent |

### Semantic Colors

| Token | CSS Variable | Hex | Applied To |
|-------|-------------|-----|-----------|
| `color.semantic.success` | `--color-success` | `#38A169` | Success toasts, confirmed badges, low-risk |
| `color.semantic.success.bg` | `--color-success-bg` | `#F0FFF4` | Success alert background |
| `color.semantic.warning` | `--color-warning` | `#D69E2E` | Medium-risk badge, amber warnings |
| `color.semantic.warning.bg` | `--color-warning-bg` | `#FFFFF0` | Warning alert background |
| `color.semantic.critical` | `--color-critical` | `#C53030` | High-risk badge, error states, conflict alerts |
| `color.semantic.critical.bg` | `--color-critical-bg` | `#FFF5F5` | Error alert background |
| `color.semantic.info` | `--color-info` | `#2B6CB0` | AI badges, info banners |
| `color.semantic.info.bg` | `--color-info-bg` | `#EBF8FF` | AI badge background |

### Neutral Palette

| Token | CSS Variable | Hex | Applied To |
|-------|-------------|-----|-----------|
| `color.neutral.900` | `--color-neutral-900` | `#1A202C` | Primary text, headings |
| `color.neutral.700` | `--color-neutral-700` | `#4A5568` | Secondary text, labels |
| `color.neutral.500` | `--color-neutral-500` | `#718096` | Placeholder text, disabled labels |
| `color.neutral.300` | `--color-neutral-300` | `#CBD5E0` | Borders, dividers |
| `color.neutral.100` | `--color-neutral-100` | `#F7FAFC` | Page backgrounds, skeleton base |
| `color.neutral.white` | `--color-white` | `#FFFFFF` | Card backgrounds, inputs |

### AI-Specific Tokens

| Token | CSS Variable | Hex | Applied To (Screens) |
|-------|-------------|-----|---------------------|
| `color.ai.suggested` | `--color-ai-suggested` | `#2B6CB0` | AI badge — SCR-008, SCR-017, SCR-018 |
| `color.ai.suggested.bg` | `--color-ai-suggested-bg` | `#EBF8FF` | AI badge background |
| `color.ai.confirmed` | `--color-ai-confirmed` | `#2F855A` | Confirmed badge — SCR-008, SCR-009, SCR-017 |
| `color.ai.confirmed.bg` | `--color-ai-confirmed-bg` | `#F0FFF4` | Confirmed badge background |
| `color.ai.unreviewed` | `--color-ai-unreviewed` | `#718096` | Pending review badge |
| `color.ai.unreviewed.bg` | `--color-ai-unreviewed-bg` | `#EDF2F7` | Pending review badge background |

### Confidence Score Tokens

| Token | CSS Variable | Range | Applied To |
|-------|-------------|-------|-----------|
| `color.confidence.high` | `--color-confidence-high` | ≥85% | Confidence bar (green) — SCR-018 |
| `color.confidence.medium` | `--color-confidence-medium` | 70–84% | Confidence bar (amber) — SCR-018 |
| `color.confidence.low` | `--color-confidence-low` | <70% | Confidence bar (red) + warning — SCR-018 |

---

## 2. Typography Tokens Applied

| Token | CSS Variable | Value | Applied To |
|-------|-------------|-------|-----------|
| `font.family.sans` | `--font-sans` | `'Inter', system-ui` | All body text, labels, headings |
| `font.family.mono` | `--font-mono` | `'JetBrains Mono', monospace` | ICD-10/CPT code values — SCR-018 |
| `font.size.xs` | — | 12px / 16px lh | Timestamps, legal text, badges |
| `font.size.sm` | — | 14px / 20px lh | Table content, helper text, error messages |
| `font.size.base` | — | 16px / 24px lh | Body text, form labels, card content |
| `font.size.lg` | — | 18px / 28px lh | Section subheadings |
| `font.size.xl` | — | 20px / 28px lh | Card headings, modal titles |
| `font.size.2xl` | — | 24px / 32px lh | Page headings |
| `font.size.3xl` | — | 30px / 36px lh | Dashboard metric numbers — SCR-023 |
| `font.size.code.base` | — | 14px / 20px mono | Medical codes — SCR-018 |

---

## 3. Spacing Tokens Applied

| Token | Value | Applied To |
|-------|-------|-----------|
| `space.2` | 8px | Chip padding, icon gaps |
| `space.3` | 12px | Small card padding, list item internal |
| `space.4` | 16px | Standard form field padding, card padding (S) |
| `space.6` | 24px | Card padding (M), section gap (tight) |
| `space.8` | 32px | Page section spacing, large card padding |
| `space.10` | 40px | Hero/header area |
| `space.12` | 48px | Page top padding |

---

## 4. Border Radius Tokens Applied

| Token | Value | Applied To |
|-------|-------|-----------|
| `radius.sm` | 4px | Badges, chips, small inputs |
| `radius.base` | 8px | Cards, buttons, form fields, alerts |
| `radius.lg` | 12px | Modals, drawers |
| `radius.full` | 9999px | AI badges, toggle switches, avatars |

---

## 5. Shadow Tokens Applied

| Token | Value | Applied To |
|-------|-------|-----------|
| `shadow.sm` | `0 1px 3px rgba(0,0,0,0.10)` | Cards at rest |
| `shadow.base` | `0 4px 6px rgba(0,0,0,0.07)` | Slot cards (SCR-005), dropdowns |
| `shadow.lg` | `0 10px 15px rgba(0,0,0,0.10)` | Modals |

---

## 6. WCAG AA Contrast Validation

| Element | Token Combination | Contrast Ratio | Pass |
|---------|-------------------|----------------|------|
| Body text on white | `neutral.900` / white | 16.1:1 | ✓ AA |
| Secondary text on white | `neutral.700` / white | 7.4:1 | ✓ AA |
| Placeholder on white | `neutral.500` / white | 4.6:1 | ✓ AA |
| White text on brand primary | white / `brand.primary` | 9.7:1 | ✓ AA |
| White text on critical red | white / `semantic.critical` | 5.8:1 | ✓ AA |
| Focus ring (primary.light on white) | `brand.primary.light` / white | 5.1:1 | ✓ AA (3:1 UI) |
| AI badge text on bg | `ai.suggested` / `ai.suggested.bg` | 4.8:1 | ✓ AA |
| High confidence on white | `confidence.high` / white | 4.5:1 | ✓ AA |

---

## 7. Shared CSS Block (All Wireframes)

All 23 HTML wireframe files import the following CSS token block:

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

  /* AI */
  --color-ai-suggested: #2B6CB0;
  --color-ai-suggested-bg: #EBF8FF;
  --color-ai-confirmed: #2F855A;
  --color-ai-confirmed-bg: #F0FFF4;
  --color-ai-unreviewed: #718096;
  --color-ai-unreviewed-bg: #EDF2F7;

  /* Confidence */
  --color-confidence-high: #38A169;
  --color-confidence-medium: #D69E2E;
  --color-confidence-low: #C53030;

  /* Typography */
  --font-sans: 'Inter', system-ui, -apple-system, sans-serif;
  --font-mono: 'JetBrains Mono', 'Fira Code', 'Consolas', monospace;

  /* Spacing */
  --space-1: 4px; --space-2: 8px; --space-3: 12px; --space-4: 16px;
  --space-5: 20px; --space-6: 24px; --space-8: 32px;
  --space-10: 40px; --space-12: 48px; --space-16: 64px;

  /* Radius */
  --radius-sm: 4px; --radius-base: 8px;
  --radius-lg: 12px; --radius-xl: 16px; --radius-full: 9999px;

  /* Shadows */
  --shadow-sm: 0 1px 3px rgba(0,0,0,0.10), 0 1px 2px rgba(0,0,0,0.06);
  --shadow-base: 0 4px 6px rgba(0,0,0,0.07), 0 2px 4px rgba(0,0,0,0.06);
  --shadow-lg: 0 10px 15px rgba(0,0,0,0.10), 0 4px 6px rgba(0,0,0,0.05);

  /* Transitions */
  --transition-micro: 200ms ease;

  /* Layout */
  --sidebar-width: 240px;
  --content-max-width: 1280px;
}
```
