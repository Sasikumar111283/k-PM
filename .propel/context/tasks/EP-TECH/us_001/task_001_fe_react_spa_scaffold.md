---
title: "Task 001 – React 18.x + TypeScript SPA Project Scaffold"
task_id: "task_001"
story_id: "us_001"
epic: "EP-TECH"
layer: "Frontend"
status: "Not Started"
estimated_effort_hours: 5
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_001 — React SPA + Netlify/Vercel Deployment Pipeline
- **Story Location:** .propel/context/tasks/EP-TECH/us_001/us_001.md
- **Acceptance Criteria:**
  - AC-1: React 18.x SPA initialized with TypeScript; `npm run build` produces static build output with no errors and no hard-coded environment secrets committed.
  - AC-3: Deployed SPA loads in browser without console errors; app shell visible within 3 seconds on standard broadband.
  - AC-4: Environment variables injected via platform secrets (not committed); local `.env.example` documents all required variables.
- **Edge Cases:**
  - Netlify/Vercel free-tier build quota reached → README documents GitHub Codespaces fallback.
  - Failed build → pipeline must fail fast; no partial deployment published.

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

> This task scaffolds the SPA shell and build infrastructure — no user-facing screen is implemented here. UI components are added in subsequent stories.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React | 18.x |
| Language | TypeScript | 5.x |
| Build Tool | Vite | 5.x |
| Package Manager | npm | 10.x |
| Router | React Router DOM | 6.x |
| Linting | ESLint + eslint-plugin-react-hooks + @typescript-eslint | Latest compatible with TS 5.x |
| Formatting | Prettier | 3.x |
| Mobile | N/A | — |
| AI/ML | N/A | — |

> All code and library imports MUST be compatible with the versions above. Do NOT introduce React 19.x or Vite 6.x — React 18.x is the locked version per TR-001.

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
Initialize and configure the React 18.x single-page application (SPA) project that serves as the frontend foundation for the entire platform. This task establishes the project scaffolding using Vite 5.x as the build tool (chosen for its fast HMR and static build output suitable for Netlify/Vercel CDN deployment), configures TypeScript strict mode, establishes the source folder structure, installs React Router DOM v6 for client-side routing, and sets up ESLint + Prettier for code quality enforcement.

The output of this task is the `app/` directory — a buildable, lint-passing React 18 SPA with a working app shell, environment variable wiring, and documented `.env.example`. No feature screens are implemented; only the structural foundation is created.

This is a **foundational task** — all subsequent frontend feature stories depend on this project being scaffolded and buildable.

## Dependent Tasks
- None — this is the first task in the EP-TECH epic. No prior tasks must complete before starting.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `app/` (entire directory) | Frontend |
| CREATE | `app/package.json` | Frontend — npm manifest |
| CREATE | `app/tsconfig.json` | Frontend — TypeScript compiler config |
| CREATE | `app/tsconfig.node.json` | Frontend — Vite node TypeScript config |
| CREATE | `app/vite.config.ts` | Frontend — Vite build configuration |
| CREATE | `app/.eslintrc.cjs` | Frontend — ESLint config |
| CREATE | `app/.prettierrc` | Frontend — Prettier config |
| CREATE | `app/index.html` | Frontend — HTML entry point |
| CREATE | `app/src/main.tsx` | Frontend — React 18 `createRoot` entry |
| CREATE | `app/src/App.tsx` | Frontend — Root application component with router |
| CREATE | `app/src/components/` | Frontend — Shared component directory (empty placeholder) |
| CREATE | `app/src/pages/` | Frontend — Route-level page components |
| CREATE | `app/src/services/` | Frontend — API client layer (empty placeholder) |
| CREATE | `app/src/hooks/` | Frontend — Custom React hooks (empty placeholder) |
| CREATE | `app/src/types/` | Frontend — Shared TypeScript types/interfaces |
| CREATE | `app/src/assets/` | Frontend — Static assets (images, icons) |
| CREATE | `app/.env.example` | Frontend — Environment variable documentation |
| MODIFY | `.gitignore` (root) | Root — Add `app/.env`, `app/dist/`, `app/node_modules/` |

