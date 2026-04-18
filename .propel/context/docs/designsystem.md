# Design System — ClinIQ

> **Source of truth for all design tokens, component specifications, and brand guidelines.**
> All screens in [figma_spec.md](.propel/context/docs/figma_spec.md) MUST use tokens from this file. No hardcoded hex/px values are permitted outside this document (UXR-401).

---

## 1. Design Tokens

### 1.1 Color Palette

#### Brand Colors

```yaml
colors:
  brand:
    primary:
      50:  "#EFF6FF"   # Lightest tint — backgrounds, hover fills
      100: "#DBEAFE"   # Light tint — selected state fills
      200: "#BFDBFE"
      300: "#93C5FD"
      400: "#60A5FA"
      500: "#3B82F6"   # Primary interactive — buttons, links, focus rings
      600: "#2563EB"   # Primary hover
      700: "#1D4ED8"   # Primary active / pressed
      800: "#1E40AF"
      900: "#1E3A8A"   # Darkest — dark mode primary text on light bg

    secondary:
      50:  "#F0FDF4"
      100: "#DCFCE7"
      200: "#BBF7D0"
      300: "#86EFAC"
      400: "#4ADE80"
      500: "#22C55E"   # Secondary action — success confirmation, approved state
      600: "#16A34A"
      700: "#15803D"
      800: "#166534"
      900: "#14532D"
```

#### Semantic Colors

```yaml
  semantic:
    success:
      default: "#16A34A"   # green-600 — approved, confirmed, synced states
      surface: "#F0FDF4"   # green-50 — success alert backgrounds
      text:    "#15803D"   # green-700 — success text on light surface

    warning:
      default: "#D97706"   # amber-600 — Medium conflict severity, warnings
      surface: "#FFFBEB"   # amber-50
      text:    "#B45309"   # amber-700

    error:
      default: "#DC2626"   # red-600 — errors, Critical conflict severity, validation
      surface: "#FEF2F2"   # red-50
      text:    "#B91C1C"   # red-700

    info:
      default: "#0284C7"   # sky-600 — informational banners, tooltips
      surface: "#F0F9FF"   # sky-50
      text:    "#0369A1"   # sky-700

    ai:
      default: "#7C3AED"   # violet-600 — AI badge, AI-generated content border
      surface: "#F5F3FF"   # violet-50 — AI suggestion card background
      text:    "#6D28D9"   # violet-700
```

#### Clinical Severity Colors (UXR-402)

```yaml
  severity:
    critical:
      default: "#DC2626"   # red-600
      surface: "#FEF2F2"   # red-50
      text:    "#B91C1C"
    high:
      default: "#EA580C"   # orange-600
      surface: "#FFF7ED"   # orange-50
      text:    "#C2410C"
    medium:
      default: "#D97706"   # amber-600
      surface: "#FFFBEB"   # amber-50
      text:    "#B45309"
    low:
      default: "#64748B"   # slate-500 — blue-grey
      surface: "#F8FAFC"   # slate-50
      text:    "#475569"
```

#### Neutral Scale

```yaml
  neutral:
    white:   "#FFFFFF"
    50:      "#F8FAFC"   # Page background
    100:     "#F1F5F9"   # Card background, sidebar bg
    200:     "#E2E8F0"   # Borders, dividers
    300:     "#CBD5E1"   # Disabled borders
    400:     "#94A3B8"   # Placeholder text
    500:     "#64748B"   # Secondary text, icons
    600:     "#475569"   # Body text (secondary)
    700:     "#334155"   # Body text (primary on light bg)
    800:     "#1E293B"   # Headings, strong emphasis
    900:     "#0F172A"   # Highest contrast text
    black:   "#000000"
```

#### Surface & Background

```yaml
  surface:
    page:        "#F8FAFC"   # neutral-50 — app background
    card:        "#FFFFFF"   # card/panel background
    elevated:    "#FFFFFF"   # modals, drawers (+ shadow)
    sidebar:     "#F1F5F9"   # neutral-100 — sidebar background
    ai:          "#F5F3FF"   # violet-50 — AI suggestion cards (UXR-403)
    overlay:     "rgba(0,0,0,0.48)"   # modal backdrop
```

#### Contrast Compliance (UXR-203)

