# Requirements Specification

## Feature Goal
Build a unified patient access and clinical intelligence platform that combines appointment booking, intelligent reminders, flexible digital intake, and clinical data aggregation into a single workflow that reduces no-shows and accelerates clinical preparation.

## Business Justification
- Reduce scheduling friction and no-show rates with patient-friendly booking, reminders, and dynamic preferred slot swap.
- Reduce staff pre-visit preparation time by converting multi-document manual review into a fast verification workflow.
- Increase trust and safety by consolidating clinical data with explicit conflict detection and auditability.
- Create a scalable foundation for future integrations (payments, deeper EHR connectivity) while staying within Phase 1 free/open-source constraints.

## Feature Scope
Phase 1 includes role-based capabilities for Patients, Staff, and Admin users across:
- Appointment booking and waitlist management
- Preferred-slot swap automation
- Multi-channel reminders and calendar sync
- Flexible patient intake (AI conversational and manual form fallback)
- Insurance pre-check against internal dummy dataset
- Clinical document upload, extraction, consolidation, and conflict surfacing
- ICD-10 and CPT recommendation workflow with human verification
- Staff-only walk-in registration, same-day queue handling, and arrived status update
- PDF appointment confirmation email

Out of scope for Phase 1:
- Provider-facing login/actions
- Payment gateway integration
- Family profile management
- Patient self-check-in via app/web/QR
- Bi-directional EHR integration and full claims submission
- Paid cloud infrastructure

### Success Criteria
- [ ] No-show rate reduced by at least 20% from baseline after rollout period.
- [ ] Median staff pre-visit data preparation time reduced from ~20 minutes to <= 2 minutes for covered workflows.
- [ ] >= 98% AI-human agreement on extracted clinical facts and suggested coding outputs.
- [ ] 99.9% service uptime achieved for booking and core profile access.
- [ ] 100% PHI access actions captured in immutable audit logs.

## Functional Requirements
- FR-001: [DETERMINISTIC] System MUST support three role types: Patient, Staff, and Admin, with role-based permissions for all actions.
- FR-002: [DETERMINISTIC] System MUST allow patients to search available appointment slots by provider/location/date constraints configured by staff.
- FR-003: [DETERMINISTIC] System MUST allow patients to reserve an available slot and submit required booking details.
- FR-004: [HYBRID] System MUST allow patients to complete intake using either AI conversational flow or manual form entry and switch modes without data loss.
- FR-005: [DETERMINISTIC] System MUST support patient edits to intake responses prior to final booking confirmation.
- FR-006: [DETERMINISTIC] System MUST perform insurance pre-check by matching insurance name and policy ID against an internal predefined dummy record set.
- FR-007: [DETERMINISTIC] System MUST place patients on a waitlist when no suitable slot is available.
- FR-008: [DETERMINISTIC] System MUST allow a patient to select an unavailable preferred slot while booking an available fallback slot.
- FR-009: [DETERMINISTIC] System MUST automatically swap a patient from fallback slot to preferred slot when the preferred slot becomes available and release the prior slot.
- FR-010: [DETERMINISTIC] System MUST send booking confirmation and reminder notifications via email and SMS using configured free-tier integrations.
- FR-011: [DETERMINISTIC] System MUST generate and email a PDF appointment confirmation after successful booking.
- FR-012: [DETERMINISTIC] System MUST synchronize confirmed appointments to Google Calendar and Outlook Calendar through supported APIs.
- FR-013: [DETERMINISTIC] System MUST restrict walk-in booking, same-day queue management, and arrival marking to Staff users only.
- FR-014: [DETERMINISTIC] System MUST allow Staff to register walk-ins with optional account creation for post-booking continuity.
- FR-015: [AI-CANDIDATE] System MUST ingest uploaded clinical documents (including multi-format reports) and extract structured patient data points.
- FR-016: [HYBRID] System MUST consolidate extracted and historical patient data into a single 360-degree patient view with source traceability for verification.
- FR-017: [HYBRID] System MUST detect and highlight clinically significant conflicts (e.g., medication discrepancies) for explicit staff review.
- FR-018: [AI-CANDIDATE] System MUST generate ICD-10 and CPT code suggestions from consolidated patient context.
- FR-019: [DETERMINISTIC] System MUST require human confirmation before finalized ICD-10/CPT codes are persisted.
- FR-020: [DETERMINISTIC] System MUST enforce immutable audit logs for booking, intake, document processing, coding approval, and PHI access events.
- FR-021: [DETERMINISTIC] System MUST enforce automatic session timeout after 15 minutes of inactivity.
- FR-022: [DETERMINISTIC] System MUST meet HIPAA-aligned controls for data-at-rest and data-in-transit handling in supported deployment environments.
- FR-023: [UNCLEAR] System MUST define patient identity matching and merge rules when multiple uploaded documents belong to similarly named individuals.
- FR-024: [UNCLEAR] System MUST define fallback behavior and service-level expectations when third-party reminder/calendar APIs are unavailable.

