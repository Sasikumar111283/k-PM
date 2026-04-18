# Component Inventory — ClinIQ

## Component Specification

**Fidelity Level**: High
**Screen Type**: Responsive Web (Desktop-first)
**Viewport**: 1440 × 900px (desktop), 768 × 1024px (tablet), 375 × 812px (mobile)
**Design System Reference**: [designsystem.md](../docs/designsystem.md)
**Detected Framework**: React 18 / Next.js 14
**Component Library**: Custom design system (Lucide React icons; Tailwind-compatible tokens)

---

## Component Summary

| Component Name | Type | Screens Used | Priority | Implementation Status |
|---|---|---|---|---|
| Header / TopBar | Layout | All authenticated (SCR-003–SCR-019) | High | Pending |
| Sidebar Navigation | Navigation | All authenticated (SCR-003–SCR-019) | High | Pending |
| Breadcrumb | Navigation | SCR-013, SCR-014, SCR-015, SCR-016, SCR-017 | Medium | Pending |
| Tabs | Navigation | SCR-014 | High | Pending |
| BottomNav | Navigation | Mobile breakpoint — all auth screens | Medium | Pending |
| Button | Interactive | All screens | High | Pending |
| TextField | Interactive | SCR-001, SCR-002, SCR-008, SCR-013, SCR-018, SCR-019 | High | Pending |
| Select | Interactive | SCR-004, SCR-008, SCR-013, SCR-018, SCR-019 | High | Pending |
| DatePicker | Interactive | SCR-004, SCR-008 | High | Pending |
| DateRangePicker | Interactive | SCR-019 | Medium | Pending |
| Textarea | Interactive | SCR-017 | Medium | Pending |
| Toggle | Interactive | SCR-005, SCR-007, SCR-008 | Medium | Pending |
| FileDropzone | Interactive | SCR-010 | Medium | Pending |
| Card | Content | SCR-003, SCR-006, SCR-012 | High | Pending |
| SlotCard | Content | SCR-004, SCR-005 | High | Pending |
| ConflictCard | Content | SCR-015 | High | Pending |
| CodeSuggestionCard | Content | SCR-016 | High | Pending |
| DocumentCard | Content | SCR-010, SCR-011, SCR-014 | Medium | Pending |
| DataTable | Content | SCR-013, SCR-018, SCR-019 | High | Pending |
| DataList | Content | SCR-009, SCR-014 | Medium | Pending |
| ReviewList | Content | SCR-009 | Medium | Pending |
| SummaryCard | Content | SCR-006 | High | Pending |
| Modal | Feedback | SCR-005, SCR-015, SCR-016, SCR-017, SCR-018, SCR-020 | High | Pending |
| Drawer | Feedback | SCR-013 | High | Pending |
| Toast | Feedback | SCR-005, SCR-006, SCR-016 | Medium | Pending |
| Alert / Banner | Feedback | SCR-001, SCR-007, SCR-009, SCR-010, SCR-016 | High | Pending |
| Skeleton | Feedback | SCR-007, SCR-011, SCR-012, SCR-016 | High | Pending |
| Spinner | Feedback | All screens with async actions | Medium | Pending |
| ProgressCard | Feedback | SCR-011 | Medium | Pending |
| AiBadge | Clinical | SCR-007, SCR-012, SCR-014, SCR-016, SCR-017 | High | Pending |
| SeverityBadge | Clinical | SCR-014, SCR-015, SCR-016, SCR-017 | High | Pending |
| StatusBadge | Clinical | SCR-003, SCR-011, SCR-013, SCR-014 | High | Pending |
| CountdownTimer | Clinical | SCR-020 | High | Pending |
| ChatBubble | Clinical | SCR-007 | High | Pending |
| EvidencePanel | Clinical | SCR-016, SCR-017 | High | Pending |
| InsuranceStatusBanner | Clinical | SCR-009 | Medium | Pending |

---

## Detailed Component Specifications

### Layout Components

#### Header / TopBar