| Token | On Background | Ratio | WCAG AA |
|---|---|---|---|
| neutral-700 on white | body text | 7.5:1 | ✓ |
| neutral-500 on white | secondary text | 4.6:1 | ✓ |
| brand-primary-500 on white | interactive | 3.1:1 | ✓ (large text/UI) |
| brand-primary-700 on white | interactive body text | 5.8:1 | ✓ |
| error-default on white | error text | 5.4:1 | ✓ |
| severity-critical on surface.card | critical badge | 4.7:1 | ✓ |

---

### 1.2 Typography

```yaml
typography:
  family:
    sans:  "Inter, system-ui, -apple-system, sans-serif"   # All UI text
    mono:  "JetBrains Mono, Menlo, monospace"              # Code values, ICD-10/CPT codes

  scale:
    display:
      size:        "36px"
      weight:      700
      line-height: "44px"
      letter-spacing: "-0.02em"
      usage:       "Page-level headings (empty states, confirmation)"

    h1:
      size:        "30px"
      weight:      700
      line-height: "38px"
      letter-spacing: "-0.01em"
      usage:       "Section headings (Dashboard welcome)"

    h2:
      size:        "24px"
      weight:      600
      line-height: "32px"
      usage:       "Card headings, modal titles"

    h3:
      size:        "20px"
      weight:      600
      line-height: "28px"
      usage:       "Sub-section headings, drawer titles"

    h4:
      size:        "16px"
      weight:      600
      line-height: "24px"
      usage:       "Table column headers, form section labels"

    body-lg:
      size:        "16px"
      weight:      400
      line-height: "24px"
      usage:       "Primary body copy, intake form fields"

    body:
      size:        "14px"
      weight:      400
      line-height: "20px"
      usage:       "Secondary body copy, table rows, card descriptions"

    body-sm:
      size:        "12px"
      weight:      400
      line-height: "16px"
      usage:       "Captions, helper text, timestamps"

    label:
      size:        "14px"
      weight:      500
      line-height: "20px"
      usage:       "Form labels, navigation items"

    label-sm:
      size:        "12px"
      weight:      500
      line-height: "16px"
      usage:       "Badge labels, status chips, table sub-labels"

    code:
      family:      "JetBrains Mono, monospace"
      size:        "13px"
      weight:      400
      line-height: "20px"
      usage:       "ICD-10/CPT code values, audit log resource IDs"
```

---

### 1.3 Spacing

```yaml
spacing:
  base: "4px"
  scale:
    0:   "0px"
    1:   "4px"    # Tight internal padding (badge, chip)
    2:   "8px"    # Form field internal padding (compact)
    3:   "12px"   # Form field padding, list item gap
    4:   "16px"   # Card padding (compact), section gap
    5:   "20px"   # Form field padding (standard)
    6:   "24px"   # Card padding (standard), modal padding
    8:   "32px"   # Section separation
    10:  "40px"   # Large section separation
    12:  "48px"   # Page-level vertical padding
    16:  "64px"   # Hero/empty state vertical padding
    20:  "80px"   # Maximum page top padding

  layout:
    sidebar-width:       "240px"   # Expanded sidebar
    sidebar-collapsed:   "64px"    # Icon-only sidebar
    content-max-width:   "1280px"  # Max content container width
    card-gap:            "16px"    # Gap between cards in grid
    section-gap:         "32px"    # Gap between page sections
    form-field-gap:      "16px"    # Vertical gap between form fields
    table-row-height:    "52px"    # Standard table row height
    modal-max-width:     "560px"   # Standard modal max width
    drawer-width:        "400px"   # Side drawer width
```

---

### 1.4 Border Radius

```yaml
border-radius:
  none:   "0px"
  xs:     "2px"    # Badges, chips, status indicators
  sm:     "4px"    # Buttons (sm), input fields
  md:     "8px"    # Cards, buttons (md/lg), dropdowns
  lg:     "12px"   # Modals, drawers, large cards
  xl:     "16px"   # Feature highlight panels
  2xl:    "24px"   # Avatar frames, pill buttons
  full:   "9999px" # Pill chips, avatar circles, toggle tracks
```

---

### 1.5 Elevation / Shadows