## Use Case Analysis

### Actors & System Boundary
- Patient: End user booking appointments, completing intake, uploading documents, and receiving reminders.
- Staff: Front desk/call center user managing walk-ins, queues, arrivals, and reviewing conflicts/coding outputs.
- Admin: Administrative user managing user accounts, policy configurations, and operational oversight.
- Notification Services: External SMS/Email providers.
- Calendar Services: External Google/Outlook APIs.

### Use Case Specifications

#### UC-001: Patient Books Appointment With Flexible Intake
- **Actor(s)**: Patient
- **Goal**: Reserve an appointment while completing required intake using preferred interaction mode.
- **Preconditions**: Patient has access to booking portal; schedule templates exist.
- **Success Scenario**:
  1. Patient searches appointment availability.
  2. System shows available slots and required intake fields.
  3. Patient selects slot and chooses AI or manual intake mode.
  4. Patient provides intake information and reviews summary.
  5. System validates required data and confirms booking.
  6. System sends confirmation and stores intake data.
- **Extensions/Alternatives**:
  - 3a. Patient switches from AI to manual form (or vice versa); system preserves entered data.
  - 5a. Required data missing; system prompts correction before confirmation.
- **Postconditions**: Appointment is booked; intake data is attached to appointment.

##### Use Case Diagram
```plantuml
@startuml
left to right direction
actor Patient
rectangle "Unified Patient Access & Clinical Intelligence Platform" {
  usecase "Search Slots" as U1
  usecase "Select Slot" as U2
  usecase "Complete Intake (AI/Manual)" as U3
  usecase "Confirm Booking" as U4
}
Patient --> U1
Patient --> U2
Patient --> U3
Patient --> U4
U3 .> U4 : <<include>>
@enduml
```

#### UC-002: Preferred Slot Swap Automation
- **Actor(s)**: Patient, System Scheduler
- **Goal**: Hold a fallback appointment while waiting for a preferred slot and auto-swap if it opens.
- **Preconditions**: Patient has active booking in fallback slot; preferred slot currently unavailable.
- **Success Scenario**:
  1. Patient selects unavailable preferred slot while confirming fallback slot.
  2. System records swap preference and wait condition.
  3. Preferred slot becomes available.
  4. System automatically assigns preferred slot to patient.
  5. System releases fallback slot and notifies patient.
- **Extensions/Alternatives**:
  - 3a. Preferred slot does not open before appointment date; fallback booking remains unchanged.
  - 4a. Swap fails due to concurrency conflict; system retries and alerts staff if unresolved.
- **Postconditions**: Patient has either preferred slot (if available) or original fallback slot.

##### Use Case Diagram
```plantuml
@startuml
left to right direction
actor Patient
actor "System Scheduler" as Scheduler
rectangle "Unified Platform" {
  usecase "Book Fallback Slot" as U1
  usecase "Register Preferred Slot" as U2
  usecase "Auto Swap Slot" as U3
  usecase "Notify Patient" as U4
}
Patient --> U1
Patient --> U2
Scheduler --> U3
U2 .> U3 : <<trigger>>
U3 .> U4 : <<include>>
Patient --> U4
@enduml
```

#### UC-003: Reminder and Calendar Synchronization
- **Actor(s)**: Patient, Notification Services, Calendar Services
- **Goal**: Ensure appointment adherence via timely reminders and external calendar updates.
- **Preconditions**: Appointment exists with patient contact details and consent settings.
- **Success Scenario**:
  1. System schedules reminder jobs per configured policy.
  2. System sends SMS/email reminders prior to appointment.
  3. System creates/updates external calendar events.
  4. Patient receives reminders and calendar entries.
- **Extensions/Alternatives**:
  - 2a. SMS fails; system retries and falls back to email-only notification.
  - 3a. Calendar API error occurs; system queues retry and logs operational alert.
- **Postconditions**: Reminder delivery attempts and calendar sync outcomes are logged.

##### Use Case Diagram
```plantuml
@startuml
left to right direction
actor Patient
actor "Notification Services" as Notify
actor "Calendar Services" as Calendar
rectangle "Unified Platform" {
  usecase "Schedule Reminder" as U1
  usecase "Send SMS/Email" as U2
  usecase "Sync Calendar Events" as U3
}
Patient --> U1
U1 .> U2 : <<include>>
U1 .> U3 : <<include>>
Notify --> U2
Calendar --> U3
@enduml
```

