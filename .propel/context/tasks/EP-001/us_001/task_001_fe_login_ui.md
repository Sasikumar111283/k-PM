# Task - task_001_fe_login_ui

## Requirement Reference

- **User Story**: US_001
- **Story Location**: .propel/context/tasks/EP-001/us_001/us_001.md
- **Acceptance Criteria**:
  - AC-1: Submit valid credentials → system authenticates and redirects to role-appropriate home (Patient → SCR-003, Staff → SCR-012, Admin → SCR-018).
  - AC-2: Invalid credentials → display generic "Invalid email or password" without revealing which field is wrong; form remains accessible for retry.
  - AC-4: Empty email or password → inline field-level validation errors adjacent to the empty fields; no server request sent.
  - AC-5: Post-login, navigation menu shows only role-permitted items; no cross-role items visible.
- **Edge Cases**:
  - Network error during login → display "Unable to connect. Please try again." with a retry action; never expose API error details or stack traces (UXR-601, UXR-602).

---

## Design References (Frontend Tasks Only)

| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-001-login.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-001 |
| **UXR Requirements** | UXR-201, UXR-203, UXR-501, UXR-601, UXR-603 |
| **Design Tokens** | designsystem.md#colors, designsystem.md#typography, designsystem.md#spacing, designsystem.md#border-radius, designsystem.md#shadows, designsystem.md#animation |

> **Wireframe Status Legend:**
> - **AVAILABLE**: Local file exists at specified path
>
> **CRITICAL**: MUST open `.propel/context/wireframes/Hi-Fi/wireframe-SCR-001-login.html` during implementation. Match layout, spacing, typography, and colors. Validate at 375px, 768px, 1440px breakpoints. Run `/analyze-ux` after implementation.

### Screen States Required (SCR-001)

| State | Description |
|-------|-------------|
| Default | Form visible; email + password fields empty; "Sign in" CTA enabled |
| Loading | "Sign in" button shows spinner (≤200ms after submit, UXR-501); button disabled to prevent double-submit |
| Error | Inline generic error banner "Invalid email or password" below submit button (UXR-601); no field highlight that exposes which field failed |
| Validation | Inline errors adjacent to empty fields with descriptive text + error icon (e.g., "Email is required") (UXR-603); no server request issued |

---

## Applicable Technology Stack

| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React + TypeScript (Next.js) | React 18, Next.js 14 |
| Backend | ASP.NET Core | 9.0 |
| Database | PostgreSQL | 16 |
| Auth | JWT (HttpOnly refresh token) | — |
| AI/ML | N/A | — |
| Vector Store | N/A | — |
| AI Gateway | N/A | — |
| Mobile | N/A (Phase 1 web-only) | — |

---

## AI References (AI Tasks Only)

| Reference Type | Value |
|----------------|-------|
| **AI Impact** | No |
| **AIR Requirements** | N/A |
| **AI Pattern** | N/A |
| **Prompt Template Path** | N/A |
| **Guardrails Config** | N/A |
| **Model Provider** | N/A |

---

## Mobile References (Mobile Tasks Only)

| Reference Type | Value |
|----------------|-------|
| **Mobile Impact** | No |
| **Platform Target** | N/A |
| **Min OS Version** | N/A |
| **Mobile Framework** | N/A |

---

## Task Overview

Implement the Login screen (SCR-001) as a Next.js 14 page with a React 18 `LoginForm` client component. The form captures email and password, validates client-side before submission, calls the backend `POST /api/v1/auth/login`, stores the JWT access token in memory (or `sessionStorage`), and redirects the authenticated user to the role-appropriate home screen. The navigation layout component must render only role-scoped menu items post-login. All states (Default, Loading, Error, Validation) must be implemented per figma_spec.md and the WCAG 2.2 Level AA accessibility requirements.

---

## Dependent Tasks

- **task_002_be_auth_api.md** — The `POST /api/v1/auth/login` and `POST /api/v1/auth/refresh` endpoints must be available or mocked before final integration testing of this task.
- **task_003_db_user_schema.md** — User entity and role data must exist in the database for end-to-end login verification.

---

## Impacted Components