## Implementation Plan

1. **Initialize Vite + React + TypeScript project**  
   Run `npm create vite@latest app -- --template react-ts` to scaffold the base project with Vite 5.x, React 18.x, and TypeScript 5.x. Verify the generated `package.json` lists `react: "^18.x"`.

2. **Configure TypeScript strict mode**  
   Edit `app/tsconfig.json` to enable `"strict": true`, `"noImplicitAny": true`, `"strictNullChecks": true`, `"noUnusedLocals": true`, `"noUnusedParameters": true`, and target `"ES2022"` with `"moduleResolution": "bundler"`.

3. **Establish source folder structure**  
   Create the following empty directories with `.gitkeep` placeholders: `src/components/`, `src/pages/`, `src/services/`, `src/hooks/`, `src/types/`, `src/assets/`. This enforces the agreed architecture before any feature code is written.

4. **Install and configure React Router DOM v6**  
   Run `npm install react-router-dom@^6`. Wrap `<App />` in `<BrowserRouter>` in `main.tsx`. Add a placeholder `<Routes>` with a single `<Route path="/" element={<div>PropelIQ Platform</div>} />` in `App.tsx` — feature routes are added in subsequent stories.

5. **Wire environment variables for API base URL**  
   Add `VITE_API_BASE_URL` to `app/.env.example` with a descriptive comment. Access in service layer as `import.meta.env.VITE_API_BASE_URL`. Add `app/.env` and `app/.env.local` to `.gitignore`. Verify `npm run build` does NOT embed any `VITE_API_BASE_URL` value from a committed `.env` file.

6. **Configure ESLint + Prettier**  
   Install `@typescript-eslint/eslint-plugin`, `@typescript-eslint/parser`, `eslint-plugin-react`, `eslint-plugin-react-hooks`, and `prettier`. Configure `app/.eslintrc.cjs` with TypeScript parser, recommended react rules, and react-hooks rules. Configure `app/.prettierrc` with `singleQuote: true`, `semi: false`, `trailingComma: "es5"`, `printWidth: 100`. Add `"lint": "eslint src --ext ts,tsx --report-unused-disable-directives --max-warnings 0"` to `package.json` scripts.

7. **Verify clean build**  
   Run `npm run build` — verify: (a) build exits with code 0, (b) output written to `dist/`, (c) no TypeScript errors reported, (d) no ESLint warnings/errors, (e) no secrets are present in `dist/` output. Commit the passing build configuration.

## Current Project State
```
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       └── tasks/
│           └── EP-TECH/
│               └── us_001/
│                   └── us_001.md       ← parent user story
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> **Note:** This is a greenfield project — no existing `app/` directory exists. This task creates it from scratch.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `app/` | Entire Vite + React 18 + TypeScript project directory |
| CREATE | `app/package.json` | npm manifest with React 18.x, Vite 5.x, React Router 6.x, ESLint, Prettier |
| CREATE | `app/tsconfig.json` | TypeScript strict config targeting ES2022 |
| CREATE | `app/tsconfig.node.json` | TypeScript config for Vite config file (ESM module) |
| CREATE | `app/vite.config.ts` | Vite config: React plugin, build output to `dist/` |
| CREATE | `app/.eslintrc.cjs` | ESLint with TypeScript + React hooks rules; zero warnings policy |
| CREATE | `app/.prettierrc` | Prettier formatting config |
| CREATE | `app/index.html` | Root HTML entry: `<div id="root">` mount point |
| CREATE | `app/src/main.tsx` | React 18 `createRoot(document.getElementById('root')!).render(<BrowserRouter><App /></BrowserRouter>)` |
| CREATE | `app/src/App.tsx` | Root component with `<Routes>` placeholder |
| CREATE | `app/src/components/.gitkeep` | Placeholder for shared component directory |
| CREATE | `app/src/pages/.gitkeep` | Placeholder for page-level route components |
| CREATE | `app/src/services/.gitkeep` | Placeholder for API service layer |
| CREATE | `app/src/hooks/.gitkeep` | Placeholder for custom hooks |
| CREATE | `app/src/types/.gitkeep` | Placeholder for shared TypeScript types |
| CREATE | `app/src/assets/.gitkeep` | Placeholder for static assets |
| CREATE | `app/.env.example` | Documents `VITE_API_BASE_URL=http://localhost:5000` |
| MODIFY | `.gitignore` | Add: `app/.env`, `app/.env.local`, `app/dist/`, `app/node_modules/` |