- **Type**: Layout
- **Used In Screens**: All authenticated screens (SCR-003–SCR-019)
- **Wireframe References**: [SCR-003](Hi-Fi/wireframe-SCR-003-patient-home.html), [SCR-012](Hi-Fi/wireframe-SCR-012-staff-dashboard.html)
- **Description**: Sticky top bar with page title breadcrumb, role badge, session countdown badge, avatar dropdown (Profile, Sign Out)
- **Variants**: Patient variant (blue accent), Staff variant (teal accent), Admin variant (slate accent)
- **Interactive States**: Avatar dropdown open/closed; session badge pulse (warning at ≤2 min); notification badge
- **Responsive Behaviour**:
  - Desktop (1440px): Full top bar with page title + right-aligned controls
  - Tablet (768px): Abbreviated title; hamburger replaces sidebar toggle
  - Mobile (375px): Minimal bar — logo + avatar only; navigation moves to BottomNav
- **Accessibility**: `role="banner"`; session countdown `aria-live="polite"`; dropdown `aria-expanded`
- **Implementation Notes**: Position sticky, z-index: 10; session countdown badge must update via React state, not CSS animation

#### Sidebar Navigation

- **Type**: Navigation
- **Used In Screens**: All authenticated screens (desktop/tablet)
- **Wireframe References**: [SCR-012](Hi-Fi/wireframe-SCR-012-staff-dashboard.html), [SCR-014](Hi-Fi/wireframe-SCR-014-patient-profile-360.html)
- **Description**: Fixed left sidebar (240px expanded / 64px icon-only); role-scoped nav items; ClinIQ wordmark at top; user avatar + sign out at bottom
- **Variants**: Patient nav (Home, Book Appointment, My Documents, Profile), Staff nav (Dashboard, Queue, Patients, Coding, Conflicts), Admin nav (Users, Audit Log, Settings)
- **Interactive States**: Default, Hover (neutral-200 bg), Active (brand-50 bg + brand-700 text), Collapsed (icon-only)
- **Responsive Behaviour**:
  - Desktop (1440px): Expanded sidebar always visible
  - Tablet (768px): Collapsed to icon-only by default; expand on hover/click
  - Mobile (375px): Hidden; replaced by BottomNav
- **Accessibility**: `role="navigation"`, `aria-label="Main navigation"`; current page `aria-current="page"`
- **Implementation Notes**: `position: fixed`; expand state persisted in localStorage

### Navigation Components

#### Breadcrumb

- **Type**: Navigation
- **Used In Screens**: SCR-014, SCR-015, SCR-016, SCR-017 (deep-linked staff screens)
- **Wireframe References**: [SCR-015](Hi-Fi/wireframe-SCR-015-conflict-review.html), [SCR-017](Hi-Fi/wireframe-SCR-017-conflict-detail.html)
- **Description**: Path indicator showing navigation hierarchy; each ancestor is a clickable link; current page is non-interactive text
- **Variants**: Default; long path (max 3 segments visible; middle segments truncated with "…")
- **Interactive States**: Link hover (brand-600); active/current (neutral-700, not a link)
- **Responsive Behaviour**: All breakpoints: condensed on mobile (show only parent + current); `aria-label="Breadcrumb"`
- **Accessibility**: `nav[aria-label="Breadcrumb"]`; `<ol>` list; current page `aria-current="page"`

#### Tabs

- **Type**: Navigation
- **Used In Screens**: SCR-014 (Profile 360: Overview, Documents, Conflicts, Coding)
- **Wireframe References**: [SCR-014](Hi-Fi/wireframe-SCR-014-patient-profile-360.html)
- **Description**: Horizontal underline tabs; 4 tabs; active tab highlighted with brand-500 bottom border
- **Variants**: Default, Active, Disabled, with count badge (Conflicts: N)
- **Interactive States**: Default, Hover (neutral-700), Active (brand-600 + brand-500 border)
- **Responsive Behaviour**: All breakpoints; scrollable tab strip on mobile
- **Accessibility**: `role="tablist"`; each tab `role="tab"` with `aria-selected`; panel `role="tabpanel"` with `aria-labelledby`

### Interactive Components

#### Button

