# Bug Fix Task — Intake Toggle + Manual Form Figma Parity (SCR-008/SCR-009)

## Bug Report Reference
- Bug ID: `bug_confirm_not_in_my_appointments`
- Source: User report: AI Chat / Manual Form toggle not working; manual form should allow manual entry and match Figma
- Figma references:
  - `/.propel/context/wireframes/Hi-Fi/wireframe-SCR-008-intake-ai-chat.html`
  - `/.propel/context/wireframes/Hi-Fi/wireframe-SCR-009-intake-manual.html`

## Issue Classification
- Priority: High
- Severity: Core intake workflow UX/function mismatch
- Affected area: Patient intake (`/patient/intake/:appointmentId`, `/patient/intake/:appointmentId/manual`)

## Steps to Reproduce
1. Open appointment-scoped intake page.
2. Use AI/Manual toggle in header.
3. Expected:
   - Toggle switches between AI chat and manual form reliably.
   - Manual form shows SCR-009 sections and supports manual entry.
4. Actual:
   - Toggle behavior inconsistent.
   - Manual form UI did not match Figma structure.

## Root Cause Analysis
- `app/src/pages/intake/AiConversationalIntakePage.tsx`
  - Manual switch path had weak fallback handling for missing appointment context.
  - Toggle label rendering had encoding artifacts affecting parity.
- `app/src/pages/intake/ManualIntakePage.tsx`
  - Manual header and body were not aligned to SCR-009 hierarchy.
  - AI switch logic could block navigation when availability probe failed.
  - Persistent switch banner always rendered, diverging from wireframe.
- `app/src/components/intake/ManualIntakeForm.tsx`
  - Form fields were generic, not mapped to wireframe sections (chief complaint, duration/severity, allergies checklist, medical history checklist).
- `app/src/components/intake/manual-intake.css`
  - Styling did not implement SCR-009 card/form layout and action/footer presentation.

## Fix Overview
1. Stabilize toggle navigation for both directions (AI -> Manual, Manual -> AI).
2. Refactor manual page/header to SCR-009 structure.
3. Rework manual form sections and controls to mirror wireframe while preserving backend payload fields.
4. Update manual form styles for Figma parity and responsive behavior.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `app/src/pages/intake/AiConversationalIntakePage.tsx` | Harden manual-switch routing fallback and clean toggle labels |
| MODIFY | `app/src/pages/intake/ManualIntakePage.tsx` | Align header + metadata + toggle UX to SCR-009 and make AI switch robust |
| MODIFY | `app/src/components/intake/ManualIntakeForm.tsx` | Replace generic layout with SCR-009 sectioned manual-entry UI |
| MODIFY | `app/src/components/intake/manual-intake.css` | Add SCR-009 styling for cards, controls, checklist grids, footer actions |

## Validation Strategy
- [ ] Toggle from AI to Manual opens `/patient/intake/:appointmentId/manual` reliably.
- [ ] Toggle from Manual to AI opens `/patient/intake/:appointmentId` even when availability check fails.
- [ ] Manual screen renders sectioned UI matching SCR-009 hierarchy.
- [ ] Manual inputs can be entered/edited and submitted.
- [ ] Existing frontend test suite remains green.
- [ ] Type check passes.

## Implementation Checklist
- [x] Apply AI page toggle fallback fix
- [x] Refactor manual page header/actions for Figma parity
- [x] Rework manual form fields/sections to SCR-009 structure
- [x] Update CSS for SCR-009 visual parity
- [x] Type-check success (`npx tsc --noEmit`)
- [ ] Manual browser validation on both toggle directions and form submission