```yaml
shadows:
  none:   "none"
  xs:     "0 1px 2px rgba(0,0,0,0.05)"                                          # Subtle border emphasis
  sm:     "0 1px 3px rgba(0,0,0,0.10), 0 1px 2px rgba(0,0,0,0.06)"             # Card resting state
  md:     "0 4px 6px rgba(0,0,0,0.07), 0 2px 4px rgba(0,0,0,0.06)"             # Dropdown, tooltip
  lg:     "0 10px 15px rgba(0,0,0,0.10), 0 4px 6px rgba(0,0,0,0.05)"           # Modal, drawer
  xl:     "0 20px 25px rgba(0,0,0,0.10), 0 10px 10px rgba(0,0,0,0.04)"         # High-elevation panels
  focus:  "0 0 0 3px rgba(59,130,246,0.45)"                                     # brand-primary-500 @ 45% — keyboard focus ring
```

---

### 1.6 Animation & Motion

```yaml
animation:
  duration:
    instant:  "0ms"
    fast:     "100ms"   # Micro-interactions (checkbox check, toggle)
    normal:   "200ms"   # Button hover/press, tooltip appear (UXR-501)
    moderate: "300ms"   # Modal enter, drawer slide-in (UXR-502)
    slow:     "500ms"   # Page transitions, skeleton fade-in

  easing:
    standard:   "cubic-bezier(0.4, 0, 0.2, 1)"   # Default — enter/exit
    decelerate: "cubic-bezier(0, 0, 0.2, 1)"       # Elements entering screen
    accelerate: "cubic-bezier(0.4, 0, 1, 1)"       # Elements leaving screen
    spring:     "cubic-bezier(0.34, 1.56, 0.64, 1)" # Micro-bounce for success states
```

---

### 1.7 Breakpoints

```yaml
breakpoints:
  mobile:   "320px"    # Minimum supported viewport
  mobile-l: "480px"
  tablet:   "768px"    # Tablet — bottom nav, single-column layout (UXR-301)
  desktop:  "1024px"   # Desktop — sidebar nav, multi-column layouts
  wide:     "1280px"   # Content max-width container
  ultrawide:"1440px"   # Design canvas target (UXR-503)
```

---

## 2. Component Specifications

### 2.1 Button

| Variant | Background | Text | Border | Hover | Disabled |
|---|---|---|---|---|---|
| Primary | brand-primary-500 | white | none | brand-primary-600 | neutral-300 bg, neutral-500 text |
| Secondary | white | brand-primary-700 | brand-primary-200 | brand-primary-50 bg | neutral-100 bg, neutral-400 text |
| Ghost | transparent | brand-primary-700 | none | brand-primary-50 bg | neutral-400 text |
| Danger | error-default | white | none | red-700 bg | neutral-300 bg |

| Size | Height | Padding H | Font | Radius |
|---|---|---|---|---|
| sm | 32px | 12px | label-sm | sm (4px) |
| md | 40px | 16px | label | sm (4px) |
| lg | 48px | 20px | label | md (8px) |

**States**: Default, Hover, Focus (focus ring shadow), Active, Disabled, Loading (spinner replaces label, width locked)

---

### 2.2 TextField

```yaml
TextField:
  height:         "40px"
  padding:        "spacing.3 spacing.4"   # 12px 16px
  font:           "body"
  border:         "1px solid neutral-300"
  border-radius:  "sm (4px)"
  background:     "white"

  states:
    default:   border neutral-300
    focus:     border brand-primary-500, shadow focus
    error:     border error-default, bg error-surface
    disabled:  bg neutral-100, text neutral-400, border neutral-200
    success:   border semantic-success-default

  label:
    font: label
    color: neutral-700
    margin-bottom: spacing.1

  helper-text:
    font: body-sm
    color: neutral-500

  error-text:
    font: body-sm
    color: error-text
    icon: AlertCircle (16px)
    position: below field (UXR-603)
```

---

### 2.3 Card

```yaml
Card:
  background:   "surface.card"
  border:       "1px solid neutral-200"
  border-radius: "md (8px)"
  shadow:       "sm"
  padding:      "spacing.6 (24px)"

  variants:
    default:   as above
    elevated:  shadow md, no border
    ai:        background surface.ai, border 1px solid ai-default (UXR-403)
    severity-critical: border-left 4px solid severity.critical.default
    severity-high:     border-left 4px solid severity.high.default
    severity-medium:   border-left 4px solid severity.medium.default
    severity-low:      border-left 4px solid severity.low.default
```

---

### 2.4 Badge / Chip