## External References
- [React 18 createRoot API — official docs](https://react.dev/reference/react-dom/client/createRoot)
- [Vite 5.x Getting Started — React + TypeScript template](https://vitejs.dev/guide/#scaffolding-your-first-vite-project)
- [Vite Environment Variables — import.meta.env](https://vitejs.dev/guide/env-and-mode.html)
- [TypeScript 5.x strict compiler options](https://www.typescriptlang.org/tsconfig#strict)
- [React Router DOM v6 — BrowserRouter, Routes, Route](https://reactrouter.com/en/main/start/tutorial)
- [@typescript-eslint setup guide](https://typescript-eslint.io/getting-started)
- [Prettier configuration reference](https://prettier.io/docs/en/configuration.html)

## Build Commands
```bash
# Install dependencies
cd app && npm install

# Development server (local HMR)
npm run dev

# Production static build
npm run build

# Lint check (zero warnings policy)
npm run lint

# Preview built output locally
npm run preview
```

## Implementation Validation Strategy
- [ ] `npm run build` exits with code 0 and output written to `app/dist/`
- [ ] No TypeScript errors: `npx tsc --noEmit` reports zero errors
- [ ] No ESLint warnings or errors: `npm run lint` exits with code 0
- [ ] `app/.env` is listed in `.gitignore` and is NOT tracked by git: `git ls-files app/.env` returns empty
- [ ] `app/.env.example` is committed and contains documented `VITE_API_BASE_URL` placeholder
- [ ] `dist/` build artefacts contain no embedded secret values (verify with `grep -r "password\|secret\|apikey" dist/`)
- [ ] React app renders in browser via `npm run preview` without console errors
- [ ] App shell is visible within 3 seconds measured in Chrome DevTools Network tab (throttled to Fast 3G)

## Implementation Checklist
- [ ] Run `npm create vite@latest app -- --template react-ts` to scaffold project
- [ ] Update `tsconfig.json` with strict TypeScript options (strict, noImplicitAny, noUnusedLocals, noUnusedParameters, target ES2022, moduleResolution bundler)
- [ ] Create folder structure: `src/components/`, `src/pages/`, `src/services/`, `src/hooks/`, `src/types/`, `src/assets/` with `.gitkeep`
- [ ] Install `react-router-dom@^6` and configure `<BrowserRouter>` in `main.tsx`
- [ ] Add placeholder `<Routes>` in `App.tsx` with a single root route
- [ ] Create `app/.env.example` with `VITE_API_BASE_URL=http://localhost:5000` and a descriptive comment
- [ ] Add `app/.env`, `app/.env.local`, `app/dist/`, `app/node_modules/` to root `.gitignore`
- [ ] Install and configure ESLint (`@typescript-eslint`, `eslint-plugin-react-hooks`) and Prettier
- [ ] Add `"lint"` script to `package.json` with `--max-warnings 0`
- [ ] Run `npm run build` and confirm clean output with no errors
- [ ] Run `npm run lint` and confirm zero warnings
- [ ] Run `npx tsc --noEmit` and confirm zero TypeScript errors
