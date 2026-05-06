---
title: "Task 002 – Netlify & Vercel Deployment Pipeline Configuration"
task_id: "task_002"
story_id: "us_001"
epic: "EP-TECH"
layer: "Infrastructure / CI-CD"
status: "Not Started"
estimated_effort_hours: 3
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_001 — React SPA + Netlify/Vercel Deployment Pipeline
- **Story Location:** .propel/context/tasks/EP-TECH/us_001/us_001.md
- **Acceptance Criteria:**
  - AC-2: Git push to `main` branch triggers Netlify/Vercel pipeline; SPA deployed to CDN-backed public URL within 5 minutes with zero manual intervention.
  - AC-4: Environment variables injected via platform secrets (not committed); local `.env.example` documents all required variables.
- **Edge Cases:**
  - Netlify/Vercel free-tier build quota reached → README documents GitHub Codespaces fallback steps.
  - Failed build → pipeline fails fast and notifies; no partial deployment published to CDN.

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

> This task is infrastructure configuration only — no user-facing UI components are involved.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend (Build) | Vite | 5.x |
| Deployment Platform A | Netlify | Current (free tier) |
| Deployment Platform B | Vercel | Current (free tier) |
| CI/CD Trigger | GitHub (Git push to `main`) | Current |
| Node.js (Build Runtime) | Node.js | 20.x LTS |
| Mobile | N/A | — |
| AI/ML | N/A | — |

> Configuration targets Netlify as the primary deployment target with Vercel as an equivalent alternative. Both configurations are committed to the repository so the team can choose either platform.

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
Configure automated, zero-manual-intervention deployment pipelines for the React 18.x SPA on both Netlify and Vercel free-tier platforms. This task ensures that every push to the `main` branch automatically triggers a build and CDN deployment without developer action, and that SPA client-side routing works correctly without 404 errors on direct URL access or browser refresh.

The task also includes environment variable documentation (platform secrets), GitHub Codespaces fallback documentation for quota scenarios, and build failure notification setup so that a failed build is immediately visible in the Git commit status check.

**Dependency:** task_001 (React SPA scaffold) must be complete and committed before this task can be validated end-to-end, as the deployment pipeline requires a buildable `app/` directory.

## Dependent Tasks
- **task_001** — Foundational — `app/` directory and `npm run build` must be passing before deployment pipeline can be validated.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `app/netlify.toml` | Infrastructure — Netlify build and routing config |
| CREATE | `app/public/_redirects` | Infrastructure — Netlify SPA routing catch-all |
| CREATE | `vercel.json` | Infrastructure — Vercel SPA routing rewrites |
| MODIFY | `README.md` | Documentation — GitHub Codespaces fallback deployment steps |

## Implementation Plan

1. **Create `app/netlify.toml`**  
   Configure Netlify build settings declaratively so no manual dashboard configuration is required:
   ```toml
   [build]
     base    = "app"
     command = "npm run build"
     publish = "dist"

   [build.environment]
     NODE_VERSION = "20"

   [[redirects]]
     from   = "/*"
     to     = "/index.html"
     status = 200
   ```
   The `[[redirects]]` block is the critical SPA routing rule — it routes every URL that doesn't match a static file to `index.html`, enabling React Router to handle all client-side routes without a 404.

2. **Create `app/public/_redirects` (Netlify fallback)**  
   Create `app/public/_redirects` as a belt-and-suspenders fallback in case `netlify.toml` redirects are not read:
   ```
   /*  /index.html  200
   ```
   Vite automatically copies everything in `public/` to `dist/` during build, so this file will be present in the published output.

3. **Create `vercel.json` (Vercel alternative)**  
   Create `vercel.json` at the repository root to configure Vercel deployment:
   ```json
   {
     "buildCommand": "cd app && npm install && npm run build",
     "outputDirectory": "app/dist",
     "framework": null,
     "rewrites": [
       { "source": "/(.*)", "destination": "/index.html" }
     ]
   }
   ```
   The `rewrites` array is the Vercel equivalent of the Netlify `_redirects` rule — it routes all non-asset requests to `index.html` for React Router to handle.

4. **Document environment variable setup (platform secrets)**  
   Add a `## Environment Variables` section to `README.md` explaining:
   - `VITE_API_BASE_URL` must be set in the Netlify/Vercel dashboard under **Site Settings → Environment Variables** (not committed to the repository).
   - Netlify dashboard path: Site → Site configuration → Environment variables → Add variable.
   - Vercel dashboard path: Project → Settings → Environment Variables → Add variable.
   - Local development: Copy `app/.env.example` to `app/.env` and fill in the value.

5. **Document GitHub Codespaces fallback**  
   Add a `## Deployment Fallback (Free-Tier Quota Exceeded)` section to `README.md`:
   - Open repository in GitHub Codespaces (`.devcontainer` not required — use default Codespaces universal image).
   - Run `cd app && npm install && npm run build && npm run preview -- --host 0.0.0.0`.
   - Forward port 4173 via Codespaces port forwarding to expose preview URL.
   - This is a manual fallback only — not a production deployment path.