#### UC-004: Staff Handles Walk-In and Queue
- **Actor(s)**: Staff
- **Goal**: Register walk-ins, manage same-day queue, and update arrival status.
- **Preconditions**: Staff is authenticated and authorized.
- **Success Scenario**:
  1. Staff opens same-day queue panel.
  2. Staff registers walk-in patient (with optional account creation).
  3. System assigns queue position and tentative slot.
  4. Staff marks patient as arrived at check-in.
  5. System updates operational dashboard.
- **Extensions/Alternatives**:
  - 2a. Existing patient found; system links to existing profile.
  - 3a. No same-day capacity; staff places patient on overflow waitlist.
- **Postconditions**: Queue state and arrival events are persisted with audit records.

##### Use Case Diagram
```plantuml
@startuml
left to right direction
actor Staff
rectangle "Unified Platform" {
  usecase "Register Walk-In" as U1
  usecase "Manage Same-Day Queue" as U2
  usecase "Mark Arrived" as U3
}
Staff --> U1
Staff --> U2
Staff --> U3
@enduml
```

#### UC-005: Clinical Document Aggregation and Conflict Review
- **Actor(s)**: Patient, Staff
- **Goal**: Build a trustworthy 360-degree patient profile from uploaded clinical artifacts.
- **Preconditions**: Patient profile exists; document upload is enabled.
- **Success Scenario**:
  1. Patient uploads historical clinical documents.
  2. System extracts structured data from uploaded files.
  3. System consolidates data with existing profile entries.
  4. System highlights duplicates and conflicts with source evidence.
  5. Staff reviews and confirms or corrects flagged items.
- **Extensions/Alternatives**:
  - 2a. Extraction confidence below threshold; system marks fields for mandatory staff review.
  - 4a. Severe conflict detected (e.g., medication contraindication); system raises high-priority alert.
- **Postconditions**: Profile is updated with validated data and conflict resolution audit trail.

##### Use Case Diagram
```plantuml
@startuml
left to right direction
actor Patient
actor Staff
rectangle "Unified Platform" {
  usecase "Upload Clinical Documents" as U1
  usecase "Extract Structured Data" as U2
  usecase "Consolidate 360 Profile" as U3
  usecase "Review Data Conflicts" as U4
}
Patient --> U1
U1 .> U2 : <<include>>
U2 .> U3 : <<include>>
Staff --> U4
U3 .> U4 : <<extend>>
@enduml
```

#### UC-006: Coding Suggestion and Human Validation
- **Actor(s)**: Staff
- **Goal**: Accelerate coding while keeping human-in-the-loop control for final clinical coding decisions.
- **Preconditions**: Consolidated profile data is available for a patient encounter.
- **Success Scenario**:
  1. Staff opens coding workspace for patient record.
  2. System proposes ICD-10/CPT codes with supporting evidence links.
  3. Staff reviews each suggestion and edits if needed.
  4. Staff approves final code set.
  5. System stores approved codes and audit metadata.
- **Extensions/Alternatives**:
  - 2a. System cannot generate confident suggestion; staff performs manual coding.
  - 3a. Staff rejects all suggestions; system captures feedback for model improvement pipeline.
- **Postconditions**: Approved clinical codes are persisted and traceable to reviewer and evidence.

##### Use Case Diagram
```plantuml
@startuml
left to right direction
actor Staff
rectangle "Unified Platform" {
  usecase "Generate ICD-10/CPT Suggestions" as U1
  usecase "Review Evidence" as U2
  usecase "Approve Final Codes" as U3
}
Staff --> U1
Staff --> U2
Staff --> U3
U1 .> U2 : <<include>>
U2 .> U3 : <<include>>
@enduml
```

## Risks & Mitigations
- Risk: AI extraction errors may introduce incorrect clinical facts. Mitigation: enforce confidence thresholds, mandatory human review for low-confidence/critical fields, and evidence-linked traceability.
- Risk: Reminder and calendar API outages may reduce adherence impact. Mitigation: retries, channel fallback logic, and operational alerting with queue-based recovery.
- Risk: HIPAA/security non-compliance can create legal and reputational exposure. Mitigation: encryption in transit/at rest, strict RBAC, immutable audit logs, and periodic compliance validation.
- Risk: Duplicate identity matching may merge records incorrectly. Mitigation: deterministic identity rules, manual reconciliation queue, and merge/unmerge audit controls.
- Risk: Concurrency issues during slot swap can create double-bookings. Mitigation: transactional slot locking, idempotent swap operations, and compensating rollback logic.

## Constraints & Assumptions
- Constraint: Deployment must use free/open-source-friendly hosting options for this phase; paid cloud is excluded.
- Constraint: Data layer targets PostgreSQL or SQL Server, with Redis (Upstash) allowed for caching needs.
- Constraint: Session timeout is fixed at 15 minutes inactivity for security baseline.
- Assumption: External SMS/email and calendar integrations are available through free-tier APIs with acceptable quotas.
- Assumption: Clinical documents provided by users are legible and supported by extraction pipeline file-type coverage.