- **Type**: Interactive
- **Used In Screens**: All screens
- **Wireframe References**: All wireframe files
- **Description**: Reusable action component; variants: Primary, Secondary, Ghost, Danger; sizes: sm (32px), md (40px), lg (48px)
- **Variants**: Primary (brand-500 bg), Secondary (white + brand border), Ghost (transparent), Danger (error-default)
- **Interactive States**: Default, Hover, Focus (focus-ring shadow), Active, Disabled (neutral-300), Loading (spinner + locked width)
- **Responsive Behaviour**: Full-width on mobile for P0 CTAs; auto-width on desktop
- **Accessibility**: `type="button"` (never omit); loading state requires `aria-busy="true"` + `aria-label="Processing…"`; disabled `aria-disabled="true"`
- **Implementation Notes**: Loading width must be locked to avoid CLS; icon + label gap: 8px

#### TextField

- **Type**: Interactive
- **Used In Screens**: SCR-001, SCR-002, SCR-008, SCR-013, SCR-018, SCR-019
- **Wireframe References**: [SCR-001](Hi-Fi/wireframe-SCR-001-login.html), [SCR-008](Hi-Fi/wireframe-SCR-008-manual-intake.html)
- **Description**: Single-line text input with label, optional helper text, and inline error message (UXR-603)
- **Variants**: Default, with helper text, with error, with PHI lock icon (Right icon slot)
- **Interactive States**: Default (neutral-300 border), Focus (brand-500 border + focus ring), Error (error-default border), Disabled (neutral-100 bg)
- **Responsive Behaviour**: Full-width on all breakpoints
- **Accessibility**: `for`/`id` label pairing; error state uses `aria-describedby` pointing to error text element; PHI fields: `aria-label` includes "(sensitive data)"

#### FileDropzone

- **Type**: Interactive
- **Used In Screens**: SCR-010
- **Wireframe References**: [SCR-010](Hi-Fi/wireframe-SCR-010-document-upload.html)
- **Description**: Drag-and-drop file upload area; supports PDF/DOCX/JPG/PNG; max 25MB per file; shows accepted file types
- **Variants**: Default, Drag-over (brand-500 border + brand-50 bg), Uploading, Error (error border)
- **Interactive States**: Default, Hover (brand-400 border), Drag-over, Error
- **Responsive Behaviour**: Full width on all breakpoints; height reduces on mobile (96px → 160px)
- **Accessibility**: `role="region"`, `aria-label="File upload area"`; file input `<input type="file">` accessible by keyboard; `aria-describedby` pointing to accepted-types text

### Content Components

#### SlotCard

- **Type**: Content
- **Used In Screens**: SCR-004, SCR-005
- **Wireframe References**: [SCR-004](Hi-Fi/wireframe-SCR-004-slot-search.html), [SCR-005](Hi-Fi/wireframe-SCR-005-slot-selection.html)
- **Description**: Horizontal card showing appointment time, provider name, location, duration, and availability; clickable to select
- **Variants**: Available (white bg), Selected (brand-50 bg + brand-500 border), Unavailable (neutral-50 + neutral-400 text), Preferred (Star icon)
- **Interactive States**: Default, Hover (brand-100 border), Selected (brand-50 bg + brand-500 border + focus ring), Unavailable (disabled interaction)
- **Responsive Behaviour**: Full-width on mobile; 2-column grid on tablet; 3-column grid on desktop
- **Accessibility**: `role="radio"` in a `role="radiogroup"`; `aria-checked` on selected; keyboard: Space/Enter to select

#### ConflictCard

- **Type**: Content
- **Used In Screens**: SCR-015, SCR-012 (alert banners)
- **Wireframe References**: [SCR-015](Hi-Fi/wireframe-SCR-015-conflict-review.html)
- **Description**: Card with left severity border (4px); conflict title; affected medications/conditions; SeverityBadge; resolve/dismiss actions
- **Variants**: Critical (red-600 border), High (orange-600 border), Medium (amber-600 border), Low (slate-500 border)
- **Interactive States**: Default, Hover (slight elevation), Expanded (detail view), Resolving (loading state on action buttons)
- **Responsive Behaviour**: Full-width on all breakpoints; action buttons stack on mobile
- **Accessibility**: `role="article"`, `aria-label="Conflict: [title], [severity] severity"`; resolve button `aria-label="Resolve conflict: [title]"`

