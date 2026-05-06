---
title: "Requirements Specification – Unified Patient Access & Clinical Intelligence Platform"
version: "1.0"
date: "2026-05-06"
status: "Draft"
source: "BRD - Appointment Booking and Clinical Intell-platform.md"
---

# Requirements Specification – Unified Patient Access & Clinical Intelligence Platform

## Feature Goal

Build a standalone, unified healthcare platform that combines a patient-centric appointment booking system with a "Trust-First" clinical intelligence engine. The current state is a fragmented data pipeline where scheduling tools lack clinical context and clinical staff spend 20+ minutes manually extracting data from multi-format PDF reports. The desired end state is a single integrated system where appointment booking is intuitive and rule-driven, no-show risk is proactively managed via configurable scoring, and a verified 360-Degree Patient View with ICD-10 and CPT codes is generated automatically from uploaded clinical documents — reducing clinical prep from 20 minutes to a 2-minute verification action.

## Business Justification

- **Revenue protection**: Healthcare providers lose significant revenue due to up to 15% no-show rates caused by complex booking flows and lack of smart reminders; the platform's rule-based no-show risk assessment and multi-channel reminders directly reduce this rate.
- **Clinical efficiency**: Staff currently spend 20+ minutes per patient manually extracting vitals, history, and medications from multi-format PDFs; the AI extraction engine reduces this to a 2-minute verification action, freeing clinical staff for higher-value work.
- **Trust-First differentiation**: Existing AI clinical coding tools suffer from a "Black Box" trust deficit where users must manually verify unlinked data; the platform's source-linked extraction with explicit conflict surfacing and human-in-the-loop confirmation addresses this gap.
- **Operational control**: Centralizing walk-in management, same-day queue control, and arrival marking exclusively with Staff eliminates patient self-check-in risks and ensures accurate scheduling data.
- **Integration readiness**: The platform is designed as an intelligent aggregator ready for future EHR integration and payment provisioning while delivering standalone value in Phase 1.

## Feature Scope

The platform serves three user roles — **Patient**, **Staff (front desk/call center)**, and **Admin** — with the following user-visible behavior and technical scope:

**In-Scope (Phase 1):**
- Appointment booking with real-time slot availability, waitlist, and dynamic preferred slot swap
- AI conversational intake with manual form fallback; patient-editable without staff assistance
- Rule-based no-show risk scoring with configurable parameters surfaced to Staff
- Multi-channel appointment reminders (SMS/Email) and Google/Outlook calendar sync via free APIs
- Appointment confirmation PDF delivered via email post-booking
- Soft insurance pre-check against an internal predefined dummy record set
- Staff-only walk-in booking and same-day queue management with "Arrived" marking
- Clinical PDF document upload with AI-powered structured data extraction (vitals, history, medications, allergies)
- 360-Degree Patient View with de-duplication and critical conflict detection (drug-drug interactions, contradictory diagnoses)
- ICD-10 and CPT code mapping with source-linked Trust-First verification UI
- Admin-managed user accounts with full RBAC enforcement
- HIPAA-compliant data handling, encryption, immutable audit logging, and 15-minute session timeout

**Technology Constraints:**
- Frontend: React or Angular
- Backend: .NET or Java
- Database: PostgreSQL or SQL Server
- Caching: Upstash Redis
- Hosting: Netlify, Vercel, or GitHub Codespaces (free tier only; paid cloud such as AWS/Azure is explicitly out of scope)
- Native deployment: Windows Services / IIS

**Out-of-Scope (Phase 1):**
- Provider logins or provider-facing actions
- Payment gateway integration (provisioning only for future phases)
- Family member profile features
- Patient self-check-in via mobile app, web portal, or QR code
- Direct bi-directional EHR integration or full claims submission
- Paid cloud infrastructure (AWS, Azure)

### Success Criteria

- [ ] No-show rate demonstrably reduced from the 15% baseline after platform go-live
- [ ] Median staff pre-visit data preparation time reduced from ~20 minutes to ≤2 minutes for covered workflows
- [ ] AI-Human Agreement Rate for suggested clinical data and medical codes exceeds 98%
- [ ] 99.9% platform uptime achieved for booking and core profile access
- [ ] 100% PHI access actions captured in immutable audit logs
- [ ] Total patient dashboards created and appointments booked meet platform adoption targets
- [ ] Quantifiable "Critical Conflicts Identified" metric tracked to measure patient safety impact
- [ ] All preferred slot swaps execute automatically within 5 minutes of slot becoming available with patient notification

## Functional Requirements

### Authentication & User Management

- FR-001: [DETERMINISTIC] System MUST enforce role-based access control (RBAC) with three distinct roles — Patient, Staff, and Admin — where each role has isolated permissions that cannot be escalated without explicit Admin action.
- FR-002: [DETERMINISTIC] System MUST allow Admin to create, update, and deactivate user accounts for Staff and Patient roles, with deactivated accounts immediately losing system access upon the next request.
- FR-003: [DETERMINISTIC] System MUST enforce a 15-minute automatic session timeout for all authenticated users, requiring re-authentication upon expiry with no data loss for in-progress forms.
- FR-004: [DETERMINISTIC] System MUST encrypt all patient data in transit using TLS 1.2+ and at rest using AES-256 or equivalent, compliant with HIPAA Security Rule requirements.
- FR-005: [DETERMINISTIC] System MUST maintain immutable, tamper-evident audit logs capturing actor identity, user role, action type, affected record ID, timestamp, and IP address for every patient data access and staff action.

### Patient Profile Management

