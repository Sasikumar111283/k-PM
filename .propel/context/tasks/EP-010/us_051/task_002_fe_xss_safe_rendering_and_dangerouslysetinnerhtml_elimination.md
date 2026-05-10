---
title: "Task 002 – XSS-Safe Rendering and dangerouslySetInnerHTML Elimination"
task_id: "task_002"
story_id: "us_051"
epic: "EP-010"
layer: "Frontend"
status: "Complete"
estimated_effort_hours: 6
created: "2026-05-07"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_051 — OWASP Top 10 Security Controls
- **Story Location:** .propel/context/tasks/EP-010/us_051/us_051.md
- **Acceptance Criteria:**
  - AC-3: `dangerouslySetInnerHTML` is absent from all React components.
  - AC-3: Any rich text rendering path uses sanitized rendering (for example DOMPurify).
- **Requirement Tags:** FR-045, NFR-011
- **Edge Cases:**
  - Legacy component patterns attempting HTML injection are migrated to sanitized rendering helpers.
  - Sanitization config must preserve safe formatting while stripping executable payload vectors.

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

> This is a frontend security hardening task, not a net-new visual screen implementation.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React SPA | 18.x |
| Language | TypeScript | 5.x |
| Sanitization Library | DOMPurify | 3.x |
| Build Tooling | npm + existing SPA toolchain | Current repo baseline |
| Backend API | ASP.NET Core | .NET 8 LTS |
| Database | PostgreSQL | 16.x |
| AI/ML | N/A | N/A |
| Mobile | N/A | N/A |

> All user-rendered HTML-like content must pass explicit sanitization utilities.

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
Harden frontend rendering so user-supplied content cannot inject executable scripts through React DOM rendering paths. This task removes unsafe HTML injection patterns and introduces a centralized sanitization utility for rich text use cases.

This task owns static detection/removal of `dangerouslySetInnerHTML`, sanitized rich-text renderer usage, and regression checks for XSS payload handling.

## Dependent Tasks
- **EP-TECH/us_002/task_002** — Recommended — baseline React SPA component architecture.
- **EP-010/us_051/task_001** — Recommended — aligns backend OWASP controls with frontend rendering controls.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | app/src/security/sanitizeHtml.ts | Central DOMPurify wrapper with strict sanitizer options |
| MODIFY | app/src/components/**/*.tsx | Remove `dangerouslySetInnerHTML` usage and replace with safe rendering helpers |
| MODIFY | app/src/features/**/*.tsx | Route rich text display through sanitized renderer utility |
| MODIFY | app/package.json | Add DOMPurify dependency if not already present |
| MODIFY | app/eslint.config.* | Add lint rule blocking `dangerouslySetInnerHTML` usage |

## Implementation Plan
1. Add a centralized HTML sanitization utility wrapping DOMPurify.
2. Scan and remove all `dangerouslySetInnerHTML` usages from components.
3. Replace rich-text rendering with sanitized helper output path.
4. Add lint rule to block future unsafe HTML injection patterns.
5. Add targeted component tests with malicious payload samples.
6. Validate sanitized rendering still preserves permitted formatting.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       └── tasks/
│           └── EP-010/
│               └── us_051/
│                   ├── us_051.md
│                   └── task_001_be_owasp_middleware_csp_csrf_and_server_side_rbac_enforcement.md
├── app/
│   ├── package.json
│   └── src/
│       ├── components/
│       └── features/
└── README.md
```

> us_051 requires secure frontend rendering defaults across all form and display surfaces.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | app/src/security/sanitizeHtml.ts | Add shared sanitizer utility for rich-text content |
| MODIFY | app/src/components/**/*.tsx | Replace any unsafe HTML injection usage |
| MODIFY | app/src/features/**/*.tsx | Route user-supplied rendering through sanitizer utility |
| MODIFY | app/package.json | Register DOMPurify dependency |
| MODIFY | app/eslint.config.* | Add rule to fail builds on `dangerouslySetInnerHTML` usage |

## External References
- https://react.dev/reference/react-dom/components/common#dangerously-setting-the-inner-html
- https://github.com/cure53/DOMPurify
- https://owasp.org/www-community/attacks/xss/

## Build Commands
```bash
cd app
npm install
npm run build
```

## Implementation Validation Strategy
- [ ] `npm run build` succeeds for SPA. (Blocked by unrelated baseline TypeScript errors outside this task scope.)
- [x] Repository search confirms no `dangerouslySetInnerHTML` usage remains.
- [x] Rich text rendering paths use centralized sanitizer utility.
- [x] Lint rule blocks new `dangerouslySetInnerHTML` additions.
- [x] XSS payload tests confirm script/event handler payloads are neutralized.
- [x] Allowed formatting renders correctly after sanitization.

## Implementation Checklist
- [x] Add centralized DOMPurify sanitizer helper
- [x] Replace all `dangerouslySetInnerHTML` usage across components
- [x] Update rich-text rendering paths to sanitized helper usage
- [x] Add ESLint guardrail rule for unsafe HTML injection APIs
- [x] Add malicious payload test fixtures for sanitization behavior
- [x] Validate formatting preservation for allowed tags/attributes

## Implementation Notes
- Added centralized sanitizer utility in `app/src/security/sanitizeHtml.ts` using DOMPurify with explicit allowlists and blocked dangerous tags/attributes.
- Added safe renderer component `app/src/components/common/SafeRichText.tsx` that sanitizes HTML and renders sanitized nodes without `dangerouslySetInnerHTML`.
- Updated rich-text candidate rendering paths:
  - `app/src/components/intake/AiChatThread.tsx`
  - `app/src/components/code-review/CodeSuggestionCitationBlock.tsx`
- Added ESLint guardrail in `app/eslint.config.js`:
  - `no-restricted-syntax` selector for JSX `dangerouslySetInnerHTML` attribute.
- Added XSS payload regression tests in `app/src/security/sanitizeHtml.test.ts`:
  - script and event-handler stripping
  - javascript: URL neutralization
  - allowed formatting tag preservation
- Added DOMPurify runtime dependency and Vitest/JSdom test tooling in `app/package.json`.
- Repository verification command returned zero occurrences for `dangerouslySetInnerHTML`.

## Validation Summary
- `npm run test`: PASS (3/3 sanitizer tests).
- `npm run lint`: BLOCKED by unrelated existing lint errors in untouched files.
- `npm run build`: BLOCKED by unrelated existing TypeScript errors in untouched files.
