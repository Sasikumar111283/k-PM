# Bug Fix Task - Health Intake SCR-008 Figma Parity Mismatch

## Bug Report Reference
- Bug ID: bug_health_intake_tab_missing
- Source: Revalidated via plan-bug-resolution using existing task artifact `task_003_fix_health_intake_scr008_figma_parity.md`
- Input Summary: Existing Health Intake SCR-008 parity bug task was reviewed against the latest plan-bug-resolution workflow; the underlying bug remains the same mismatch between the implemented screen and the approved Figma/wireframe plus required transcript content
- Figma Reference: .propel/context/wireframes/Hi-Fi/wireframe-SCR-008-intake-ai-chat.html
- Required UI/Text Reference:
  - Health Intake
  - General Check-up · Jan 22, 2026
  - AI Chat / Manual Form toggle
  - Patient / SJ identity chip
  - Seeded AI and patient transcript
  - Inline “Extracted clinical data” card
  - “Save intake & return to appointments” primary action

## Bug Summary

### Issue Classification
- Priority: High
- Severity: Major UX/design fidelity regression
- Affected Version: Current workspace frontend state after Health Intake route enablement
- Environment: Web frontend, Patient role, SCR-008 intake flow

### Steps to Reproduce
1. Sign in as a patient user.
2. Open the Health Intake screen from the primary navigation.
3. Compare the rendered screen with SCR-008 and the required transcript supplied in the bug report.
4. Expected: The Health Intake experience matches the Figma structure and content model, including appointment context, AI/manual toggle, patient identity, seeded conversational transcript, inline extracted clinical data block, input bar, and save action.
5. Actual: The user is taken either to a generic fallback entry page or to an appointment-scoped intake screen that uses a different interaction model and content hierarchy than SCR-008.

Error Output:
```text
No runtime exception. This is a deterministic UI and flow mismatch against the approved SCR-008 design.
```

### Root Cause Analysis
- File: app/src/pages/intake/PatientIntakeEntryPage.tsx:17
- Component: PatientIntakeEntryPage
- Function: default `/patient/intake` entry rendering
- Cause: The stable Health Intake route now renders a fallback page with “No upcoming appointments are available for intake right now” when no eligible appointment exists, instead of rendering an SCR-008 intake experience.

- File: app/src/pages/intake/patientIntakeEntry.ts:10
- Component: intake entry resolver
- Function: resolveNextIntakeAppointmentId
- Cause: Entry behavior is entirely appointment-resolution-driven; when appointment data is absent, the user sees an empty-state utility page rather than the wireframe-aligned intake surface.

- File: app/src/pages/intake/AiConversationalIntakePage.tsx:281
- Component: AiConversationalIntakePage
- Function: page header/render layout
- Cause: The page renders a generic subtitle (`AI Conversational Mode — SCR-008`) and a staged extraction/confirmation workflow rather than the wireframe’s appointment-specific header (`General Check-up · Jan 22, 2026`), patient identity affordances, and continuous transcript layout.

- File: app/src/context/IntakeContext.tsx:107
- Component: IntakeProvider
- Function: initial chatMessages state
- Cause: The seeded transcript is a generic “upcoming appointment” prompt, not the approved scripted SCR-008 conversation and extracted-data sequence supplied in the design reference.

- File: app/src/pages/intake/AiConversationalIntakePage.tsx:308
- Component: AiConversationalIntakePage
- Function: render branches
- Cause: The current implementation introduces persistent manual-switch banners, an explicit “Get AI Suggestions” extraction CTA, and a separate confirmation-card section. These behaviors materially diverge from the Figma, where extracted data appears inline within the conversation thread and the interaction remains chat-first.

Multi-hypothesis analysis:
1. The wrong screen is shown only because `/patient/intake` now routes to a fallback entry page.
2. The appointment-scoped SCR-008 page exists but differs only cosmetically from the Figma.
3. The implemented SCR-008 interaction model diverged at both route-entry and page-architecture levels.