- FR-006: [DETERMINISTIC] System MUST allow prospective patients to self-register by providing email address, password, and demographic information, with email verification required before account activation.
- FR-007: [DETERMINISTIC] System MUST allow authenticated patients to view and update their own profile information (demographics, contact details, insurance information) without requiring staff assistance.
- FR-008: [DETERMINISTIC] System MUST allow Staff to create a patient account during walk-in booking, with account creation being optional; walk-in booking MUST proceed regardless of whether a patient account is created.

### Appointment Booking

- FR-009: [DETERMINISTIC] System MUST allow authenticated patients to search for available appointment slots by date range and display real-time slot availability reflecting confirmed bookings within 30 seconds of any booking action.
- FR-010: [DETERMINISTIC] System MUST allow authenticated patients to book an available appointment slot, capturing appointment type, date, time, and associated insurance information as part of the booking record.
- FR-011: [DETERMINISTIC] System MUST allow patients to designate one preferred unavailable slot at the time of booking, storing the preference alongside the confirmed booking record.
- FR-012: [DETERMINISTIC] System MUST automatically detect when a preferred unavailable slot becomes available (due to cancellation or reschedule), swap the patient's appointment to the preferred slot, and release the originally booked slot within 5 minutes of the slot becoming available.
- FR-013: [DETERMINISTIC] System MUST notify the patient via email and SMS immediately upon successful preferred slot swap, including new appointment details and confirmation that the original slot has been released.
- FR-014: [DETERMINISTIC] System MUST send the patient a PDF appointment confirmation via email upon successful booking, containing appointment date, time, location, and any pre-appointment instructions.
- FR-015: [DETERMINISTIC] System MUST provide a waitlist feature for fully booked time slots, allowing patients to join the waitlist and automatically notify them when a slot in their desired time window becomes available.
- FR-016: [DETERMINISTIC] System MUST allow patients to cancel or reschedule their own appointments online, with cancellations triggering automatic slot release and waitlist processing within 5 minutes.

### Patient Intake

- FR-017: [HYBRID] System MUST offer an AI-assisted conversational intake workflow as the primary intake method, using natural language interaction to gather patient history, symptoms, and current medications, with all AI suggestions presented for patient confirmation before saving.
- FR-018: [DETERMINISTIC] System MUST offer a traditional manual intake form as an alternative to AI-assisted intake, capturing the same data fields in a structured form format accessible at any point during the intake workflow.
- FR-019: [DETERMINISTIC] System MUST allow patients to switch between AI conversational intake and the manual intake form at any point during completion, preserving all data entered in the previous mode without any data loss.
- FR-020: [DETERMINISTIC] System MUST allow patients to edit any submitted intake information through a self-service edit flow without requiring staff intervention or account reassignment.

### No-Show Risk Assessment

- FR-021: [HYBRID] System MUST calculate a rule-based no-show risk score for each confirmed booking, using configurable risk parameters, and surface the resulting risk level (Low / Medium / High) to Staff on the appointment management dashboard.
- FR-022: [DETERMINISTIC] System MUST support configurable no-show risk rules including, but not limited to, prior no-show history count, lead time between booking and appointment date, insurance validation status, and intake completion status.
- FR-023: [DETERMINISTIC] System MUST flag bookings assessed as High no-show risk with a visual indicator in the Staff appointment dashboard and include the risk level in reminder scheduling logic to trigger additional reminder attempts for high-risk appointments.

### Appointment Reminders & Notifications

- FR-024: [DETERMINISTIC] System MUST automatically send appointment reminders to patients via both SMS and email at configurable intervals before the scheduled appointment (e.g., 72 hours and 24 hours prior).
- FR-025: [DETERMINISTIC] System MUST allow Admin or Staff to configure reminder timing, frequency, and message templates per appointment type through a system configuration interface.
- FR-026: [DETERMINISTIC] System MUST sync confirmed appointments to the patient's Google Calendar or Outlook calendar via free-tier calendar APIs (Google Calendar API, Microsoft Graph API), including appointment details and a cancellation link in the calendar event.

### Insurance Pre-Check

- FR-027: [DETERMINISTIC] System MUST perform soft insurance pre-check by validating the patient-provided insurance provider name and member ID against an internal predefined set of dummy insurance records, returning a match status (Verified / Unverified / Not Found).
- FR-028: [DETERMINISTIC] System MUST display the insurance pre-check result to the patient during booking and to Staff in the appointment detail view, clearly indicating the validation is a soft check and does not constitute real-time eligibility verification.

### Staff Walk-In Booking & Queue Management

- FR-029: [DETERMINISTIC] System MUST restrict walk-in appointment creation to Staff role only; Patient-role users MUST NOT have access to the walk-in booking interface or functionality.
- FR-030: [DETERMINISTIC] System MUST allow Staff to create a walk-in booking with or without an associated patient account; if no account exists, Staff may enter minimum demographic details (name, phone) and optionally create a full patient account post-booking.
- FR-031: [DETERMINISTIC] System MUST provide Staff with a same-day queue management view that supports adding patients to the queue, reordering queue positions, and removing patients from the queue with a confirmation prompt.
- FR-032: [DETERMINISTIC] System MUST allow Staff to mark a patient as "Arrived" from the appointment or queue management view, updating the appointment status to "Arrived" and recording the check-in timestamp in the audit log.
- FR-033: [DETERMINISTIC] System MUST prevent patients from self-initiating check-in through any channel — including mobile app, web portal, or QR code — with all check-in status transitions initiated exclusively by Staff.

### Clinical Document Upload & Processing