#### CodeSuggestionCard

- **Type**: Content
- **Used In Screens**: SCR-016
- **Wireframe References**: [SCR-016](Hi-Fi/wireframe-SCR-016-coding-workspace.html)
- **Description**: Card for each AI-suggested ICD-10 or CPT code; shows code + description + confidence score + AiBadge; approve/reject actions; expandable EvidencePanel
- **Variants**: AI-suggested (violet-50 bg + AiBadge), Approved (green border + Approved badge), Rejected (neutral-100 bg + strikethrough), Manual (white bg, no AiBadge)
- **Interactive States**: Default, Expanded (evidence visible), Approving (loading), Approved, Rejected
- **Responsive Behaviour**: Full-width; evidence panel collapses on mobile
- **Accessibility**: `role="article"`; code value in `<code>` element (monospace); approve button `aria-label="Approve code [code]"`; rejected card `aria-label="Rejected"`

#### DataTable

- **Type**: Content
- **Used In Screens**: SCR-013, SCR-018, SCR-019
- **Wireframe References**: [SCR-013](Hi-Fi/wireframe-SCR-013-same-day-queue.html), [SCR-019](Hi-Fi/wireframe-SCR-019-audit-log.html)
- **Description**: Sortable, filterable table with pagination; left-aligned text columns, right-aligned numeric columns; row hover state; bulk selection
- **Variants**: Default, with bulk selection checkboxes, with row actions (inline buttons), with expandable rows
- **Interactive States**: Default, Row-hover (neutral-50 bg), Row-selected (brand-50 bg), Sort-active column (bold header + icon), Loading (skeleton rows)
- **Responsive Behaviour**: Desktop: full column display; Tablet: hide low-priority columns; Mobile: card-based layout with accordion for details
- **Accessibility**: `<table>` with proper `<thead>`, `<th scope="col">`, `<tbody>`; sortable column `aria-sort="ascending|descending"`; row checkbox `aria-label="Select row: [name]"`

### Feedback Components

#### Modal

- **Type**: Feedback
- **Used In Screens**: SCR-005, SCR-015, SCR-016, SCR-017, SCR-018, SCR-020
- **Wireframe References**: [SCR-020](Hi-Fi/wireframe-SCR-020-session-timeout.html), [SCR-018](Hi-Fi/wireframe-SCR-018-user-management.html)
- **Description**: Centred overlay modal with backdrop (rgba(0,0,0,0.48)); header / body / footer sections; max-width 560px; enters via opacity+translateY animation 300ms
- **Variants**: Standard (form/confirmation), Alert (critical — no close via backdrop click), Session Timeout (countdown timer)
- **Interactive States**: Open (visible + focus trapped), Loading-action (primary button in loading state), Closed
- **Responsive Behaviour**: Desktop: 560px max-width centred; Mobile: slides up as bottom sheet (full-width, rounded-top)
- **Accessibility**: `role="dialog"`, `aria-modal="true"`, `aria-labelledby="[modal-heading-id]"`; ESC to close (except critical alerts); focus returns to trigger on close

#### Skeleton

- **Type**: Feedback
- **Used In Screens**: SCR-007 (AI chat), SCR-011 (upload status), SCR-012 (dashboard load), SCR-016 (suggestions loading)
- **Wireframe References**: [SCR-007](Hi-Fi/wireframe-SCR-007-ai-intake.html), [SCR-012](Hi-Fi/wireframe-SCR-012-staff-dashboard.html)
- **Description**: Animated shimmer placeholder replacing content regions during data fetch; appears within 200ms of action (UXR-501)
- **Variants**: Text-line (various widths), Chat-bubble, Card-block, Table-row
- **Accessibility**: `aria-busy="true"` on container while loading; `role="status"` with sr-only "Loading…" text

### Clinical-Specific Components

#### AiBadge