Resolution of hypotheses:
- Confirmed partially: Hypothesis 1. The stable Health Intake route can resolve to a fallback page that is not the wireframe experience.
- Rejected: Hypothesis 2. The appointment-scoped AI page differs structurally and behaviorally, not just cosmetically.
- Confirmed: Hypothesis 3. The defect spans both the entry route behavior and the appointment-scoped intake page architecture.

Why this was not caught earlier:
- Earlier fixes focused on nav visibility and click-through behavior, not full SCR-008 visual/content parity.
- No regression test compares the rendered Health Intake experience to the approved transcript and wireframe structure.
- Current tests validate route activation behavior, but not screen fidelity, seeded content, or interaction model parity.

Git history signal:
- No local git history output was available from the current workspace for the affected intake page file.

Registry signal:
- `.propel/learnings/findings-registry.md` was not present in this repository snapshot.

### Impact Assessment
- Affected Features: Patient Health Intake route, appointment-scoped AI intake, manual mode handoff UX, booking confirmation intake entry.
- User Impact: Patients see a screen that does not match approved UX, reducing trust and making the intake flow feel unfinished or incorrect.
- Data Integrity Risk: No direct data-loss risk identified.
- Security Implications: None identified.

## Fix Overview
Bring Health Intake back into parity with SCR-008 by aligning both the stable `/patient/intake` experience and the appointment-scoped AI intake screen to the approved wireframe structure, transcript model, and action layout. The fix must ensure the route a patient opens from navigation presents a wireframe-aligned experience rather than a utility fallback page, while the appointment-scoped AI chat flow adopts the correct header metadata, patient identity presentation, inline extracted-data card, and footer action behavior.

### Fix Components
| Fix Component | Type | Rationale |
|---|---|---|
| Rework `/patient/intake` entry behavior | Code change | The stable Health Intake route currently resolves to a non-wireframe fallback screen |
| Align appointment-scoped SCR-008 header and metadata | Code change | The current title/subtitle do not match Figma appointment context and identity affordances |
| Replace staged extraction CTA/confirmation split with wireframe-aligned conversation presentation | Code change | Current interaction model diverges from approved chat-first design |
| Seed or restore transcript/state to match approved SCR-008 opening flow | Code change | Initial conversation content currently uses a generic prompt instead of approved copy |
| Add visual/behavior regression coverage for SCR-008 parity | Test | Prevent future drift between route functionality and approved design |

## Fix Dependencies
- app/src/pages/intake/PatientIntakeEntryPage.tsx
- app/src/pages/intake/patientIntakeEntry.ts
- app/src/pages/intake/AiConversationalIntakePage.tsx
- app/src/context/IntakeContext.tsx
- app/src/components/intake/AiChatThread.tsx
- app/src/components/intake/ManualSwitchBanner.tsx
- Associated intake CSS/layout styles