- FR-034: [DETERMINISTIC] System MUST allow authenticated patients and Staff to upload clinical documents in PDF format, with a maximum file size of 20 MB per document and support for uploading multiple documents per patient profile.
- FR-035: [AI-CANDIDATE] System MUST extract structured patient data from uploaded PDF clinical documents including, but not limited to: patient vitals (blood pressure, weight, height), medical history conditions, current and past medications, and allergies, using an AI document processing pipeline.
- FR-036: [AI-CANDIDATE] System MUST aggregate extracted patient data from multiple uploaded documents into a single unified patient profile, merging data by clinical field category and document date, to form the 360-Degree Patient View.
- FR-037: [DETERMINISTIC] System MUST de-duplicate patient data during aggregation, identifying and collapsing identical or near-identical records (same condition, same medication) into single consolidated entries while retaining source document references.
- FR-038: [AI-CANDIDATE] System MUST detect critical data conflicts across aggregated patient records — specifically conflicting medications (drug-drug interactions, contradictory dosages) and conflicting diagnoses — and surface these conflicts as high-priority alerts on the patient's 360-Degree View.
- FR-039: [AI-CANDIDATE] System MUST map aggregated patient clinical data to appropriate ICD-10 diagnosis codes based on documented conditions and clinical notes, presenting code suggestions with confidence indicators and source document references.
- FR-040: [AI-CANDIDATE] System MUST map aggregated patient clinical data to appropriate CPT procedure codes based on documented procedures and clinical notes, presenting code suggestions with confidence indicators and source document references.
- FR-041: [HYBRID] System MUST present all AI-suggested ICD-10 and CPT codes alongside the source document reference and extracted text snippet that supports each code suggestion, enabling Staff to verify, accept, or reject each code individually (Trust-First model).
- FR-042: [DETERMINISTIC] System MUST track and display an AI-Human Agreement Rate metric per patient coding session, calculated as the percentage of AI-suggested codes accepted without modification by Staff, with aggregate reporting available to Admin.

### Audit Logging & HIPAA Compliance

- FR-043: [DETERMINISTIC] System MUST generate an immutable audit log entry for every access to patient health information, capturing: user ID, user role, action (view/create/update/delete), record type, record ID, timestamp, and source IP address.
- FR-044: [DETERMINISTIC] System MUST generate an immutable audit log entry for every staff action on appointments, queues, and clinical records, with log entries non-modifiable and retained for a minimum of 6 years per HIPAA requirements.
- FR-045: [DETERMINISTIC] System MUST enforce HIPAA-compliant data storage by ensuring all PHI (Protected Health Information) is stored in encrypted form, with database-level encryption enabled and all data access mediated through authenticated, authorized API endpoints only.
- FR-023: [UNCLEAR] System MUST define patient identity matching and merge rules when multiple uploaded documents belong to similarly named individuals — clarification required on deterministic vs. probabilistic matching strategy before implementation.
- FR-024: [UNCLEAR] System MUST define fallback behavior and service-level expectations when third-party reminder/calendar APIs are unavailable — clarification required on retry policy, queue persistence, and staff alerting thresholds.

## Use Case Analysis

### Actors & System Boundary

- **Patient**: End user who self-registers, books appointments, completes intake, uploads clinical documents, and manages their own profile via web portal.
- **Staff (Front Desk/Call Center)**: Healthcare facility employee who manages walk-in bookings, same-day queues, arrival marking, and reviews patient clinical data; cannot self-register — Admin-provisioned only.
- **Admin**: Platform administrator who manages user accounts (Patient and Staff), configures system settings, and views aggregate reporting; no clinical data access.
- **Notification Service**: Internal system actor that dispatches SMS and email notifications based on booking events, risk triggers, and reminder schedules.
- **Calendar API**: External system actor (Google Calendar API, Microsoft Graph API) that receives appointment sync requests from the platform.
- **AI Processing Engine**: Internal system actor that processes uploaded PDF documents, extracts structured clinical data, maps ICD-10/CPT codes, and detects conflicts.

---

### Use Case Specifications

#### UC-001: Patient Registration & Authentication

- **Actor(s)**: Patient, Admin (account deactivation)
- **Goal**: Patient creates a verified account to access the booking and clinical portal; Admin manages account lifecycle.
- **Preconditions**: Patient has a valid email address not previously registered; system is operational.
- **Success Scenario**:
  1. Patient navigates to the registration page and enters email, password, and demographic information.
  2. System validates email format, password strength, and uniqueness of the email address.
  3. System sends an email verification link to the provided email address.
  4. Patient clicks the verification link within 24 hours.
  5. System activates the account and assigns the Patient role.
  6. Patient logs in with credentials and is presented with the patient dashboard.
  7. System creates audit log entries for account creation and first login events.
- **Extensions/Alternatives**:
  - 2a. Email already registered: System displays "email already in use" error and offers password reset link.
  - 4a. Verification link expires: System provides a "Resend verification email" option on the login page.
  - 6a. Invalid credentials: System displays an authentication error; account is locked after 5 consecutive failed attempts.
  - Admin deactivation: Admin deactivates an account; patient immediately loses access on the next request.
- **Postconditions**: Patient has an active, verified account with Patient-role permissions; audit log reflects registration and first login.

##### Use Case Diagram
```plantuml
@startuml UC-001-Patient-Registration
left to right direction
skinparam packageStyle rectangle

actor Patient
actor Admin

rectangle "Patient Registration & Authentication" {
  usecase "UC-001a: Self-Register" as UC001a
  usecase "UC-001b: Verify Email" as UC001b
  usecase "UC-001c: Login" as UC001c
  usecase "UC-001d: Manage Account" as UC001d
  usecase "UC-001e: Deactivate Account" as UC001e
}

Patient --> UC001a
Patient --> UC001b
Patient --> UC001c
Admin --> UC001d
Admin --> UC001e
UC001a ..> UC001b : <<include>>
UC001c ..> UC001a : <<extend>>
@enduml
```

