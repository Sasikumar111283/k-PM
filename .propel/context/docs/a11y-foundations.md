# Accessibility Foundations - Developer Guide

## Overview

This guide documents the shared accessibility primitives and patterns implemented for us_053 (WCAG 2.2 AA Compliance). These components and utilities ensure all screens meet WCAG 2.2 Level AA standards without requiring repeated per-screen remediation.

**Compliance Target**: WCAG 2.2 Level AA  
**Key Requirements**: AC-2 (Focus visibility), AC-3 (Color + text), AC-4 (Labels & keyboard navigation)  
**Requirement Tags**: UXR-201, UXR-203, UXR-205

---

## Quick Start

### 1. Form Fields

Use `AccessibleField` wrapper for all form controls:

```tsx
import { AccessibleField } from '../components/accessibility'

function MyForm() {
  const [email, setEmail] = useState('')
  const [error, setError] = useState<string>()

  return (
    <form>
      <AccessibleField
        label="Email address"
        helpText="We'll use this to send appointment confirmations"
        error={error}
      >
        <input
          id="email"
          type="email"
          value={email}
          onChange={(e) => setEmail(e.currentTarget.value)}
          aria-describedby="email-error"
        />
      </AccessibleField>
    </form>
  )
}
```

**Why**: Ensures every field has:
- Associated `<label>` element (satisfies AC-4)
- Help text with consistent styling
- Error messaging with `role="alert"`
- Proper spacing and focus treatment

---

### 2. Modal Focus Management

Use `FocusScope` wrapper for all dialogs and overlays:

```tsx
import { FocusScope } from '../components/accessibility'

function ConfirmModal({ isOpen, onClose, onConfirm }) {
  const confirmButtonRef = useRef<HTMLButtonElement>(null)

  if (!isOpen) return null

  return (
    <div role="presentation">
      <FocusScope
        initialFocus={confirmButtonRef}
        onEscape={onClose}
      >
        <div role="dialog" aria-modal="true">
          <h2>Confirm deletion?</h2>
          <p>This action cannot be undone.</p>
          
          <button onClick={onClose}>Cancel</button>
          <button ref={confirmButtonRef} onClick={onConfirm}>
            Delete
          </button>
        </div>
      </FocusScope>
    </div>
  )
}
```

**Why**: Provides:
- Focus trap (Tab/Shift+Tab navigation stays inside modal)
- Initial focus on preferred element (e.g., Cancel button)
- Escape key handling
- Focus restoration when modal closes

---

### 3. Status Badges (Color + Text + Icon)

Use `AccessibleStatusBadge` for all status indicators:

```tsx
import { AccessibleStatusBadge } from '../components/accessibility'

function RiskIndicator({ riskLevel }) {
  return (
    <AccessibleStatusBadge
      status={riskLevel}
      icon={riskLevel === 'high' ? '⚠' : '✓'}
      label={riskLevel === 'high' ? 'High Risk' : 'Low Risk'}
      tone={riskLevel === 'high' ? 'critical' : 'success'}
    />
  )
}
```

**Why**: Communicates status through three channels (satisfies AC-3, UXR-205):
1. **Color** (blue background, red border)
2. **Icon** (⚠, ✓, ●)
3. **Text** ("High Risk", "Low Risk")

This ensures users with color blindness can understand the status.

---

### 4. Icon Semantics

Use `AccessibleIcon` to distinguish decorative vs. meaningful icons:

```tsx
import { AccessibleIcon } from '../components/accessibility'

// Decorative icon (meaning conveyed by text)
<>
  <AccessibleIcon decorative>⚠</AccessibleIcon>
  <span>High Risk</span>
</>

// Meaningful icon (icon alone conveys meaning)
<AccessibleIcon label="Warning">⚠</AccessibleIcon>
```

**Why**: Prevents redundant screen reader announcements.

---

## Focus Treatment (3:1 Contrast)

All interactive elements receive a **2px solid #1E3A5F** outline with **2px offset**:

- **Contrast ratio**: 13.8:1 (exceeds 3:1 requirement)
- **Visibility**: Clear distinction between focused and unfocused states
- **Coverage**: Applied via `:focus-visible` pseudo-class

```css
:focus-visible {
  outline: 2px solid #1e3a5f;
  outline-offset: 2px;
}
```

### Testing Focus Treatment

1. Tab through each page using the keyboard
2. Verify focus indicator is visible on all focusable elements
3. Check contrast with an online tool (e.g., WebAIM Contrast Checker)

---

## Design Tokens Applied

| Token | Value | Usage |
|-------|-------|-------|
| Focus outline color | `#1E3A5F` (primary blue) | All `:focus-visible` elements |
| Focus outline width | `2px` | All `:focus-visible` elements |
| Focus offset | `2px` | All `:focus-visible` elements |
| Label text color | `#4A5568` | Form labels |
| Error text color | `#C53030` (critical red) | Error messages |
| Help text color | `#4A5568` | Help and description text |
| High-risk badge tone | Critical (red) | Risk badges, high-risk items |
| Medium-risk badge tone | Warning (amber) | Risk badges, medium-risk items |
| Low-risk badge tone | Success (green) | Risk badges, low-risk items |
| AI suggested tone | Info (blue) | AI-sourced data badges |
| AI confirmed tone | Success (green) | Human-confirmed data badges |