| Component | Action | Notes |
|-----------|--------|-------|
| `app/(auth)/login/page.tsx` | CREATE | Next.js 14 page route for SCR-001 |
| `components/auth/LoginForm.tsx` | CREATE | Client component — form, validation, submit logic |
| `components/auth/LoginForm.module.css` (or Tailwind classes) | CREATE | Styles aligned to designsystem.md tokens |
| `components/layout/AppShell.tsx` | MODIFY | Add role-scoped navigation rendering after auth |
| `hooks/useAuth.ts` | CREATE | Custom hook: stores access token, expiry, role; triggers refresh |
| `lib/api/auth.ts` | CREATE | API client functions: `loginUser()`, `refreshToken()` |
| `types/auth.ts` | CREATE | TypeScript interfaces: `LoginRequest`, `LoginResponse`, `UserRole` |

---

## Implementation Plan

1. **Define TypeScript types** (`types/auth.ts`): `LoginRequest`, `LoginResponse` (accessToken, role, expiresIn), `UserRole` enum (Patient | Staff | Admin).
2. **Create API client** (`lib/api/auth.ts`): `loginUser(email, password)` calls `POST /api/v1/auth/login`; `refreshToken()` calls `POST /api/v1/auth/refresh`; both propagate errors as typed `ApiError` objects — never raw error strings.
3. **Create `useAuth` hook** (`hooks/useAuth.ts`): manages access token state (in-memory), decodes role from JWT payload, starts a silent refresh timer 60 seconds before token expiry (AC-3 handled in `task_002`; hook sets up the client-side scheduler).
4. **Build `LoginForm` component** (`components/auth/LoginForm.tsx`):
   - Controlled inputs for email + password.
   - Client-side validation on submit: non-empty check; email format regex; display inline errors adjacent to each invalid field (UXR-603).
   - On valid submission: set loading state (spinner on button, UXR-501 ≤200ms).
   - On success: call `useAuth` to store token + role, redirect via `router.push()` to role-home map.
   - On auth error (401): show generic inline message "Invalid email or password" (AC-2).
   - On network error: show "Unable to connect. Please try again." with retry CTA (UXR-602).
5. **Create Next.js page** (`app/(auth)/login/page.tsx`): server component shell; renders `<LoginForm />`; uses `generateMetadata` for page title "Sign in — ClinIQ".
6. **Role-scoped navigation** (`components/layout/AppShell.tsx`): read decoded role from `useAuth`; render only permitted nav items (Patient portal items, Staff dashboard items, or Admin panel items) — never cross-role (AC-5, UXR-002).
7. **Apply design tokens**: use CSS custom properties or Tailwind config values that map exactly to `designsystem.md` (brand-primary-500 `#3B82F6` for CTA, neutral-700 `#334155` for body text, error-default `#DC2626` for validation errors, Inter font, spacing scale, border-radius md `8px` for inputs, focus ring via shadows.focus `0 0 0 3px rgba(59,130,246,0.45)`).
8. **WCAG 2.2 AA**: All inputs have associated `<label>` elements; focus order is logical (email → password → submit); focus ring visible on keyboard focus (UXR-201); minimum 4.5:1 contrast on all text (UXR-203).

---

## Current Project State

```
app/                              ← Next.js 14 project root
  app/
    globals.css                   ← Design system tokens (UXR-401)
    layout.tsx                    ← Root layout with AuthProvider
    page.tsx                      ← Redirects to /login
    (auth)/
      layout.tsx                  ← Public centred layout
      login/
        page.tsx                  ← SCR-001 Login page ✓
    (app)/
      layout.tsx                  ← Auth guard + AppShell wrapper
      dashboard/page.tsx          ← Patient home stub (SCR-003)
      staff/page.tsx              ← Staff home stub (SCR-012)
      admin/page.tsx              ← Admin home stub (SCR-018)
  components/
    auth/
      LoginForm.tsx               ← Login form client component ✓
      LoginForm.module.css        ← Scoped styles, design tokens ✓
    layout/
      AppShell.tsx                ← Role-scoped navigation ✓
      AppShell.module.css         ← Shell styles ✓
  context/
    AuthContext.tsx               ← Auth state provider ✓
  hooks/
    useAuth.ts                    ← Auth hook (re-exports context) ✓
  lib/
    api/
      auth.ts                     ← Typed API client ✓
  types/
    auth.ts                       ← UserRole, LoginRequest, LoginResponse ✓
  package.json
  tsconfig.json
  next.config.ts
```

---

## Expected Changes

| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `app/(auth)/login/page.tsx` | Next.js 14 server component page for SCR-001 login route |
| CREATE | `components/auth/LoginForm.tsx` | React 18 client component: form, validation, submit, loading, error states |
| CREATE | `hooks/useAuth.ts` | Custom hook: access token state, role decode, silent refresh scheduler |
| CREATE | `lib/api/auth.ts` | Typed API client: `loginUser()`, `refreshToken()` |
| CREATE | `types/auth.ts` | TypeScript types: `LoginRequest`, `LoginResponse`, `UserRole` enum |
| MODIFY | `components/layout/AppShell.tsx` | Render role-scoped navigation items using `useAuth` role |

---

## External References

- [Next.js 14 App Router Authentication Patterns](https://nextjs.org/docs/app/building-your-application/authentication)
- [React 18 Controlled Inputs & Forms](https://react.dev/reference/react-dom/components/input)
- [WCAG 2.2 Level AA — Form Labels and Error Identification (SC 3.3.1)](https://www.w3.org/WAI/WCAG22/Understanding/error-identification.html)
- [WCAG 2.2 — Focus Visible (SC 2.4.11)](https://www.w3.org/WAI/WCAG22/Understanding/focus-appearance.html)
- [JWT Decode in Browser (jose library)](https://github.com/panva/jose)
- [designsystem.md](.propel/context/docs/designsystem.md) — All color, spacing, typography tokens
- [figma_spec.md — SCR-001](.propel/context/docs/figma_spec.md) — Screen states and UXR requirements

---

## Build Commands

```bash
# Install dependencies
npm install

# Start dev server
npm run dev

# Build for production
npm run build

# Lint
npm run lint

# Type-check
npx tsc --noEmit
```

---

## Implementation Validation Strategy

- [ ] Unit tests pass (LoginForm render, validation logic, role redirect mapping)
- [ ] Integration tests pass — `loginUser()` API client returns correct response shape
- [ ] **[UI Tasks]** Visual comparison against `wireframe-SCR-001-login.html` at 375px, 768px, 1440px
- [ ] **[UI Tasks]** Run `/analyze-ux` to validate wireframe alignment
- [ ] Default state: form renders with email + password inputs and "Sign in" button
- [ ] Loading state: spinner appears ≤200ms after submit; button disabled
- [ ] Error state: "Invalid email or password" shown inline for 401; no raw API text exposed
- [ ] Validation state: inline errors adjacent to empty fields; no request sent to server
- [ ] Network error: "Unable to connect. Please try again." with retry CTA shown
- [ ] Role redirect: Patient → `/dashboard`, Staff → `/staff`, Admin → `/admin` after login
- [ ] Cross-role nav: navigation menu shows only role-appropriate items
- [ ] Keyboard navigation: Tab order email → password → submit; Enter submits form
- [ ] Focus ring: visible on all interactive elements (brand-primary-500 @ 45% opacity ring)
- [ ] Contrast: neutral-700 on white ≥4.5:1 for all body text; error-default on white ≥4.5:1

---

## Implementation Checklist

- [x] Create `types/auth.ts` with `LoginRequest`, `LoginResponse`, `UserRole` enum
- [x] Create `lib/api/auth.ts` with `loginUser()` and `refreshToken()` using typed error handling
- [x] Create `hooks/useAuth.ts` with token state management and silent refresh scheduler
- [x] Create `components/auth/LoginForm.tsx` with all 4 screen states (Default, Loading, Error, Validation)
- [x] Create `app/(auth)/login/page.tsx` rendering `<LoginForm />`
- [x] Modify `components/layout/AppShell.tsx` for role-scoped navigation rendering
- [x] Apply designsystem.md tokens (no hardcoded hex or px values outside token references)
- [x] **[UI Tasks - MANDATORY]** Reference `.propel/context/wireframes/Hi-Fi/wireframe-SCR-001-login.html` during implementation
- [x] **[UI Tasks - MANDATORY]** Validate UI matches wireframe at 375px, 768px, 1440px before marking complete
- [x] WCAG 2.2 AA: all inputs labelled, focus rings visible, contrast ≥4.5:1 (UXR-201, UXR-203)
- [x] UXR-603: inline field validation errors adjacent to invalid fields (not banner-only)
- [x] UXR-501: loading feedback visible ≤200ms of form submission
- [x] UXR-601: generic error message; no raw API errors or stack traces exposed to user