---

#### UC-002: Appointment Booking with Preferred Slot Selection

- **Actor(s)**: Patient
- **Goal**: Patient books an available appointment slot, optionally designates a preferred unavailable slot, and receives confirmation.
- **Preconditions**: Patient is authenticated; appointment slots exist in the system; slot availability is current.
- **Success Scenario**:
  1. Patient navigates to the appointment booking screen and selects appointment type.
  2. System displays available slots in real-time for the requested date range.
  3. Patient selects an available slot.
  4. System presents the insurance pre-check form; patient enters insurance provider name and member ID.
  5. System performs soft insurance pre-check and displays validation result (Verified / Unverified / Not Found).
  6. Patient optionally selects a preferred unavailable slot from the displayed calendar.
  7. Patient confirms booking.
  8. System creates the appointment record, stores the preferred slot preference (if any), and triggers no-show risk scoring.
  9. System sends the patient a PDF booking confirmation via email.
  10. System syncs the appointment to the patient's selected calendar (Google or Outlook) if authorized.
  11. System schedules automated reminders based on risk level and configured reminder policy.
- **Extensions/Alternatives**:
  - 2a. No slots available in selected range: System displays the waitlist option; patient can join waitlist for a desired time window.
  - 5a. Insurance Not Found: System displays a soft-check disclaimer; booking still proceeds normally.
  - 6a. Patient skips preferred slot selection: Booking proceeds without a preferred slot preference.
  - 10a. Calendar authorization not granted: System skips calendar sync and logs the event.
- **Postconditions**: Appointment record created with status "Confirmed"; preferred slot stored if selected; PDF confirmation email sent; reminders scheduled; audit log updated.

##### Use Case Diagram
```plantuml
@startuml UC-002-Appointment-Booking
left to right direction
skinparam packageStyle rectangle

actor Patient

rectangle "Appointment Booking" {
  usecase "UC-002a: Search Available Slots" as UC002a
  usecase "UC-002b: Insurance Pre-Check" as UC002b
  usecase "UC-002c: Select Preferred Slot" as UC002c
  usecase "UC-002d: Confirm Booking" as UC002d
  usecase "UC-002e: Join Waitlist" as UC002e
  usecase "UC-002f: Send Confirmation PDF" as UC002f
  usecase "UC-002g: Calendar Sync" as UC002g
  usecase "UC-002h: No-Show Risk Scoring" as UC002h
}

Patient --> UC002a
Patient --> UC002e
UC002a --> UC002d : <<include>>
UC002d ..> UC002b : <<include>>
UC002d ..> UC002c : <<extend>>
UC002d ..> UC002f : <<include>>
UC002d ..> UC002g : <<extend>>
UC002d ..> UC002h : <<include>>
@enduml
```

---

#### UC-003: Dynamic Preferred Slot Swap Automation

- **Actor(s)**: System (Notification Service), Patient (passive recipient)
- **Goal**: System automatically detects a preferred slot becoming available, swaps the patient's appointment, releases the original slot, and notifies the patient.
- **Preconditions**: Patient has an active booking with a stored preferred slot; the preferred slot becomes available due to a cancellation or reschedule.
- **Success Scenario**:
  1. A cancellation or reschedule event frees up a slot in the system.
  2. System queries all active bookings with a preferred slot matching the newly available slot.
  3. System identifies eligible patient(s) in preference order (earliest booking timestamp).
  4. System atomically swaps the patient's appointment to the preferred slot and updates the appointment record.
  5. System releases the patient's original slot back to the available pool.
  6. System sends the patient an SMS and email notification with new appointment details within 5 minutes of the swap.
  7. System creates audit log entries for the slot swap and notification dispatch events.
- **Extensions/Alternatives**:
  - 3a. Multiple patients prefer the same slot: System grants the slot to the patient with the earliest booking timestamp; remaining patients retain their current bookings and preferences.
  - 4a. Concurrent swap attempt creates a conflict: System applies optimistic locking; failed swaps are retried once; unresolved conflicts are flagged to Staff.
  - 6a. SMS or email delivery fails: System retries notification delivery up to 3 times before logging a delivery failure alert.
- **Postconditions**: Patient's appointment updated to preferred slot; original slot returned to available pool; patient notified; audit log reflects the full swap lifecycle.

##### Use Case Diagram
```plantuml
@startuml UC-003-Slot-Swap
left to right direction
skinparam packageStyle rectangle

actor "Notification Service" as NS
actor Patient

rectangle "Dynamic Preferred Slot Swap" {
  usecase "UC-003a: Detect Slot Availability" as UC003a
  usecase "UC-003b: Match Preferred Slot Preferences" as UC003b
  usecase "UC-003c: Execute Appointment Swap" as UC003c
  usecase "UC-003d: Release Original Slot" as UC003d
  usecase "UC-003e: Notify Patient" as UC003e
}

NS --> UC003a
UC003a --> UC003b : <<include>>
UC003b --> UC003c : <<include>>
UC003c --> UC003d : <<include>>
UC003c --> UC003e : <<include>>
Patient <-- UC003e
@enduml
```

---

#### UC-004: Patient Intake (AI Conversational & Manual Fallback)