---

## WCAG 2.2 AA Acceptance Criteria Mapping

| AC # | Requirement | Implementation | Verification |
|------|-------------|-----------------|---|
| AC-2 | Visible focus (3:1 contrast) | `:focus-visible { outline: 2px solid #1E3A5F; outline-offset: 2px }` | Tab through UI; verify focus ring visible on all elements |
| AC-3 | Color + text/icon for status | `AccessibleStatusBadge` component combines color, icon, text | Simulate color blindness; verify text and icon communicate meaning |
| AC-4 | Labels, ARIA, keyboard navigation | `AccessibleField` + `FocusScope` + screen reader verification | Screen reader test; verify labels announced |

---

## Common Patterns

### Pattern 1: Form Field with Validation

```tsx
const [email, setEmail] = useState('')
const [emailError, setEmailError] = useState<string>()

<AccessibleField
  label="Email address"
  helpText="Required to book appointments"
  error={emailError}
>
  <input
    type="email"
    value={email}
    onChange={(e) => setEmail(e.currentTarget.value)}
    onBlur={() => validateEmail(email).then(setEmailError)}
    aria-describedby={emailError ? 'email-error' : undefined}
  />
</AccessibleField>
```

### Pattern 2: Confirmation Dialog

```tsx
const confirmButtonRef = useRef<HTMLButtonElement>(null)

return (
  <FocusScope
    initialFocus={confirmButtonRef}
    onEscape={() => setIsOpen(false)}
  >
    <div role="dialog" aria-modal="true" aria-labelledby="confirm-title">
      <h2 id="confirm-title">Delete appointment?</h2>
      <p>This cannot be undone.</p>
      <button onClick={() => setIsOpen(false)}>Cancel</button>
      <button ref={confirmButtonRef} onClick={handleDelete}>
        Delete
      </button>
    </div>
  </FocusScope>
)
```

### Pattern 3: Status Badge with Confidence Score

```tsx
<div>
  <AccessibleStatusBadge
    status="high-confidence"
    icon="✓"
    label="Verified"
    tone="success"
  />
  <div className="badge-confidence">
    <div className="badge-confidence-bar">
      <div className="badge-confidence-fill" style={{ width: '92%' }}></div>
    </div>
    <span className="badge-confidence-percentage">92%</span>
  </div>
</div>
```

---

## Testing & Validation

### Automated Scanning

Run axe DevTools or WAVE on every screen to verify:
- No critical violations
- All form fields have labels
- Images/icons have alt text or are marked decorative
- Color contrast meets 4.5:1 for text

### Keyboard Navigation

- **Tab** through each page and verify:
  - Focus is visible on all interactive elements
  - Navigation order is logical
  - Modal focus traps prevent tabbing out
  - Escape key closes modals

### Screen Reader Testing

- **NVDA** (Windows) or **VoiceOver** (Mac):
  - Form labels are announced
  - Error messages are announced
  - Modal dialog announced correctly
  - Status badges convey meaning through text

### Color Blindness Simulation

- **Deuteranopia** (red-green): Verify amber/green and red/green distinctions use icon + text
- **Protanopia** (red-green): Same as above
- **Tritanopia** (blue-yellow): Verify color + text on badges

---

## Checklists for Downstream Screens

### Per-Screen Accessibility Checklist

- [ ] All form fields use `AccessibleField` wrapper
- [ ] All modals wrap content in `FocusScope`
- [ ] All status/risk badges use `AccessibleStatusBadge` (not color alone)
- [ ] All decorative icons use `AccessibleIcon decorative`
- [ ] All meaningful icons use `AccessibleIcon label="..."`
- [ ] Tab navigation order is logical
- [ ] Focus indicator visible on every focusable element
- [ ] No hard-coded focus colors (use token #1E3A5F)
- [ ] Escape key closes all modals
- [ ] Error messages have `role="alert"`
- [ ] Help text paired with `aria-describedby`

---

## Troubleshooting

### Focus indicator not visible

**Problem**: Tab key moves focus but no visual indicator appears.

**Solution**:
1. Verify `:focus-visible` is in `accessibility.css`
2. Check for `outline: none` or `outline: 0` in overriding CSS
3. Use browser DevTools to inspect computed styles
4. Ensure element is not inside `FocusScope` (scope handles focus internally)

### Modal allows Tab out

**Problem**: Tab key moves focus outside the modal.

**Solution**:
1. Wrap modal content in `<FocusScope>`
2. Verify modal includes `role="dialog" aria-modal="true"`
3. Check that all focusable elements inside modal are discoverable

### Icon announced twice

**Problem**: Screen reader says "@warning" twice (icon label + text label).

**Solution**:
1. Use `AccessibleIcon decorative` if meaning is conveyed by text
2. Use `AccessibleIcon label="..."` only if icon itself conveys meaning
3. Never use both `aria-label` on icon and nearby text label

---

## References

- [WCAG 2.2 Specification](https://www.w3.org/WAI/WCAG22/quickref/)
- [ARIA Authoring Practices: Dialog Modal](https://www.w3.org/WAI/ARIA/apg/patterns/dialog-modal/)
- [Deque axe DevTools](https://www.deque.com/axe/devtools/)
- [WebAIM: Contrast Checker](https://webaim.org/resources/contrastchecker/)
