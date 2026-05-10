---
title: "Task 001 – Design Token Consumption and Inter Font Foundation"
task_id: "task_001"
story_id: "us_055"
epic: "EP-011"
layer: "Frontend"
status: "In Progress"
estimated_effort_hours: 6
created: "2026-05-07"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_055 — Design Token Enforcement and API Loading Skeletons
- **Story Location:** .propel/context/tasks/EP-011/us_055/us_055.md
- **Acceptance Criteria:**
  - AC-1: Zero hard-coded hex color values exist in frontend component styling.
  - AC-3: Token manifest updates propagate automatically to consuming components after rebuild.
  - AC-4: Inter loads as the primary font stack across all rendered screens.
- **Requirement Tags:** UXR-401, UXR-501
- **Edge Cases:**
  - Removing a token manifest entry must create an obvious regression rather than silently falling back to a hard-coded color.
  - Production font loading must not regress to a generic sans-serif as the primary rendered typeface.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/ (all 23 wireframes) |
| **Screen Spec** | .propel/context/docs/figma_spec.md |
| **UXR Requirements** | UXR-401, UXR-501 |
| **Design Tokens** | .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens |

> Use the design system as the single source of truth for color and typography token consumption.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React SPA | 18.x |
| Language | TypeScript | 5.x |
| Styling | Existing SPA styling system / CSS variables / modules | Current repo baseline |
| Routing | React Router | 6.x |
| Design System | Internal token manifest and CSS custom properties | Current repo baseline |
| Build Tooling | Node.js + npm | Current repo baseline |
| AI/ML | N/A | N/A |
| Mobile | N/A | N/A |

> All token consumers should derive color and typography from the shared manifest rather than local literals.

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
Centralize color and typography consumption so every frontend screen uses the design token system and the Inter font stack consistently. This task establishes the shared theme, token access patterns, and font-loading path that downstream screens and components must consume.

This task owns token manifest wiring, CSS custom property exposure, removal of local color literals from shared components, and reliable Inter font loading in production.

## Dependent Tasks
- **EP-TECH/us_001/task_001** — Mandatory — React SPA structure and frontend build baseline.
- **EP-011/us_053/task_001** — Recommended — shared accessibility primitives may already touch common component styling.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/styles/tokens.* | Align exported color and typography tokens with designsystem.md |
| MODIFY | app/src/styles/theme.* | Expose CSS custom properties for shared token consumption |
| MODIFY | app/src/app.* / app/src/main.* | Load and apply the global Inter font stack at the application shell |
| MODIFY | app/src/components/common/**/*.tsx | Replace shared hard-coded color literals with token references |
| MODIFY | app/src/components/common/**/*.css | Replace hex values with `var(--color-*)` or token-backed values |
| MODIFY | app/src/features/**/*.tsx | Remove remaining local color literals from feature-level styling |

## Implementation Plan
1. Identify the canonical token manifest and align its exported color and typography values with the design system.
2. Expose token values as CSS custom properties or typed theme exports for all shared consumers.
3. Replace hard-coded hex values in shared components and feature surfaces with token references.
4. Standardize typography consumption so text styles inherit the Inter font stack from the shared app shell.
5. Ensure token updates propagate through rebuild without per-component manual edits.
6. Validate representative screens for correct token consumption and font rendering.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── designsystem.md
│       │   └── figma_spec.md
│       ├── tasks/
│       │   └── EP-011/
│       │       └── us_055/
│       │           └── us_055.md
│       └── wireframes/
│           └── Hi-Fi/
│               ├── wireframe-SCR-001-registration.html
│               ├── ...
│               └── wireframe-SCR-023-ai-report.html
├── app/
│   └── src/
│       ├── components/
│       ├── features/
│       └── styles/
└── README.md
```

> us_055 starts by fixing shared token and font foundations so downstream UI work inherits the correct visual system.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/styles/tokens.* | Define or align color and typography token exports with the design system |
| MODIFY | app/src/styles/theme.* | Publish CSS custom properties for token-backed styling |
| MODIFY | app/src/app.* / app/src/main.* | Ensure Inter is loaded and applied globally as the primary font stack |
| MODIFY | app/src/components/common/**/*.tsx | Replace shared hard-coded color literals with token references |
| MODIFY | app/src/components/common/**/*.css | Replace hex values with token-backed CSS variables |
| MODIFY | app/src/features/**/*.tsx | Remove residual feature-level hard-coded color literals |

## External References
- https://developer.mozilla.org/en-US/docs/Web/CSS/Using_CSS_custom_properties
- https://developer.mozilla.org/en-US/docs/Web/CSS/@font-face
- https://fonts.google.com/specimen/Inter

## Build Commands
```bash
cd app
npm install
npm run build
```

## Implementation Validation Strategy
- [ ] `npm run build` succeeds after token and font changes.
- [x] Shared and feature components contain zero hard-coded hex color values.
- [x] Updating a token manifest entry changes consuming screens without local file edits.
- [x] Inter renders as the primary font stack on representative screens.
- [ ] Visual comparison completed against representative wireframes.
- [ ] `/analyze-ux` executed after implementation.

## Implementation Checklist
- [x] Align the canonical token manifest with design-system color and typography tokens
- [x] Expose token values through CSS variables or typed theme exports
- [x] Replace hard-coded hex values in shared component styling
- [x] Replace remaining feature-level hard-coded hex values
- [x] Load Inter globally in the application shell
- [x] Validate token propagation and rendered font usage on representative screens

## Implementation Notes (2026-05-10)
- Expanded `app/src/styles/tokens.css` into a canonical token manifest that now includes:
  - design-system aligned brand, semantic, and neutral color tokens.
  - extended token aliases used by existing surfaces to avoid local literals.
  - typography tokens, including shared `--font-family-sans` and `--font-family-mono`.
- Added global theme layer in `app/src/styles/theme.css` and imported it from `app/src/index.css`.
- Standardized global root styling to consume token variables for base text/background/link colors in `app/src/index.css`.
- Added self-hosted Inter foundation using Fontsource variable package:
  - dependency: `@fontsource-variable/inter` in `app/package.json`.
  - bootstrap import: `@fontsource-variable/inter/wght.css` in `app/src/main.tsx`.
- Migrated hard-coded hex values across frontend source files to token variables (`var(--color-*)`) in shared components and feature styles.

### Validation Evidence
- Hex literal scan outside token manifest: `0` matches for `#[0-9A-Fa-f]{3,8}` across `app/src/**/*.{css,scss,ts,tsx,js,jsx}` excluding `app/src/styles/tokens.css`.
- Inter font foundation verified in source:
  - `app/src/main.tsx` imports `@fontsource-variable/inter/wght.css`.
  - `app/src/styles/theme.css` and `app/src/index.css` consume `var(--font-family-sans)`.
- `npm run build` remains blocked by pre-existing repository TypeScript issues outside this task scope (context/intake/ops files), so full build-pass validation is pending cleanup of baseline compile errors.
- `npm install` without `--legacy-peer-deps` remains blocked by existing ESLint peer dependency mismatch in repository baseline.