- **Actor(s)**: Patient
- **Goal**: Patient completes pre-appointment intake providing health history, current symptoms, and medications through either AI conversational or manual form mode.
- **Preconditions**: Patient is authenticated and has a confirmed upcoming appointment; intake has not been previously completed for this appointment.
- **Success Scenario**:
  1. Patient opens the intake workflow from the patient dashboard.
  2. System presents the AI conversational intake interface as the default.
  3. AI engine prompts the patient with contextual questions (medical history, medications, symptoms, allergies).
  4. Patient responds in natural language; AI extracts and structures the data, presenting each item for patient confirmation.
  5. Patient confirms all extracted intake items.
  6. System saves the confirmed intake record linked to the appointment.
  7. System recalculates the no-show risk score incorporating intake completion status.
- **Extensions/Alternatives**:
  - 2a. Patient chooses to switch to manual form: System saves AI progress and renders the manual form pre-populated with AI-captured data.
  - 4a. AI cannot interpret a patient response: System displays an inline clarification prompt or offers to switch to manual entry for that specific data point.
  - 5a. Patient rejects an AI-extracted item: Patient corrects the data inline; system replaces the AI suggestion with the patient-corrected value.
  - 6a. Patient returns to edit after submission: System opens edit mode for the saved intake record; all fields are editable without staff involvement.
- **Postconditions**: Intake record saved and linked to appointment; all data is patient-confirmed; no staff action required for standard intake completion.

##### Use Case Diagram
```plantuml
@startuml UC-004-Patient-Intake
left to right direction
skinparam packageStyle rectangle

actor Patient

rectangle "Patient Intake" {
  usecase "UC-004a: AI Conversational Intake" as UC004a
  usecase "UC-004b: Manual Form Intake" as UC004b
  usecase "UC-004c: Confirm AI Extractions" as UC004c
  usecase "UC-004d: Edit Submitted Intake" as UC004d
  usecase "UC-004e: Save Intake Record" as UC004e
}

Patient --> UC004a
Patient --> UC004b
UC004a --> UC004c : <<include>>
UC004c --> UC004e : <<include>>
UC004b --> UC004e : <<include>>
UC004a ..> UC004b : <<extend>>
Patient --> UC004d
UC004d --> UC004e : <<include>>
@enduml
```

---

#### UC-005: No-Show Risk Assessment

- **Actor(s)**: System (automated), Staff (consumer of results)
- **Goal**: System computes a no-show risk score at the time of booking and surfaces high-risk flags to Staff to enable proactive intervention.
- **Preconditions**: A booking has been confirmed; risk rule configuration exists in the system.
- **Success Scenario**:
  1. System triggers risk assessment upon appointment confirmation.
  2. System evaluates all configured risk rules: prior no-show history, lead time, insurance validation status, intake completion.
  3. System assigns a composite risk score and maps it to a risk level (Low / Medium / High).
  4. System stores the risk level on the appointment record.
  5. For High-risk appointments, system schedules additional reminder attempts and surfaces a visual flag to Staff.
  6. Staff views the risk indicator on the appointment dashboard.
- **Extensions/Alternatives**:
  - 3a. No prior history exists for a new patient: System defaults to Medium risk and flags the appointment as "New Patient."
  - 5a. Risk rule configuration is incomplete or missing: System logs a configuration warning and applies a default Low risk score.
- **Postconditions**: Risk level stored on the appointment record; Staff notified of High-risk cases via dashboard indicator; additional reminders scheduled if applicable.

##### Use Case Diagram
```plantuml
@startuml UC-005-NoShow-Risk
left to right direction
skinparam packageStyle rectangle

actor "System" as SYS
actor Staff

rectangle "No-Show Risk Assessment" {
  usecase "UC-005a: Evaluate Risk Rules" as UC005a
  usecase "UC-005b: Assign Risk Score" as UC005b
  usecase "UC-005c: Flag High-Risk Appointment" as UC005c
  usecase "UC-005d: View Risk Indicators" as UC005d
}

SYS --> UC005a
UC005a --> UC005b : <<include>>
UC005b ..> UC005c : <<extend>>
Staff --> UC005d
UC005c --> UC005d : feeds
@enduml
```

---

#### UC-006: Appointment Reminders & Calendar Sync

- **Actor(s)**: Notification Service, Patient (recipient), Calendar API
- **Goal**: System dispatches automated appointment reminders via SMS and email at configured intervals and syncs appointment data to the patient's external calendar.
- **Preconditions**: Confirmed appointment exists; patient contact details (email, phone) are on file; reminder configuration exists.
- **Success Scenario**:
  1. At the configured reminder interval (e.g., 72 hours before appointment), system triggers the reminder job.
  2. System retrieves appointment details and patient contact information.
  3. System sends an SMS reminder with appointment date, time, and a cancellation link.
  4. System sends an email reminder with appointment details and a rescheduling link.
  5. System creates an audit log entry for each reminder dispatched.
  6. Upon initial appointment confirmation, system requests calendar authorization from the patient.
  7. If authorized, system creates a calendar event in Google Calendar or Outlook with full appointment details.
  8. System updates the calendar event if the appointment is rescheduled or swapped.
- **Extensions/Alternatives**:
  - 3a. SMS delivery fails: System retries up to 3 times; logs a delivery failure after the final retry.
  - 4a. Email delivery fails: System retries up to 3 times; logs a delivery failure after the final retry.
  - 6a. Calendar authorization denied: System skips calendar sync and logs the denial; appointment proceeds normally.
- **Postconditions**: Reminders dispatched and logged; calendar event created or updated (if authorized); audit log entries created for all notification events.