- **Type**: Clinical
- **Used In Screens**: SCR-007, SCR-012, SCR-014, SCR-016, SCR-017
- **Wireframe References**: [SCR-016](Hi-Fi/wireframe-SCR-016-coding-workspace.html), [SCR-007](Hi-Fi/wireframe-SCR-007-ai-intake.html)
- **Description**: Inline badge with Sparkle icon (12px) + "AI Suggested" label; violet-50 bg + violet-700 text; applied to every AI-generated data point (UXR-403)
- **Variants**: Default; compact (icon-only for tight spaces)
- **Interactive States**: Static (no interaction)
- **Accessibility**: `aria-label="AI Suggested content"` on container; icon decorative `aria-hidden="true"`
- **Implementation Notes**: MUST be present on all AI-generated content; never omit — required for UXR-403 compliance

#### SeverityBadge

- **Type**: Clinical
- **Used In Screens**: SCR-014, SCR-015, SCR-016, SCR-017
- **Wireframe References**: [SCR-015](Hi-Fi/wireframe-SCR-015-conflict-review.html)
- **Description**: Status chip for clinical conflict severity: Critical (red), High (orange), Medium (amber), Low (blue-grey) — per UXR-402
- **Variants**: Critical, High, Medium, Low
- **Accessibility**: Never rely on colour alone — severity text always visible in the badge; `aria-label="Severity: Critical"` for screen readers

#### CountdownTimer

- **Type**: Clinical
- **Used In Screens**: SCR-020
- **Wireframe References**: [SCR-020](Hi-Fi/wireframe-SCR-020-session-timeout.html)
- **Description**: MM:SS digital countdown; neutral colour at >60s; error-default colour at ≤60s; red pulse animation at ≤30s
- **Accessibility**: `aria-live="assertive"` updates every 30s (not every second to avoid SR spam); `aria-label="Session expires in X minutes Y seconds"` on the timer element

#### ChatBubble

- **Type**: Clinical
- **Used In Screens**: SCR-007
- **Wireframe References**: [SCR-007](Hi-Fi/wireframe-SCR-007-ai-intake.html)
- **Description**: Two variants — AI (violet-50 bg, left-aligned, with AiBadge above) and Patient (brand-500 bg, white text, right-aligned); loading state = 3 animated dots
- **Variants**: AI message, Patient message, AI loading (3-dot animation)
- **Accessibility**: Chat thread has `role="log"`, `aria-live="polite"`; each message has appropriate `aria-label`

#### EvidencePanel

- **Type**: Clinical
- **Used In Screens**: SCR-016, SCR-017
- **Wireframe References**: [SCR-016](Hi-Fi/wireframe-SCR-016-coding-workspace.html)
- **Description**: Collapsible panel showing source document excerpt that supports an AI suggestion; shows document name, page number, highlighted text excerpt
- **Variants**: Collapsed (header only), Expanded (evidence text visible)
- **Accessibility**: Collapsible via `aria-expanded`; evidence text in `<blockquote>` with `cite` attribute pointing to document source

#### InsuranceStatusBanner

- **Type**: Clinical
- **Used In Screens**: SCR-009
- **Wireframe References**: [SCR-009](Hi-Fi/wireframe-SCR-009-intake-review.html)
- **Description**: Inline banner showing insurance pre-check result: Valid (success-surface bg), Unknown (warning-surface bg, non-blocking), Invalid (error-surface bg)
- **Variants**: Valid, Unknown (informational — patient can proceed), Invalid (blocking — patient must update policy)
- **Accessibility**: `role="status"` for Valid; `role="alert"` for Invalid; status label always text, not colour-only

---

## Component Relationships

```text
App Shell
├── Sidebar Navigation
│   ├── Logo
│   └── NavItem (×N — role-scoped)
├── Header / TopBar
│   ├── Page Title / Breadcrumb
│   ├── Session Countdown Badge
│   └── Avatar Dropdown
│       └── Menu (Profile, Sign Out)
└── Page Content
    ├── [Per-screen content]
    │   ├── Card
    │   │   ├── StatusBadge
    │   │   └── Button
    │   ├── DataTable
    │   │   ├── DataTable.Row
    │   │   │   ├── SeverityBadge
    │   │   │   └── StatusBadge
    │   │   └── DataTable.Pagination
    │   └── ConflictCard / CodeSuggestionCard
    │       ├── SeverityBadge / AiBadge
    │       └── EvidencePanel (collapsible)
    └── Modal (portal — rendered outside page content)
        ├── Modal.Header
        ├── Modal.Body
        └── Modal.Footer
            └── Button (×2)
```