## Impacted Components
### Frontend Layer
- app/src/pages/intake/PatientIntakeEntryPage.tsx (modify or replace)
- app/src/pages/intake/patientIntakeEntry.ts (modify if entry resolution remains)
- app/src/pages/intake/AiConversationalIntakePage.tsx (modify)
- app/src/context/IntakeContext.tsx (modify)
- app/src/components/intake/AiChatThread.tsx (modify)
- app/src/components/intake/ManualSwitchBanner.tsx (modify or remove from SCR-008 path if not design-compliant)
- app/src/components/intake/ai-intake.css (modify)
- app/src/pages/intake/*.test.tsx and/or UI regression test files (create/modify)

## Expected Changes
| Action | File Path | Description |
|---|---|---|
| MODIFY | app/src/pages/intake/PatientIntakeEntryPage.tsx | Remove or redesign empty-state-first entry behavior so Health Intake opens a wireframe-aligned experience |
| MODIFY | app/src/pages/intake/AiConversationalIntakePage.tsx | Restructure header, chat transcript layout, extracted-data presentation, and footer action to match SCR-008 |
| MODIFY | app/src/context/IntakeContext.tsx | Update seeded/default conversation content and phase model to support wireframe-aligned transcript behavior |
| MODIFY | app/src/components/intake/AiChatThread.tsx | Support inline transcript/content patterns required by the approved conversation flow |
| MODIFY | app/src/components/intake/ai-intake.css | Align layout, spacing, and visual hierarchy with SCR-008 |
| MODIFY/CREATE | app/src/pages/intake/*.test.tsx | Add parity-focused regression tests for route behavior and key SCR-008 content elements |

## Implementation Plan
1. Reassess the intended stable Health Intake entry behavior:
   - If `/patient/intake` is meant to represent the canonical SCR-008 screen, it must not default to a utility empty-state page that replaces the designed experience.
   - If appointment context is mandatory, provide a wireframe-aligned entry state with the correct header/identity shell rather than a dashboard-style fallback.
2. Refactor the SCR-008 page header to match the design reference:
   - Title: `Health Intake`
   - Subtitle metadata: appointment type and date (for example `General Check-up · Jan 22, 2026`)
   - Right-side identity/toggle cluster: AI Chat, Manual Form, Patient badge, avatar/initials.
3. Replace the generic/gated extraction flow with a chat-first presentation that matches the provided transcript structure:
   - Seed opening AI greeting and question copy to approved text.
   - Preserve patient bubble formatting and timestamps.
   - Render the extracted clinical data block inline in the conversation thread.
4. Review or remove non-Figma elements from the SCR-008 path, especially:
   - Persistent manual switch banner
   - Separate “Get AI Suggestions” CTA bar
   - Detached confirmation-card review section if it is not part of approved screen state
5. Ensure primary action remains `Save intake & return to appointments` in the correct footer position.
6. Add regression coverage for:
   - Health Intake route renders key SCR-008 elements
   - Header metadata and identity controls are present
   - Conversation contains approved opening content and extracted-data section
   - Footer save action is present and correctly labeled
7. Run focused tests/lint and document any unrelated build blockers.

## Regression Prevention Strategy
- [ ] Test that `/patient/intake` renders a wireframe-aligned Health Intake shell instead of a generic fallback-only page.
- [ ] Test that SCR-008 header includes appointment metadata, AI/manual toggle, and patient identity affordances.
- [ ] Test that seeded conversation includes the approved opening copy and extracted-data block.
- [ ] Test that the save action label matches `Save intake & return to appointments`.
- [ ] Add UI regression or Playwright coverage for critical SCR-008 visual/content parity.

## Rollback Procedure
1. Revert Health Intake entry and SCR-008 page changes together if the redesign introduces navigation regressions.
2. Re-run patient nav and intake smoke tests.
3. Restore prior route behavior only as a temporary mitigation if necessary.
4. Revert related regression tests if rollback is retained.

## External References
- SCR-008 wireframe: .propel/context/wireframes/Hi-Fi/wireframe-SCR-008-intake-ai-chat.html
- React Router link/route behavior guidance (previously used for intake entry routing)
- User-supplied transcript in bug report arguments

## Build Commands
- npm run test -- src/pages/intake
- npm run lint -- src/pages/intake src/components/intake src/context/IntakeContext.tsx
- npm run build

## Implementation Validation Strategy
- [ ] Health Intake route no longer presents a non-design fallback as the primary experience.
- [ ] Screen structure and key copy match SCR-008.
- [ ] Header metadata, patient badge/avatar, AI/manual toggle, inline extracted-data card, and footer action are present.
- [ ] Route behavior from sidebar still works.
- [ ] Focused tests/lint pass.

## Implementation Checklist
- [ ] Align `/patient/intake` entry behavior with SCR-008 expectations
- [ ] Refactor appointment-scoped AI page to match Figma structure/content
- [ ] Update intake state seeding and transcript rendering
- [ ] Add parity-focused regression coverage
- [ ] Execute focused validation and capture evidence