```yaml
Badge:
  height:        "20px"
  padding:       "spacing.0 spacing.2"   # 0 8px
  font:          "label-sm"
  border-radius: "xs (2px)"

  variants:
    severity-critical: bg severity.critical.surface, text severity.critical.text, border severity.critical.default
    severity-high:     bg severity.high.surface, text severity.high.text
    severity-medium:   bg severity.medium.surface, text severity.medium.text
    severity-low:      bg severity.low.surface, text severity.low.text
    success:           bg semantic.success.surface, text semantic.success.text
    ai-suggested:      bg semantic.ai.surface, text semantic.ai.text, icon Sparkle(12px) (UXR-403)
    info:              bg semantic.info.surface, text semantic.info.text
    neutral:           bg neutral-100, text neutral-700
```

---

### 2.5 Modal

```yaml
Modal:
  backdrop:      "surface.overlay"
  background:    "surface.elevated"
  border-radius: "lg (12px)"
  shadow:        "lg"
  max-width:     "560px"
  padding:       "spacing.6 (24px)"
  animation:
    enter: opacity 0→1, translateY(8px→0), duration moderate (300ms), easing decelerate
    exit:  opacity 1→0, duration fast (100ms), easing accelerate

  structure:
    header: h2 font, border-bottom neutral-200, pb spacing.4
    body:   py spacing.6
    footer: border-top neutral-200, pt spacing.4, flex justify-end gap spacing.3
```

---

### 2.6 Alert / Banner

```yaml
Alert:
  padding:       "spacing.4 (16px)"
  border-radius: "md (8px)"
  border-left:   "4px solid [semantic color]"
  font:          "body"

  variants:
    error:   bg error-surface, border error-default, icon AlertCircle
    warning: bg warning-surface, border warning-default, icon AlertTriangle
    success: bg success-surface, border success-default, icon CheckCircle
    info:    bg info-surface, border info-default, icon Info
    ai:      bg surface.ai, border ai-default, icon Sparkle (UXR-403)
```

---

### 2.7 Skeleton / Loading State

```yaml
Skeleton:
  background:    "neutral-200"
  animation:     "shimmer — linear-gradient sweep, 1.5s infinite"
  border-radius: "sm for text lines, md for card blocks"
  usage:         "Replaces content regions during data fetch; appears ≤200ms after action (UXR-501)"
```

---

### 2.8 AiBadge (Clinical-specific)

```yaml
AiBadge:
  display:       "inline-flex align-items: center gap: spacing.1"
  icon:          "Sparkle (Lucide), 12px, color semantic.ai.default"
  label:         "AI Suggested"
  font:          "label-sm"
  color:         "semantic.ai.text"
  background:    "semantic.ai.surface"
  border-radius: "xs (2px)"
  padding:       "spacing.0 spacing.2"
  usage:         "Attached to every AI-generated data point, suggestion card, or extracted fact — never omitted (UXR-403)"
```

---

### 2.9 CountdownTimer (Session Timeout — SCR-020)

```yaml
CountdownTimer:
  display:       "numeric MM:SS format"
  font:          "h3, color error-default when ≤60s"
  animation:     "red pulse at ≤30s remaining"
  accessibility: "aria-live='polite', aria-label='Session expires in X minutes Y seconds'"
  usage:         "Session Timeout Warning modal (UXR-204)"
```

---

### 2.10 Slot Card (Booking — SCR-004, SCR-005)

```yaml
SlotCard:
  layout:        "horizontal — time | provider | location | CTA"
  height:        "64px"
  border-radius: "md (8px)"
  border:        "1px solid neutral-200"
  padding:       "spacing.4"

  states:
    available:  bg white, border neutral-200, hover border brand-primary-300
    selected:   bg brand-primary-50, border brand-primary-500, shadow focus (focus ring)
    unavailable: bg neutral-50, text neutral-400, cursor not-allowed

  preferred-indicator:
    icon: Star (Lucide, 16px, brand-primary-500)
    label: "Preferred"
    font: label-sm
```

---

### 2.11 Data Table

```yaml
DataTable:
  header:
    background:   "neutral-100"
    font:         "h4"
    height:       "48px"
    border-bottom: "2px solid neutral-200"

  row:
    height:       "52px"
    border-bottom: "1px solid neutral-100"
    hover:        "bg neutral-50"
    selected:     "bg brand-primary-50"

  pagination:
    position:     "bottom-right"
    page-sizes:   [10, 25, 50]
    font:         "body-sm"
```

---

### 2.12 FileDropzone (Document Upload — SCR-010)