---

## Component States Matrix

| Component | Default | Hover | Active | Focus | Disabled | Error | Loading | Empty |
|---|---|---|---|---|---|---|---|---|
| Button | x | x | x | x | x | — | x | — |
| TextField | x | x | — | x | x | x | — | — |
| SlotCard | x | x | x | x | — | — | — | — |
| DataTable | x | x | — | x | — | — | x | x |
| Modal | x | — | — | x | — | — | x | — |
| ConflictCard | x | x | — | — | — | — | x | — |
| CodeSuggestionCard | x | x | — | — | — | — | x | — |
| FileDropzone | x | x | x | x | x | x | x | — |
| Skeleton | — | — | — | — | — | — | x | — |
| InsuranceStatusBanner | — | — | — | — | — | x | x | — |
| ChatBubble | x | — | — | — | — | x | x | — |
| CountdownTimer | x | — | — | — | — | x | — | — |

---

## Reusability Analysis

| Component | Reuse Count | Screens | Recommendation |
|---|---|---|---|
| Button | 21 | All screens | Shared component — 4 variants |
| TextField | 6 | SCR-001, SCR-002, SCR-008, SCR-013, SCR-018 | Shared component |
| Card | 10 | SCR-003, SCR-006, SCR-012, SCR-013, SCR-014, SCR-015, SCR-016, SCR-017, SCR-018, SCR-019 | Shared component with `card-severity-*` variant |
| AiBadge | 5 | SCR-007, SCR-012, SCR-014, SCR-016, SCR-017 | Shared clinical component; singleton import |
| SeverityBadge | 4 | SCR-014, SCR-015, SCR-016, SCR-017 | Shared clinical component |
| Modal | 5 | SCR-005, SCR-016, SCR-017, SCR-018, SCR-020 | Shared portal component |
| Sidebar Navigation | All auth | All authenticated screens | App-shell level — render once |

---

## Responsive Breakpoints Summary

| Breakpoint | Width | Components Affected | Key Adaptations |
|---|---|---|---|
| Mobile | 375px | Sidebar, DataTable, Modal, Button, SlotCard | Sidebar → hidden (BottomNav); DataTable → card layout; Modal → bottom sheet; Button → full-width; SlotCard → stacked |
| Tablet | 768px | Sidebar, DataTable, Modal, Tabs | Sidebar → icon-only collapsed; DataTable → fewer columns; Modal → centred 90vw; Tabs → scrollable |
| Desktop | 1440px | All | Standard multi-column layout; sidebar 240px expanded |

---

## Implementation Priority Matrix

### High Priority (Core Components)

- [ ] **Button** — Used in every screen; blocks all user flows
- [ ] **TextField** — Required for all forms; blocks SCR-001 auth
- [ ] **Sidebar Navigation** — App shell; blocks all authenticated navigation
- [ ] **Header / TopBar** — Session countdown UXR-204 compliance
- [ ] **SlotCard** — Critical patient booking flow (FL-001, FL-002)
- [ ] **DataTable** — Staff queue (SCR-013) and admin (SCR-018, SCR-019)
- [ ] **Modal** — Session timeout (SCR-020) + approval gates (SCR-016)
- [ ] **AiBadge** — UXR-403 compliance — all AI content must show badge
- [ ] **SeverityBadge** — UXR-402 compliance — clinical severity coding
- [ ] **ConflictCard** — Staff conflict review workflow (FL-006)
- [ ] **CodeSuggestionCard** — AI coding approval workflow (FL-006)

### Medium Priority (Feature Components)

- [ ] **ChatBubble** — AI intake (FL-001); fallback to manual form if delayed
- [ ] **EvidencePanel** — AI coding evidence display; collapses gracefully
- [ ] **FileDropzone** — Document upload (FL-004)
- [ ] **ProgressCard** — Upload status (SCR-011); UXR-003 compliance
- [ ] **InsuranceStatusBanner** — Pre-check result display (SCR-009)
- [ ] **CountdownTimer** — Session timeout warning (UXR-204)