##### Use Case Diagram
```plantuml
@startuml UC-006-Reminders
left to right direction
skinparam packageStyle rectangle

actor "Notification Service" as NS
actor Patient
actor "Calendar API" as CAL

rectangle "Reminders & Calendar Sync" {
  usecase "UC-006a: Trigger Reminder Job" as UC006a
  usecase "UC-006b: Send SMS Reminder" as UC006b
  usecase "UC-006c: Send Email Reminder" as UC006c
  usecase "UC-006d: Sync to Calendar" as UC006d
  usecase "UC-006e: Update Calendar Event" as UC006e
}

NS --> UC006a
UC006a --> UC006b : <<include>>
UC006a --> UC006c : <<include>>
UC006a ..> UC006d : <<extend>>
UC006d --> CAL
UC006b --> Patient
UC006c --> Patient
UC006e --> CAL
@enduml
```

---

#### UC-007: Insurance Pre-Check

- **Actor(s)**: Patient, Staff
- **Goal**: System validates patient insurance information against internal dummy records to provide a soft eligibility signal during the booking workflow.
- **Preconditions**: Internal insurance dummy records exist in the system; patient is in the booking flow.
- **Success Scenario**:
  1. Patient enters insurance provider name and member ID during the booking workflow.
  2. System matches the entered provider name against the internal insurance provider list (case-insensitive).
  3. System validates the member ID format and checks for existence in the dummy record set.
  4. System returns a result: Verified, Unverified (format mismatch), or Not Found.
  5. System displays the result to the patient with a disclaimer that this is a soft check only.
  6. Staff can view the insurance validation result in the appointment detail view.
- **Extensions/Alternatives**:
  - 2a. Provider name not in the internal list: System returns "Not Found"; booking proceeds.
  - 3a. Member ID format is invalid: System returns "Unverified" with inline format guidance.
  - 4a. Multiple records match: System returns "Verified" for the first match found.
- **Postconditions**: Insurance pre-check result stored on the appointment record; result visible to Patient during booking and to Staff in appointment details; booking proceeds regardless of result.

##### Use Case Diagram
```plantuml
@startuml UC-007-Insurance-PreCheck
left to right direction
skinparam packageStyle rectangle

actor Patient
actor Staff

rectangle "Insurance Pre-Check" {
  usecase "UC-007a: Enter Insurance Details" as UC007a
  usecase "UC-007b: Validate Against Dummy Records" as UC007b
  usecase "UC-007c: Display Validation Result" as UC007c
  usecase "UC-007d: View Result in Appointment Detail" as UC007d
}

Patient --> UC007a
UC007a --> UC007b : <<include>>
UC007b --> UC007c : <<include>>
UC007c --> Patient
Staff --> UC007d
@enduml
```

---

#### UC-008: Staff Walk-In Booking & Queue Management

- **Actor(s)**: Staff
- **Goal**: Staff creates walk-in appointments and manages the same-day patient queue including adding, reordering, and removing patients.
- **Preconditions**: Staff is authenticated with the Staff role; the appointment date is the current operational day.
- **Success Scenario**:
  1. Staff accesses the Walk-In Booking screen.
  2. Staff enters patient demographic details (name, phone); optionally creates or links a patient account.
  3. Staff selects appointment type and an available same-day slot or adds the patient to the walk-in queue.
  4. System creates the appointment record with status "Walk-In Confirmed."
  5. System adds the patient to the same-day queue display.
  6. Staff can reorder queue positions using up/down controls.
  7. Staff can remove a patient from the queue after confirming a prompt.
  8. System logs all queue modification actions in the audit log.
- **Extensions/Alternatives**:
  - 2a. Patient account not created: Booking uses demographic details only; patient account remains optional.
  - 3a. No available same-day slots: Staff adds patient to walk-in queue without a specific assigned time slot.
  - 7a. Staff attempts to remove a patient already marked as "Arrived": System requires a reason code before allowing removal.
- **Postconditions**: Walk-in appointment created; patient visible in same-day queue; audit log entries recorded for all creation and queue modification events.

##### Use Case Diagram
```plantuml
@startuml UC-008-WalkIn-Queue
left to right direction
skinparam packageStyle rectangle

actor Staff

rectangle "Walk-In Booking & Queue Management" {
  usecase "UC-008a: Create Walk-In Booking" as UC008a
  usecase "UC-008b: Link or Create Patient Account" as UC008b
  usecase "UC-008c: Add to Same-Day Queue" as UC008c
  usecase "UC-008d: Reorder Queue" as UC008d
  usecase "UC-008e: Remove from Queue" as UC008e
}

Staff --> UC008a
Staff --> UC008d
Staff --> UC008e
UC008a ..> UC008b : <<extend>>
UC008a --> UC008c : <<include>>
@enduml
```

---

#### UC-009: Staff-Initiated Arrival Marking

- **Actor(s)**: Staff
- **Goal**: Staff marks a patient as "Arrived" upon physical check-in at the facility, updating appointment status and triggering audit logging.
- **Preconditions**: Patient has a confirmed appointment or is in the same-day walk-in queue; Staff is authenticated with the Staff role.
- **Success Scenario**:
  1. Staff opens the appointment or same-day queue management view.
  2. Staff locates the patient's appointment record.
  3. Staff selects "Mark as Arrived" for the patient.
  4. System updates the appointment status to "Arrived" and records the check-in timestamp.
  5. System creates an audit log entry with Staff ID, patient ID, appointment ID, and check-in timestamp.
- **Extensions/Alternatives**:
  - 3a. Appointment time has passed but patient has now arrived: Staff can still mark as Arrived with an optional late arrival note.
  - 3b. Walk-in patient has no linked account: Staff uses the demographic record to mark arrival.
- **Postconditions**: Appointment status set to "Arrived"; check-in timestamp recorded; audit log updated with Staff attribution.