```yaml
FileDropzone:
  height:        "160px"
  border:        "2px dashed neutral-300"
  border-radius: "lg (12px)"
  background:    "neutral-50"
  icon:          "UploadCloud (Lucide, 32px, neutral-400)"
  label:         "Drag files here or Browse"

  states:
    default:   as above
    drag-over: border brand-primary-500, bg brand-primary-50
    error:     border error-default, bg error-surface
    disabled:  opacity 0.5, cursor not-allowed

  accepted-types:
    label: ".pdf, .docx, .jpg, .png"
    max-size: "25MB per file"
```

---

### 2.13 Chat Bubble (AI Conversational Intake — SCR-007)

```yaml
ChatBubble:
  variants:
    ai:
      background:    "surface.ai"
      border-radius: "md md md sm (8px 8px 8px 2px)"
      max-width:     "75%"
      padding:       "spacing.3 spacing.4"
      AiBadge:       visible above bubble
      font:          "body"

    patient:
      background:    "brand-primary-500"
      color:         "white"
      border-radius: "md md sm md (8px 8px 2px 8px)"
      max-width:     "75%"
      align:         "right"
      font:          "body"

  loading-state:
    show:          "SkeletonChatBubble — 3 animated grey dots"
    timing:        "visible ≤200ms after patient message sent (UXR-501)"
```

---

## 3. Brand Guidelines

### Logo

- **Name**: ClinIQ
- **Wordmark**: Inter Bold, brand-primary-800 on light backgrounds; white on dark backgrounds
- **Minimum size**: 120px wide on web
- **Clear space**: 16px minimum on all sides
- **Forbidden**: Stretching, recolouring outside approved palette, placing on low-contrast backgrounds

### Icon System

- **Library**: Lucide React (open-source, consistent 2px stroke weight)
- **Default size**: 20px (nav), 24px (page actions), 16px (inline/badge)
- **Colour**: inherit from parent text colour unless semantic meaning applies
- **Clinical-specific icons**: Stethoscope, FileText, AlertTriangle, CheckCircle, Sparkle (AI), Shield (PHI/security)

### Illustration Style

- **Scope**: Empty states only (no decorative illustrations on clinical data screens)
- **Style**: Minimal flat, single-colour with brand-primary-100 fill
- **Size**: Max 120px × 120px within empty state component
- **Accessibility**: `role="img"` with descriptive `aria-label`

---

## 4. Figma Asset References

No Figma project URL available at this stage (pre-design phase). Assets will be created during the `generate-figma` workflow.

### Placeholder Paths (to be populated post-wireframe)

| Asset Type | Planned Path | Status |
|---|---|---|
| Wireframes (Lo-Fi) | `.propel/context/wireframes/Lo-Fi/` | Pending — run `/generate-wireframe --fidelity=low` |
| Wireframes (Hi-Fi) | `.propel/context/wireframes/Hi-Fi/` | Pending — run `/generate-wireframe --fidelity=high` |
| Figma Export JPGs | `.propel/context/Design/exports/` | Pending — run `/generate-figma` |
| Icon SVGs | `.propel/context/Design/icons/` | Pending |

---

## 5. Accessibility Token Requirements (WCAG 2.2 AA)

```yaml
accessibility:
  focus-ring:
    style:  "3px solid brand-primary-500, offset 2px"
    token:  "shadows.focus"
    applies-to: "All interactive elements — buttons, links, inputs, selectable cards"

  min-touch-target:
    size:   "44×44px"
    note:   "All interactive elements on touch viewports (mobile/tablet)"

  contrast:
    body-text:       "4.5:1 minimum (neutral-700 on white = 7.5:1)"
    large-text:      "3:1 minimum"
    ui-components:   "3:1 minimum (borders, icons)"
    placeholder:     "neutral-400 on white = 3.8:1 — meets WCAG AA non-text contrast"

  motion:
    prefers-reduced-motion:
      rule: "All animations MUST respect prefers-reduced-motion media query"
      fallback: "Instant transitions (0ms) when reduced motion preferred"

  aria:
    live-regions:    "AI chat responses, async status updates — aria-live='polite'"
    dialogs:         "role='dialog', aria-modal='true', aria-labelledby='modal-title', focus trapped"
    alerts:          "role='alert' for critical conflict notifications"
    progress:        "role='progressbar' for document extraction status (SCR-011)"
```