### Low Priority (Enhancement Components)

- [ ] **Skeleton** — Loading state polish (all async-heavy screens)
- [ ] **DateRangePicker** — Admin audit log filter only (SCR-019)
- [ ] **BottomNav** — Mobile navigation pattern

---

## Framework-Specific Notes

**Detected Framework**: React 18 / Next.js 14
**Component Library**: Custom design system (IBM Plex Sans font; Lucide React icons)

### Framework Patterns Applied

- **Server Components (RSC)**: Static/data-fetching components (Breadcrumb, DataTable initial data)
- **Client Components**: All interactive components (Button, TextField, Modal, ChatBubble, CountdownTimer)
- **Portal**: Modal and Drawer rendered via `ReactDOM.createPortal` to `document.body`
- **Context**: Session timeout state shared via `SessionContext` (all authenticated screens)

### Component Library Mappings

| Wireframe Component | Next.js Pattern | Customisation Required |
|---|---|---|
| Button | Custom `<Button>` client component | 4 variants × 3 sizes × loading state |
| TextField | Custom controlled input | PHI lock icon slot; inline error message |
| Modal | Portal + `useEffect` focus trap | Backdrop click dismiss; ESC key handler |
| DataTable | TanStack Table v8 (recommended) | Clinical-specific column renderers |
| Sidebar | Next.js `<Link>` for nav items | Role-scoped rendering; active detection via `usePathname` |
| AiBadge | Static functional component | Sparkle SVG icon (Lucide) |

---

## Accessibility Considerations

| Component | ARIA Attributes | Keyboard Navigation | Screen Reader Notes |
|---|---|---|---|
| Sidebar Navigation | `role="navigation"`, `aria-label="Main navigation"`, `aria-current="page"` | Tab to navigate; Enter to select | Announces section label |
| Button (Loading) | `aria-busy="true"`, `aria-label="Processing…"` | Disabled during loading | Announces state change |
| DataTable | `<table>`, `<th scope="col">`, `aria-sort` | Arrow keys for rows; Enter to expand | Column sort announced |
| Modal | `role="dialog"`, `aria-modal="true"`, `aria-labelledby` | Tab trap; ESC to close | Announces title on open |
| ChatBubble thread | `role="log"`, `aria-live="polite"` | N/A (read-only) | New messages announced |
| CountdownTimer | `aria-live="assertive"` (30s intervals) | N/A | Critical: "2 minutes remaining" |
| FileDropzone | `role="region"`, `aria-label="File upload"` | Enter to open browser picker | Drag state announced |
| AiBadge | `aria-label="AI Suggested"` on container | N/A (decorative) | Announces AI origin |
| SeverityBadge | `aria-label="Severity: [level]"` | N/A | Severity level announced |

---

## Design System Integration

### Components Matching Design System Tokens

- [x] Button — uses `--brand-500`, `--brand-600`, `--error`, spacing tokens
- [x] TextField — uses `--neutral-300` border, `--brand-500` focus, `--error` error state
- [x] Card — uses `--surface-card`, `--neutral-200` border, `--shadow-sm`
- [x] AiBadge — uses `--ai-surface`, `--ai` (violet-600), Sparkle Lucide icon
- [x] SeverityBadge — uses severity token map (UXR-402)
- [x] Modal — uses `--surface-card`, `--shadow-lg`, `--surface-overlay` backdrop
- [x] DataTable — uses `--neutral-100` header bg, `--neutral-200` border
- [x] InsuranceStatusBanner — uses semantic success/warning/error surface tokens

### New Patterns to Document in Design System

- [ ] **ConflictCard** — left-border severity pattern not explicitly in designsystem.md; add `card-severity-*` variant
- [ ] **CodeSuggestionCard** — AI-surface card with approval state transitions; add to designsystem.md component specs
- [ ] **ProgressCard** — Per-document extraction progress with status badge overlay; add to designsystem.md