##### Use Case Diagram
```plantuml
@startuml UC-009-Arrival-Marking
left to right direction
skinparam packageStyle rectangle

actor Staff

rectangle "Staff-Initiated Arrival Marking" {
  usecase "UC-009a: View Appointment / Queue" as UC009a
  usecase "UC-009b: Mark Patient as Arrived" as UC009b
  usecase "UC-009c: Record Check-In Timestamp" as UC009c
  usecase "UC-009d: Audit Log Check-In Event" as UC009d
}

Staff --> UC009a
Staff --> UC009b
UC009b --> UC009c : <<include>>
UC009b --> UC009d : <<include>>
@enduml
```

---

#### UC-010: Clinical Document Upload

- **Actor(s)**: Patient, Staff
- **Goal**: Patient or Staff uploads one or more PDF clinical documents for AI processing and inclusion in the patient's 360-Degree View.
- **Preconditions**: User is authenticated; patient profile exists in the system; document is in PDF format and does not exceed 20 MB per file.
- **Success Scenario**:
  1. User navigates to the Clinical Documents section of the patient profile.
  2. User selects one or more PDF files for upload.
  3. System validates file type (PDF only) and file size (≤20 MB per file).
  4. System uploads the file(s) to secure, encrypted storage.
  5. System queues the document(s) for AI processing.
  6. System displays a "Processing" status indicator for each uploaded document.
  7. System notifies the user (in-app notification or email) when processing is complete.
  8. System creates an audit log entry for each document upload event.
- **Extensions/Alternatives**:
  - 3a. File is not a PDF: System rejects the file with a file type validation error; other valid files in the batch proceed.
  - 3b. File exceeds 20 MB: System rejects the file with a file size error; other valid files in the batch proceed.
  - 5a. AI processing queue is backlogged: System displays an estimated processing time; document is held in queue until processed.
- **Postconditions**: Document stored in encrypted storage; AI processing queued; audit log entry created; patient 360-view updated upon processing completion.

##### Use Case Diagram
```plantuml
@startuml UC-010-Document-Upload
left to right direction
skinparam packageStyle rectangle

actor Patient
actor Staff

rectangle "Clinical Document Upload" {
  usecase "UC-010a: Select PDF Documents" as UC010a
  usecase "UC-010b: Validate File Type & Size" as UC010b
  usecase "UC-010c: Upload to Secure Storage" as UC010c
  usecase "UC-010d: Queue for AI Processing" as UC010d
  usecase "UC-010e: Notify on Processing Complete" as UC010e
}

Patient --> UC010a
Staff --> UC010a
UC010a --> UC010b : <<include>>
UC010b --> UC010c : <<include>>
UC010c --> UC010d : <<include>>
UC010d --> UC010e : <<include>>
@enduml
```

---

#### UC-011: 360-Degree Patient View Generation

- **Actor(s)**: AI Processing Engine (automated), Staff (consumer)
- **Goal**: AI engine processes uploaded clinical documents to produce a unified, de-duplicated, conflict-flagged patient view that consolidates all clinical data into a structured, verifiable profile.
- **Preconditions**: One or more clinical PDF documents have been successfully uploaded and queued for processing; AI processing engine is operational.
- **Success Scenario**:
  1. AI Processing Engine dequeues a document for processing.
  2. Engine extracts structured data from the PDF: vitals, diagnoses, medications, allergies, and clinical notes.
  3. Engine maps extracted data to standardized clinical fields.
  4. Engine aggregates extracted data with previously processed documents for the same patient.
  5. Engine de-duplicates data: identical or near-identical records collapsed into single entries with source document references retained.
  6. Engine detects critical conflicts: contradictory medications or diagnoses flagged as high-priority alerts.
  7. Engine updates the patient's 360-Degree View with aggregated, de-duplicated data and conflict flags.
  8. Engine triggers ICD-10 and CPT code mapping (UC-012).
  9. System notifies the user that the 360-view has been updated.
- **Extensions/Alternatives**:
  - 2a. PDF is a scanned image and not text-extractable: Engine applies OCR pre-processing; if OCR fails, document is flagged as "Processing Failed – Manual Review Required."
  - 6a. No conflicts detected: Engine updates the view without conflict flags.
- **Postconditions**: 360-Degree Patient View updated with extracted, aggregated, de-duplicated data; conflicts flagged where present; ICD-10 and CPT code mapping initiated.

##### Use Case Diagram
```plantuml
@startuml UC-011-360-View
left to right direction
skinparam packageStyle rectangle

actor "AI Processing Engine" as AI
actor Staff

rectangle "360-Degree Patient View Generation" {
  usecase "UC-011a: Extract Data from PDF" as UC011a
  usecase "UC-011b: Aggregate Multi-Document Data" as UC011b
  usecase "UC-011c: De-Duplicate Records" as UC011c
  usecase "UC-011d: Detect Conflicts" as UC011d
  usecase "UC-011e: Update 360 Patient View" as UC011e
  usecase "UC-011f: Trigger Code Mapping" as UC011f
}

AI --> UC011a
UC011a --> UC011b : <<include>>
UC011b --> UC011c : <<include>>
UC011c --> UC011d : <<include>>
UC011d --> UC011e : <<include>>
UC011e --> UC011f : <<include>>
Staff --> UC011e : views
@enduml
```

---

#### UC-012: Medical Code Extraction & Trust-First Verification