6. **Verify end-to-end deployment**  
   - Push the repository to GitHub with `app/netlify.toml` committed.
   - Connect the GitHub repository to a Netlify project via the Netlify dashboard (one-time manual step — documented in README).
   - Confirm the Netlify build log shows: build completes within 5 minutes, output deployed to CDN, deploy status is "Published".
   - Confirm that navigating directly to a sub-path (e.g., `/dashboard`) returns the React app (not a 404), verifying the `_redirects` rule is active.

7. **Confirm build failure notification**  
   - In Netlify: Verify that a failed build (caused by, e.g., a TypeScript error) marks the GitHub commit status check as ❌ "Deploy failed", preventing merge of a broken build to `main`.
   - This is a configuration verification step — no file changes are required as Netlify GitHub integration provides this by default once the repository is connected.

## Current Project State
```
PropelIQ_CK_AB/
├── app/                              ← created by task_001
│   ├── package.json
│   ├── tsconfig.json
│   ├── vite.config.ts
│   ├── index.html
│   ├── src/
│   │   ├── main.tsx
│   │   ├── App.tsx
│   │   ├── components/
│   │   ├── pages/
│   │   ├── services/
│   │   ├── hooks/
│   │   ├── types/
│   │   └── assets/
│   └── .env.example
├── .propel/
└── README.md
```

> `app/` is provided by task_001. This task adds deployment config files on top of that scaffold.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `app/netlify.toml` | Netlify build configuration: base=app, command=npm run build, publish=dist, Node 20, SPA redirect rule |
| CREATE | `app/public/_redirects` | Netlify `/* /index.html 200` SPA routing catch-all (copied to dist/ by Vite at build time) |
| CREATE | `vercel.json` | Vercel build command, output directory, and SPA rewrites |
| MODIFY | `README.md` | Add: Environment Variables section, Netlify/Vercel one-time setup steps, Codespaces fallback section |

## External References
- [Netlify — netlify.toml file-based configuration reference](https://docs.netlify.com/configure-builds/file-based-configuration/)
- [Netlify — Redirects and rewrites for SPA](https://docs.netlify.com/routing/redirects/)
- [Netlify — Environment variables in build settings](https://docs.netlify.com/environment-variables/overview/)
- [Vercel — vercel.json configuration reference](https://vercel.com/docs/projects/project-configuration)
- [Vercel — SPA routing with rewrites](https://vercel.com/docs/projects/project-configuration#rewrites)
- [Vercel — Environment variables](https://vercel.com/docs/projects/environment-variables)
- [Vite — Static asset handling (public/ directory)](https://vitejs.dev/guide/assets.html#the-public-directory)

## Build Commands
```bash
# Validate Netlify config locally (requires Netlify CLI)
npx netlify-cli build

# Validate Vercel config locally (requires Vercel CLI)
npx vercel build

# Test SPA routing locally — navigate to a sub-path and confirm React Router handles it
cd app && npm run build && npm run preview
# Open http://localhost:4173/any-route → should render React app, not 404
```

## Implementation Validation Strategy
- [ ] `app/netlify.toml` exists and is committed to the repository
- [ ] `app/public/_redirects` contains `/* /index.html 200` and is committed
- [ ] `vercel.json` exists at repository root and is committed
- [ ] Netlify deployment triggered by push to `main` completes within 5 minutes (verify in Netlify build log)
- [ ] CDN-backed public URL renders the React app shell without console errors
- [ ] Direct navigation to `/any-path` on the deployed Netlify URL returns HTTP 200 with `index.html` content (not a 404)
- [ ] `VITE_API_BASE_URL` is set in Netlify dashboard environment variables, NOT committed to the repository
- [ ] A deliberately broken build (e.g., TypeScript error) shows GitHub commit status as ❌ failed
- [ ] README documents environment variable setup and Codespaces fallback steps

## Implementation Checklist
- [ ] Create `app/netlify.toml` with build base, command, publish directory, Node 20 version pin, and `[[redirects]]` SPA catch-all
- [ ] Create `app/public/_redirects` with `/* /index.html 200`
- [ ] Create `vercel.json` at repository root with build command, output directory, and `rewrites` SPA catch-all
- [ ] Add `## Environment Variables` section to `README.md` with Netlify/Vercel dashboard setup steps
- [ ] Add `## Deployment Fallback` section to `README.md` with GitHub Codespaces manual preview steps
- [ ] Connect GitHub repository to Netlify project (one-time, documented in README)
- [ ] Push to `main` and confirm Netlify deploy completes in < 5 minutes
- [ ] Test SPA routing: navigate directly to a sub-path on the deployed URL and confirm no 404
- [ ] Confirm `VITE_API_BASE_URL` is set as a platform environment variable (not in committed files)
- [ ] Trigger a broken build and confirm GitHub commit status reflects failure