- **Actor(s)**: AI Processing Engine (automated), Staff (verifier)
- **Goal**: AI maps aggregated clinical data to ICD-10 and CPT codes, presents codes with source document references, and Staff accepts or rejects each code to build a verified coding record.
- **Preconditions**: 360-Degree Patient View has been generated with aggregated clinical data; Staff is authenticated with the Staff role.
- **Success Scenario**:
  1. AI Processing Engine maps aggregated patient data to ICD-10 diagnosis codes and CPT procedure codes.
  2. Engine presents each suggested code with: code value, description, confidence indicator, source document reference, and extracted text snippet.
  3. Staff reviews the code suggestion panel for the patient.
  4. Staff accepts or rejects each code individually; accepted codes are added to the verified coding record.
  5. For rejected codes, Staff may enter a reason or substitute an alternative code manually.
  6. System calculates and updates the AI-Human Agreement Rate for the session.
  7. Verified codes are stored on the patient's clinical record.
  8. System creates an audit log entry for each code accept/reject action, capturing Staff ID, code, action, and timestamp.
- **Extensions/Alternatives**:
  - 2a. AI confidence for a code suggestion is below threshold: System flags the suggestion with a "Low Confidence – Review Required" label.
  - 4a. Staff accepts all AI suggestions without modification: Agreement rate is recorded as 100% for the session.
  - 5a. Staff substitutes a code: System records both the original AI suggestion and the Staff-selected replacement for agreement rate analysis and model improvement.
- **Postconditions**: Verified ICD-10 and CPT codes stored on the patient record; AI-Human Agreement Rate updated; all accept/reject actions captured in the audit trail.

##### Use Case Diagram
```plantuml
@startuml UC-012-Code-Verification
left to right direction
skinparam packageStyle rectangle

actor "AI Processing Engine" as AI
actor Staff

rectangle "Medical Code Extraction & Trust-First Verification" {
  usecase "UC-012a: Map ICD-10 Codes" as UC012a
  usecase "UC-012b: Map CPT Codes" as UC012b
  usecase "UC-012c: Present Codes with Source" as UC012c
  usecase "UC-012d: Accept Code" as UC012d
  usecase "UC-012e: Reject or Substitute Code" as UC012e
  usecase "UC-012f: Update Agreement Rate" as UC012f
  usecase "UC-012g: Store Verified Codes" as UC012g
}

AI --> UC012a
AI --> UC012b
UC012a --> UC012c : <<include>>
UC012b --> UC012c : <<include>>
Staff --> UC012d
Staff --> UC012e
UC012d --> UC012f : <<include>>
UC012e --> UC012f : <<include>>
UC012f --> UC012g : <<include>>
@enduml
```

## Risks & Mitigations

1. **HIPAA Non-Compliance (Critical)**: Inadequate PHI encryption or audit log coverage could result in regulatory violations and significant financial and reputational penalties.
   - *Mitigation*: Enforce AES-256 encryption at rest and TLS 1.2+ in transit from day one; implement automated audit log coverage testing as part of the CI pipeline; conduct a formal HIPAA compliance review before go-live.

2. **AI Extraction Accuracy Below 98% Threshold (High)**: If AI extraction from PDFs produces inaccurate vitals, medications, or diagnoses, clinical prep quality degrades and patient safety is at risk.
   - *Mitigation*: Implement the Trust-First verification workflow requiring Staff to confirm all AI suggestions before committing to the patient record; track AI-Human Agreement Rate as a key operational metric; establish a feedback loop for rejected codes to support model improvement.

3. **Dynamic Slot Swap Race Conditions (High)**: Concurrent preferred slot evaluations for the same newly available slot could result in double-booking.
   - *Mitigation*: Implement optimistic locking or database-level row locking on slot records during swap execution; enforce atomic slot swap transactions; add integration tests specifically covering concurrent swap scenarios.

4. **Free-Tier Infrastructure Capacity Limits (Medium)**: Hosting on Netlify, Vercel, or GitHub Codespaces with Upstash Redis imposes bandwidth, compute, and storage constraints that may impact performance at scale.
   - *Mitigation*: Implement aggressive caching with Upstash Redis for slot availability queries and patient profile reads; design a stateless API layer for horizontal scaling; establish load testing benchmarks against free-tier limits before go-live.

5. **Scanned PDF OCR Failure (Medium)**: Clinical documents that are image-based rather than text-based PDFs may fail AI extraction, leaving the 360-view incomplete and requiring manual intervention.
   - *Mitigation*: Implement OCR pre-processing (e.g., Tesseract) before AI extraction; display clear processing status to users; provide a manual data entry fallback for documents that cannot be processed automatically.

## Constraints & Assumptions

1. **Free-Tier Hosting Only**: The platform MUST operate exclusively on free-tier hosting platforms (Netlify, Vercel, GitHub Codespaces) and MUST NOT incur paid cloud costs (AWS, Azure) during Phase 1. All architectural and infrastructure decisions must account for free-tier resource limits.

2. **Staff-Exclusive Check-In**: It is assumed that all physical patient check-in at the facility is controlled by Staff. The system is not designed for any patient self-service check-in scenarios; this is a deliberate business process decision enforced by the platform.

3. **Soft Insurance Check Only**: The insurance pre-check is a soft validation against a static internal dummy record set. Real-time eligibility verification with external payers is explicitly out of scope for Phase 1. Downstream workflows must not treat the pre-check result as a definitive eligibility determination.

4. **AI Processing Tooling is Free/Open-Source**: The selection of specific AI document processing libraries for PDF extraction and medical coding MUST be limited to open-source or free-tier tools only (e.g., Apache Tika, Tesseract OCR, open-source NLP models), consistent with the free infrastructure constraint.

5. **Single Patient Context (No Family Profiles)**: It is assumed that patient profiles represent individual adults only. Family member profiles, minor patient workflows, guardian-managed accounts, and multi-patient household management are out of scope for Phase 1 and must not be baked into data model structures in ways that would prevent future addition.