---
title: "Epic Backlog – Unified Patient Access & Clinical Intelligence Platform"
version: "1.0"
date: "2026-05-06"
status: "Draft"
source: ".propel/context/docs/spec.md, .propel/context/docs/design.md, .propel/context/docs/models.md, .propel/context/docs/figma_spec.md"
---

# Epic Backlog – Unified Patient Access & Clinical Intelligence Platform

## Epic Summary Table

> **Project Type**: Green-field — no existing codebase, no `codeanalysis.md`.  
> **EP-TECH**: Required (first epic).  
> **EP-DATA**: Required — `design.md` contains 14 DR-XXX requirements and 13 named domain entities.  
> **EP-DATA Decomposition**: 14 DRs exceed the ~12 requirement limit → split into EP-DATA-I (core domain entities) and EP-DATA-II (compliance & operational entities).  
> **Total Requirements Mapped**: 152 (45 FR + 12 UC + 22 NFR + 15 TR + 14 DR + 16 AIR + 28 UXR)  
> **Orphaned Requirements**: 0

| Epic ID | Epic Title | Mapped Requirement IDs |
|---------|------------|------------------------|
| EP-TECH | Project Scaffolding & Base Infrastructure | TR-001, TR-002, TR-003, TR-004, TR-008, TR-009, TR-010, TR-011, TR-014, TR-015, NFR-021, NFR-022 |
| EP-DATA-I | Core Domain Entity Scaffolding | DR-001, DR-002, DR-003, DR-004, DR-005, DR-006, DR-007, DR-008 |
| EP-DATA-II | Compliance & Operational Entity Scaffolding | DR-009, DR-010, DR-011, DR-012, DR-013, DR-014 |
| EP-001 | Patient Registration & Account Management | FR-001, FR-002, FR-003, FR-006, FR-007, UC-001, NFR-007, NFR-008, NFR-009, UXR-001, UXR-202, UXR-604 |
| EP-002 | Appointment Booking & Slot Management | FR-009, FR-010, FR-011, FR-015, FR-027, FR-028, UC-002, UC-007, NFR-001, NFR-015, NFR-019, NFR-020, UXR-101 |
| EP-003 | Slot Swap Automation & No-Show Risk | FR-012, FR-013, FR-016, FR-021, FR-022, FR-023, UC-003, UC-005, NFR-002, NFR-003, UXR-502, UXR-505 |
| EP-004 | Notifications, Reminders & Calendar Sync | FR-014, FR-024, FR-025, FR-026, UC-006, NFR-014, NFR-018, TR-012, TR-013, UXR-504 |
| EP-005 | AI-Assisted Patient Intake | FR-017, FR-018, FR-019, FR-020, UC-004, NFR-005, AIR-001, AIR-007, AIR-O01, TR-007, UXR-102, UXR-204, UXR-503 |
| EP-006 | Clinical Document Upload & AI Processing | FR-034, FR-035, FR-036, FR-037, UC-010, NFR-004, NFR-016, AIR-002, AIR-003, TR-005, TR-006, UXR-603 |
| EP-007 | 360° Patient View & Conflict Detection | FR-038, UC-011, NFR-017, AIR-004, AIR-O02, AIR-O03, AIR-Q02, AIR-Q03, AIR-S01, AIR-S03, UXR-403 |
| EP-008 | Trust-First Medical Code Verification | FR-039, FR-040, FR-041, FR-042, UC-012, AIR-005, AIR-006, AIR-Q01, AIR-S02, UXR-103, UXR-404 |
| EP-009 | Staff Walk-In Booking & Queue Management | FR-008, FR-029, FR-030, FR-031, FR-032, FR-033, UC-008, UC-009, UXR-104, UXR-302, UXR-402 |
| EP-010 | HIPAA Compliance & Security Controls | FR-004, FR-005, FR-043, FR-044, FR-045, NFR-006, NFR-010, NFR-011, NFR-012, NFR-013 |
| EP-011 | Frontend Quality, Accessibility & Performance | UXR-002, UXR-003, UXR-201, UXR-203, UXR-205, UXR-301, UXR-303, UXR-401, UXR-501, UXR-601, UXR-602 |

---

## Epic Descriptions

---

### EP-TECH: Project Scaffolding & Base Infrastructure

**Business Value**: Enables all subsequent development by establishing the project foundation — technology stack, development environment, CI/CD pipelines, base architecture, and foundational integrations. No feature epic can begin before EP-TECH is complete.

**Description**: Bootstrap the complete application skeleton for the Unified Patient Access & Clinical Intelligence Platform. This includes initializing the React 18 SPA with Netlify/Vercel deployment, the ASP.NET Core (.NET 8) backend with IIS/Windows Services hosting, PostgreSQL 16 + pgvector database, Upstash Redis cache, Hangfire background job engine, MailKit/SMS adapter scaffolding, QuestPDF library, EF Core migrations framework, JWT authentication infrastructure, and versioned REST API structure. Structured JSON logging (Serilog) and zero-downtime migration capability are established here. No PHI flows yet — this epic covers developer tooling and project structure only.

**UI Impact**: No

**Screen References**: N/A

**Key Deliverables**:
- React 18.x SPA project scaffolding with Netlify/Vercel deployment pipeline (TR-001)
- ASP.NET Core .NET 8 backend project with IIS/Windows Services hosting configuration (TR-002, TR-015)
- PostgreSQL 16 + pgvector 0.7+ database provisioned and connected (TR-003)
- Upstash Redis integration with 30s TTL configuration (TR-004)
- Hangfire Community (PostgreSQL-backed) background job engine initialized (TR-010)
- MailKit SMTP + SMS adapter interface with retry-capable delivery skeleton (TR-011)
- JWT bearer token authentication with ASP.NET Core Identity, 15-min expiry, refresh rotation (TR-008)
- Versioned REST API structure (`/api/v1/`) with OpenAPI/Swashbuckle documentation (TR-009)
- EF Core 8 migrations framework with forward-compatible migration script pattern (TR-014)
- Zero-downtime migration deployment gate in CI/CD pipeline (NFR-021)
- Serilog structured JSON logging to stdout for all API, job, and error events (NFR-022)

**Dependent EPICs**:
- None

---

### EP-DATA-I: Core Domain Entity Scaffolding

**Business Value**: Enables data persistence for all core platform features — booking, intake, clinical documents, and clinical intelligence — by scaffolding the eight primary domain entities with their relationships, constraints, and optimistic locking.

**Description**: Create and migrate all eight core domain entities via EF Core versioned migrations. Entities include the role-discriminated User, the Appointment state machine (Draft→Confirmed→Arrived→Completed/Cancelled), AppointmentSlot with RowVersion optimistic lock, IntakeRecord with AI/Manual source flag, ClinicalDocument with processing lifecycle, PatientClinicalDataPoint with de-duplication chain, ClinicalConflict with severity classification, and MedicalCodeSuggestion with Trust-First workflow state. All relationships, foreign keys, and domain indexes are established. PHI field values are encrypted at application layer in EP-DATA-II — this epic establishes the schema shape only.

**UI Impact**: No

**Screen References**: N/A

**Key Deliverables**:
- `User` entity with UUID PK, Role discriminator, `IsActive`, `LastLoginAt`, PHI demographic fields (DR-001)
- `Appointment` entity with status state machine, `NoShowRiskLevel`, `InsurancePreCheckResult`, `RowVersion` (DR-002)
- `AppointmentSlot` entity with `(StartDateTime, Status)` composite index, `RowVersion` (DR-003)
- `IntakeRecord` entity with `Source` (AI/Manual), JSONB vitals/history/medications/allergies, `IsConfirmedByPatient` (DR-004)
- `ClinicalDocument` entity with `ProcessingStatus` lifecycle (Queued/Processing/Completed/Failed) (DR-005)
- `PatientClinicalDataPoint` entity with `Category`, `IsDuplicate`, `MergedIntoDataPointId` de-dup chain (DR-006)
- `ClinicalConflict` entity with `ConflictType`, `Severity` (Critical/High), `IsAcknowledged` (DR-007)
- `MedicalCodeSuggestion` entity with `StaffAction` (Pending/Accepted/Rejected/Substituted), `ConfidenceScore` (DR-008)
- EF Core versioned migration scripts for all eight entities

**Dependent EPICs**:
- EP-TECH - Foundational - Requires EF Core migrations framework and PostgreSQL connection

---

### EP-DATA-II: Compliance & Operational Entity Scaffolding

**Business Value**: Enables HIPAA-compliant audit logging, soft insurance pre-check, notification tracking, column-level PHI encryption, and database backup — completing the full data layer required before feature epics touch patient-identifiable data.

**Description**: Create and migrate the remaining six domain entities covering compliance and operational concerns: AuditLog (append-only, INSERT-only DB role), InsuranceRecord (internal dummy dataset), NotificationLog (retry tracking), ReminderConfiguration (per-appointment-type template storage), and apply column-level encryption to all PHI fields using .NET Data Protection API across all entities established in EP-DATA-I. Configure daily database backup and WAL-based point-in-time recovery (PITR). Establish the dedicated PostgreSQL role with INSERT-only grants on the AuditLog table.

**UI Impact**: No

**Screen References**: N/A

**Key Deliverables**:
- `AuditLog` entity — append-only table with INSERT-only PostgreSQL role; no application-layer UPDATE/DELETE (DR-009)
- `InsuranceRecord` entity — internal dummy static dataset seeded on migration (DR-010)
- `NotificationLog` entity with `AttemptCount`, `Status` (Pending/Sent/Failed), `LastAttemptAt` (DR-011)
- Column-level encryption applied to all PHI fields (email, name, phone, DOB, clinical values, storage paths) via .NET Data Protection API (DR-012)
- PostgreSQL daily backup job + WAL archiving for PITR with 30-day retention (DR-013)
- EF Core forward-compatible migration scripts for all six compliance/operational entities (DR-014)

**Dependent EPICs**:
- EP-DATA-I - Decomposed - This is Part II of the EP-DATA epic; depends on core entity schema from EP-DATA-I

---

### EP-001: Patient Registration & Account Management

**Business Value**: Establishes the secure identity layer that gates all platform access — patients can self-register and manage their profiles; Admins control account lifecycle; role-based access is enforced from the first request.

**Description**: Implement the complete patient-facing registration and authentication flow including email verification, role-based access control for Patient/Staff/Admin roles, 15-minute session timeout with in-progress data preservation, account lockout after 5 failed attempts, and Admin-managed account lifecycle (create, update, deactivate). Patients can view and update their own demographic, contact, and insurance profile information without staff involvement. Role-specific dashboards are rendered post-login. All form fields have persistent visible labels and session timeout warnings are surfaced via countdown modal.

**UI Impact**: Yes

**Screen References**: SCR-001 (Registration), SCR-002 (Email Verification), SCR-003 (Login), SCR-011 (Patient Profile)

**Key Deliverables**:
- Self-registration form with email uniqueness validation, password strength check, and email verification link dispatch (FR-006)
- Email verification flow with 24-hour link expiry and "Resend verification" CTA (FR-006)
- Login with role-gated redirect to role-specific dashboard; 5-attempt lockout (FR-001, NFR-009)
- JWT-based RBAC enforcement — Patient/Staff/Admin claims validated on every API request (FR-001, NFR-007)
- Admin: create, update, and deactivate user accounts with immediate access revocation (FR-002)
- 15-minute automatic session timeout with server-side token invalidation and client-side form state preservation (FR-003, NFR-008)
- Patient self-service profile edit (demographics, contact, insurance info) without staff involvement (FR-007)
- Role-specific entry dashboard rendered within 1s of login; cross-role nav items absent (UXR-001)
- Persistent visible `<label>` elements above all form fields across registration, login, and profile screens (UXR-202)
- Session timeout warning modal at 13-min mark with countdown timer, "Stay Signed In", and "Save & Sign Out" CTAs (UXR-604)

**Dependent EPICs**:
- EP-TECH - Foundational - Requires JWT/Identity auth infrastructure and REST API framework
- EP-DATA-I - Foundational - Requires User entity with role discriminator and PHI fields
- EP-DATA-II - Foundational - Requires column-level PHI encryption and AuditLog table for login/creation events

---

### EP-002: Appointment Booking & Slot Management

**Business Value**: Delivers the platform's primary patient-facing value — a real-time, conflict-safe appointment booking flow with waitlist support, soft insurance pre-check, and concurrent-safe slot management — directly targeting the 15% no-show rate reduction goal.

**Description**: Implement the end-to-end appointment booking workflow: real-time slot availability search (Redis-cached, max 30s staleness), appointment creation with preferred slot designation, waitlist join for fully booked windows, and self-service cancel/reschedule. Soft insurance pre-check validates patient-provided provider name and member ID against the internal dummy record set and displays a clearly labelled soft-check result. All booking operations are protected by database-level optimistic locking (`RowVersion`) to prevent double-booking under concurrent load. The complete booking flow is completable in ≤5 steps from the patient dashboard, fully functional on mobile (320px+).

**UI Impact**: Yes

**Screen References**: SCR-004 (Patient Dashboard), SCR-005 (Slot Search), SCR-006 (Booking Confirmation), SCR-007 (My Appointments), SCR-012 (Waitlist)

**Key Deliverables**:
- Real-time appointment slot search by date range with Redis-cached availability (max 30s staleness) (FR-009, NFR-020)
- Appointment booking flow: slot select → insurance pre-check → preferred slot designation → confirm (FR-010, FR-011, UC-002)
- Optimistic locking (`RowVersion`) on AppointmentSlot records — no double-booking under concurrent requests (NFR-015, NFR-019)
- Waitlist join for fully booked windows; automatic notification when a matching slot opens (FR-015)
- Soft insurance pre-check against internal dummy InsuranceRecord set; result displayed with soft-check disclaimer (FR-027, FR-028, UC-007)
- Patient self-service appointment cancellation and reschedule with automatic slot release within 5 minutes (FR-016)
- Booking completable in ≤5 steps (Registration → Search → Select → Insurance → Confirm) (UXR-101)
- 2-second API response time at 95th percentile for booking and profile endpoints under normal load (NFR-001)

**Dependent EPICs**:
- EP-TECH - Foundational - Requires Hangfire (slot release jobs), Redis, and REST API framework
- EP-DATA-I - Foundational - Requires Appointment, AppointmentSlot, and InsuranceRecord entity schemas

---

### EP-003: Slot Swap Automation & No-Show Risk

**Business Value**: Automates the preferred slot upgrade experience (eliminating manual staff intervention) and proactively surfaces no-show risk to clinical staff — directly targeting the no-show rate reduction and the 5-minute swap SLA defined in the platform's success criteria.

**Description**: Implement the Hangfire-backed preferred slot swap automation: when a slot matching a patient's stored preference becomes available (via cancellation or reschedule), the system atomically swaps the appointment, releases the original slot, and dispatches multi-channel notification within 5 minutes. Concurrent swap conflicts are handled via optimistic locking with one retry. Implement configurable no-show risk scoring: at booking confirmation, the system evaluates configurable rules (prior no-show history, lead time, insurance status, intake completion) and assigns Low/Medium/High risk level, persists it on the appointment, and surfaces a visual flag to Staff for High-risk cases. High-risk appointments trigger additional reminder attempts. Slot availability refreshes in the patient-facing UI within 30 seconds without manual reload.

**UI Impact**: Yes

**Screen References**: SCR-004 (Patient Dashboard — swap notification), SCR-007 (My Appointments — swap alert), SCR-013 (Staff Dashboard — risk badge)

**Key Deliverables**:
- Hangfire recurring job: detect preferred slot availability, atomic swap within 5 minutes of slot becoming available (FR-012, NFR-003)
- Multi-channel patient notification (SMS + email) dispatched immediately upon successful swap with new appointment details (FR-013)
- Optimistic locking on swap execution; one automatic retry on conflict; unresolved conflicts flagged to Staff (FR-012)
- Original slot released to available pool atomically within the same swap transaction (FR-012)
- Configurable no-show risk rules: prior no-show history, lead time, insurance validation status, intake completion status (FR-022)
- Risk score computed at booking confirmation; Low/Medium/High level stored on Appointment record (FR-021)
- High-risk appointments flagged with visual indicator on Staff dashboard; additional reminder attempts scheduled (FR-023)
- Slot availability updates reflected in patient-facing slot calendar within 30 seconds via Redis cache invalidation (NFR-002)
- Real-time swap notification surfaced in patient dashboard ≤5 minutes after swap without manual refresh (UXR-505)
- Slot calendar auto-refresh indicator visible during availability update cycle (UXR-502)

**Dependent EPICs**:
- EP-TECH - Foundational - Requires Hangfire background job engine and Redis cache
- EP-DATA-I - Foundational - Requires Appointment and AppointmentSlot entities with RowVersion

---

### EP-004: Notifications, Reminders & Calendar Sync

**Business Value**: Reduces no-show rates through automated multi-channel appointment reminders and enables seamless calendar integration — directly traceable to the platform's 15% no-show reduction success criterion.

**Description**: Implement the complete notification pipeline: PDF appointment confirmation generated via QuestPDF and delivered via email upon booking confirmation; configurable SMS and email reminders dispatched at Admin-defined intervals (e.g., 72h and 24h before appointment) with per-appointment-type message templates; Google Calendar API v3 and Microsoft Graph API v1.0 OAuth 2.0 calendar sync for appointment creation and updates. Failed notification deliveries are retried up to 3 times with exponential backoff before logging to the dead-letter notification log for Staff visibility. Calendar sync failures are non-blocking — booking confirmation proceeds independently of sync success. Admin and Staff can configure reminder timing, frequency, and templates per appointment type.

**UI Impact**: Yes

**Screen References**: SCR-006 (Booking Confirmation — PDF delivery), SCR-021 (Reminder Config)

**Key Deliverables**:
- QuestPDF-generated appointment confirmation PDF emailed to patient upon successful booking (FR-014, TR-013)
- Hangfire-backed reminder job: SMS and email dispatched at configurable intervals per appointment type (FR-024)
- Admin/Staff configurable reminder timing, frequency, and message templates per appointment type (FR-025)
- Google Calendar API v3 + Microsoft Graph API v1.0 OAuth 2.0 calendar event creation and update on appointment sync (FR-026, TR-012)
- Calendar sync failures logged as non-blocking events; booking confirmation completes independently (NFR-018)
- Notification delivery retry: 3 attempts with exponential backoff; dead-letter log entry after final failure (NFR-014)
- Success toast notifications auto-dismiss after 4 seconds; error banners persist until explicitly dismissed; destructive actions require modal confirmation (UXR-504)
- ReminderConfiguration entity seeded with default 72h/24h intervals; Admin UI form for per-type override (FR-025)

**Dependent EPICs**:
- EP-TECH - Foundational - Requires MailKit/SMS adapter, Hangfire, and QuestPDF
- EP-DATA-II - Foundational - Requires NotificationLog entity for delivery tracking

---

### EP-005: AI-Assisted Patient Intake

**Business Value**: Reduces clinical pre-visit preparation by enabling patients to submit structured health history through an AI-guided conversational flow — directly targeting the 20-minute → 2-minute prep time reduction goal — while guaranteeing manual form fallback when AI is unavailable.

**Description**: Implement the AI-assisted conversational intake using Ollama (Llama 3.1 8B / Mistral 7B) as the on-premise LLM runtime via the FastAPI sidecar. The AI guides patients through contextual health history questions; all extracted items (symptoms, medications, history, allergies) are presented for explicit patient confirmation before persisting. Patients can switch to the traditional manual intake form at any point — all AI-captured data is preserved in the form fields without loss. Patients can self-edit any submitted intake data without staff involvement. A persistent "Switch to Manual Form" control is visible at all AI intake steps. When the AI pipeline is below the confidence threshold (0.70) or unavailable, the system automatically activates manual mode with a user-friendly message and CTA. AI responses are delivered within 3 seconds per exchange with a typing indicator; a 10-second timeout fallback message is shown if the LLM exceeds latency.

**UI Impact**: Yes

**Screen References**: SCR-008 (AI Intake Chat), SCR-009 (Manual Intake Form)

**Key Deliverables**:
- Ollama 0.3+ with Llama 3.1 8B / Mistral 7B Instruct as on-premise LLM runtime (TR-007, AIR-001)
- AI conversational intake flow: contextual NLU questions → extracted item presentation → patient confirmation → IntakeRecord persist (FR-017, AIR-001)
- Manual intake form as always-available alternative capturing identical structured fields (FR-018)
- AI↔Manual toggle: seamless switch with zero data loss in both directions at any intake step (FR-019, UXR-102)
- Patient self-service intake edit flow: all submitted fields editable without staff involvement (FR-020)
- Token budget enforcement: ≤4,096 tokens per LLM inference request; chunking for long inputs (AIR-O01)
- Automatic fallback to manual mode when AI confidence < 0.70 or pipeline exception; no AI output auto-committed (AIR-007)
- AI typing indicator displayed within 1 second of patient message submission; 10-second timeout fallback CTA (UXR-503, NFR-005)
- ARIA `aria-live="polite"` live regions on AI chat interface for screen reader announcement of new messages (UXR-204)
- AI pipeline unavailability message: user-friendly text + "Use Manual Form" CTA; zero raw exceptions exposed to patient (UXR-603 scoped to intake screen)

**Dependent EPICs**:
- EP-TECH - Foundational - Requires FastAPI NLP sidecar infrastructure, Hangfire, and API framework
- EP-DATA-I - Foundational - Requires IntakeRecord entity

---

### EP-006: Clinical Document Upload & AI Processing

**Business Value**: Unlocks the platform's core clinical intelligence engine by enabling secure PDF document upload and automated AI extraction — the foundational pipeline that populates the 360° Patient View with structured, traceable clinical data.

**Description**: Implement secure clinical PDF document upload for authenticated patients and Staff (max 20 MB per file, multi-document batch), encrypted file storage, and the full AI processing pipeline: Apache Tika for text-based PDFs, Tesseract OCR for scanned/image-based PDFs, medspaCy + spaCy clinical NLP for field extraction (vitals, diagnoses, medications, allergies), and pgvector embedding for semantic de-duplication. Uploaded documents are queued via Hangfire for asynchronous processing with in-app and email status notifications. Documents remain in queue without data loss under burst conditions. Processing completes within 10 minutes at the 95th percentile. If the AI pipeline is unavailable, the document is queued for retry — the upload itself succeeds and a user-friendly circuit-breaker message is shown.

**UI Impact**: Yes

**Screen References**: SCR-010 (Document Upload)

**Key Deliverables**:
- Secure PDF upload endpoint: file type (PDF only) and size (≤20 MB) validation; multi-document batch support (FR-034)
- Encrypted file storage: StoragePath field encrypted via Data Protection API; DocumentId UUID in DB (FR-034, DR-005)
- Hangfire-backed asynchronous document processing queue with burst-tolerant durability (NFR-016)
- Apache Tika 2.x for text-extractable PDF parsing; Tesseract OCR 5.x for scanned/image-based PDFs (TR-005, AIR-002)
- FastAPI Python NLP sidecar with medspaCy 1.x + spaCy 3.7 (en_core_sci_lg) for clinical NER field extraction: vitals, diagnoses, medications, allergies (TR-006, AIR-002)
- pgvector cosine similarity for semantic de-duplication: near-duplicate records collapsed with source document references retained (FR-037, AIR-003)
- Multi-document aggregation: extracted data merged by clinical field category and document date into unified patient profile (FR-036)
- AI processing completed within 10 minutes at 95th percentile from upload to suggestion availability (NFR-004, AIR-Q02 via EP-007)
- User-friendly AI pipeline unavailability message on document upload screen; circuit-breaker state logged in Serilog only (UXR-603)

**Dependent EPICs**:
- EP-TECH - Foundational - Requires Hangfire background job engine, FastAPI sidecar, and pgvector
- EP-DATA-I - Foundational - Requires ClinicalDocument and PatientClinicalDataPoint entity schemas

---

### EP-007: 360° Patient View & Conflict Detection

**Business Value**: Delivers the platform's Trust-First clinical intelligence — Staff can see a unified, de-duplicated, conflict-flagged patient profile built from all uploaded documents — reducing clinical prep from 20+ minutes to a verified 2-minute action and directly surfacing patient safety risks.

**Description**: Implement the 360-Degree Patient View that aggregates all PatientClinicalDataPoint records (vitals, medications, diagnoses, allergies) extracted by EP-006 into a unified, tabbed staff-facing profile. Critical conflict detection runs on aggregation: drug-drug interactions are checked against a locally cached OpenFDA/RxNorm dataset (no PHI transmitted); contradictory diagnoses are flagged. Detected conflicts surface as Critical/High severity alerts on the patient profile. AI-extracted items are visually distinguished from human-confirmed items using `AI` chip (blue) / `✓` chip (green) / clock chip (grey) badges. A circuit breaker monitors the AI pipeline — 3 consecutive failures in 5 minutes opens the circuit, pauses queued documents, alerts Staff via dashboard, and activates manual coding mode. All AI inference events are logged in the immutable audit trail with PHI redacted from prompt representations. Model versions are pinned with rollback capability within 24 hours if AI-Human Agreement Rate drops below 95%.

**UI Impact**: Yes

**Screen References**: SCR-017 (Patient 360° View)

**Key Deliverables**:
- 360° Patient View: tabbed display of aggregated clinical data (Vitals, Medications, Diagnoses, Allergies) with source document references (UC-011)
- Critical conflict detection: drug-drug interactions via locally cached OpenFDA/RxNorm; contradictory diagnoses via NLP comparison (FR-038, AIR-004)
- Conflict alerts surfaced as Critical/High severity banners on patient profile; `IsAcknowledged` workflow for Staff (FR-038, AIR-004)
- AI vs human-confirmed data visual distinction: `AI` chip (blue), `✓` chip (green), clock chip (grey) per designsystem.md tokens (UXR-403)
- Circuit breaker: 3 consecutive AI pipeline failures in 5 minutes → circuit opens, queued documents paused, Staff alerted, manual mode activated (AIR-O02)
- All AI inference events logged in immutable AuditLog: model invoked, token count, output schema validation result, confidence scores; PHI redacted from prompt representation (AIR-S03)
- Model version pinning for LLM and NLP classifiers; rollback within 24 hours if agreement rate drops below 95% post-deployment (AIR-O03)
- AI output validated against clinical data model schema before persist; non-conforming outputs discarded and logged (AIR-Q03)
- Full AI document processing pipeline completes within 10 minutes at 95th percentile (AIR-Q02)
- All AI inference on-premise via Ollama/FastAPI; zero PHI transmitted to external model APIs (AIR-S01)
- "Manual Coding Required" indicator shown when AI coding pipeline confidence falls below threshold or encounters failure (NFR-017)

**Dependent EPICs**:
- EP-TECH - Foundational - Requires FastAPI NLP sidecar, pgvector, and API framework
- EP-DATA-I - Foundational - Requires ClinicalConflict and PatientClinicalDataPoint entity schemas

---

### EP-008: Trust-First Medical Code Verification

**Business Value**: Enables Staff to rapidly verify AI-suggested ICD-10 and CPT codes with source-linked citations — transforming an opaque black-box AI output into a transparent, auditable, human-controlled coding workflow that targets ≥98% AI-Human Agreement Rate.

**Description**: Implement the Trust-First code verification panel for Staff. The AI pipeline (Clinical BERT classifier via the FastAPI sidecar) maps aggregated patient data to ICD-10 diagnosis codes and CPT procedure codes, each presented with a confidence score, source document reference, and extracted text snippet. The source citation MUST render before the accept/reject action buttons are visible. Staff can accept, reject, or substitute each code individually; accepted codes are added to the verified coding record. The AI-Human Agreement Rate is calculated per session and reported in aggregate to Admin. All accept/reject/substitute actions are captured in the AuditLog with Staff attribution. Confidence bars display color-coded (≥85% green, 70–84% amber, <70% red) and numeric percentage values side by side.

**UI Impact**: Yes

**Screen References**: SCR-018 (Code Verification), SCR-023 (AI Report — aggregate metrics)

**Key Deliverables**:
- Clinical BERT classifier (HuggingFace fine-tuned) for ICD-10 diagnosis code mapping with per-code confidence scores and source text citations (FR-039, AIR-005)
- CPT procedure code mapping using the same NLP pipeline with confidence scores and source text citations (FR-040, AIR-006)
- Trust-First presentation: source document reference and extracted text snippet rendered BEFORE accept/reject action buttons (FR-041, UXR-103, AIR-S02)
- Staff per-code accept / reject / substitute workflow; substituted codes record both original AI suggestion and Staff replacement (FR-041)
- AI-Human Agreement Rate: calculated per coding session (% accepted without modification); aggregate reporting for Admin dashboard (FR-042, AIR-Q01)
- ≥98% AI-Human Agreement Rate operational target tracked and surfaced on SCR-023 (AIR-Q01)
- Confidence bar: color-coded (≥85% green / 70–84% amber / <70% red) with numeric percentage displayed beside bar (UXR-404)
- All accept/reject/substitute actions captured in AuditLog: Staff ID, code value, action, timestamp (FR-041, AIR-S02)
- "Low Confidence – Review Required" label on suggestions below 0.70 threshold (AIR-007 scoped to code panel)

**Dependent EPICs**:
- EP-TECH - Foundational - Requires FastAPI NLP sidecar and API framework
- EP-DATA-I - Foundational - Requires MedicalCodeSuggestion entity with StaffAction workflow state

---

### EP-009: Staff Walk-In Booking & Queue Management

**Business Value**: Gives clinical staff exclusive, efficient control over same-day walk-in operations and patient arrival marking — eliminating self-check-in risks, providing keyboard-accessible queue reordering, and ensuring accurate scheduling data for operational reporting.

**Description**: Implement the Staff-only walk-in booking flow and same-day queue management. Staff can create walk-in appointments with or without a linked patient account (minimum demographic details required; full account creation optional). The same-day queue view supports adding patients, drag-handle or keyboard-arrow-driven reordering (ARIA role="listbox"), and removal with a confirmation prompt. Staff mark patients as "Arrived" from the appointment or queue view, updating status and recording the check-in timestamp. All patient self-check-in pathways (mobile, web, QR) are blocked at the API layer. All queue and arrival actions are captured in the AuditLog. Staff screens are optimized desktop-first (1024px+); mobile displays a read-only summary with "Open on desktop" guidance. Risk badges on the Staff dashboard use color + ⚠ icon + text label to communicate risk level (never color alone).

**UI Impact**: Yes

**Screen References**: SCR-013 (Staff Dashboard), SCR-014 (Walk-In Booking), SCR-015 (Queue Management), SCR-016 (Appointment Detail)

**Key Deliverables**:
- Walk-in booking endpoint restricted to Staff role at API layer; Patient-role tokens return 403 (FR-029)
- Walk-in booking with optional patient account creation: minimum demographic (name, phone) required; full account optional post-booking (FR-030, FR-008, UC-008)
- Same-day queue: add to queue, reorder (drag handle + keyboard arrow keys), remove with confirmation prompt (FR-031, UC-008)
- Staff-only "Mark as Arrived" action: updates AppointmentStatus to "Arrived", records check-in timestamp, writes AuditLog entry (FR-032, UC-009)
- API-layer block on all patient self-check-in paths — Patient-role tokens cannot invoke check-in status transitions (FR-033)
- Keyboard-driven queue reordering via up/down arrow keys; ARIA `role="listbox"` or equivalent applied to queue list (UXR-104)
- Staff screens desktop-first (1024px+); mobile renders read-only appointment summary with "Open on desktop" guidance (UXR-302)
- Risk badge: red background + ⚠ icon + "High Risk" text; amber + ● + "Medium Risk"; green + ✓ + "Low Risk" (UXR-402)
- All queue modification and arrival events captured in AuditLog with Staff ID, patient ID, appointment ID, and timestamp (UC-009)

**Dependent EPICs**:
- EP-TECH - Foundational - Requires JWT RBAC enforcement and REST API framework
- EP-DATA-I - Foundational - Requires Appointment and AppointmentSlot entities

---

### EP-010: HIPAA Compliance & Security Controls

**Business Value**: Ensures the platform meets all HIPAA Security Rule obligations and OWASP Top 10 mitigations — protecting patient data, avoiding regulatory penalties, and providing the immutable audit trail required for 6-year PHI access record retention.

**Description**: Implement all HIPAA-mandated and security-hardening controls as structural, non-bypassable constraints. Enforces AES-256 encryption at rest and TLS 1.2+ in transit across all PHI data paths. The AuditLog table receives an INSERT-only PostgreSQL role (no application UPDATE/DELETE), with 6-year retention enforced at the infrastructure level. OWASP Top 10 mitigations are applied: parameterized queries (SQL injection), Content Security Policy headers and output encoding (XSS), anti-forgery tokens (CSRF), and server-side RBAC on all endpoints (broken access control). The system achieves 99.9% uptime for booking and core profile access. All AI pipeline failures are handled gracefully — manual fallback is always available, no clinical operations are blocked. Every PHI access and Staff action produces an immutable AuditLog entry with full attribution.

**UI Impact**: Yes

**Screen References**: SCR-022 (Audit Log — Admin view)

**Key Deliverables**:
- TLS 1.2+ enforced on all API endpoints; AES-256 (via .NET Data Protection API) for all PHI at rest (FR-004, NFR-006)
- Immutable audit log: AuditLog table restricted to INSERT-only PostgreSQL role; no application-layer UPDATE/DELETE permitted (FR-005, NFR-010)
- Audit log entry generated for every PHI access: user ID, role, action (VIEW/CREATE/UPDATE/DELETE), record type, record ID, timestamp, source IP (FR-043)
- Audit log entry generated for every Staff action on appointments, queues, and clinical records (FR-044)
- HIPAA-compliant PHI storage: all PHI in encrypted form; all data access via authenticated, authorized API endpoints only (FR-045, NFR-006)
- 6-year audit log retention enforced with append-only table and no application-layer deletion path (NFR-010)
- OWASP Top 10 mitigations: parameterized queries, CSP headers, output encoding, anti-CSRF tokens, server-side RBAC enforcement on all endpoints (NFR-011)
- 99.9% uptime for booking and core patient profile access paths over any rolling 30-day window (NFR-012)
- Graceful degradation: manual intake, booking, and queue operations continue uninterrupted when AI pipeline is unavailable (NFR-013)

**Dependent EPICs**:
- EP-TECH - Foundational - Requires .NET Data Protection API, CORS/CSP middleware, and API framework
- EP-DATA-II - Foundational - Requires AuditLog entity with INSERT-only DB role and column-level PHI encryption

---

### EP-011: Frontend Quality, Accessibility & Performance

**Business Value**: Ensures every patient and staff interface meets WCAG 2.2 AA accessibility standards, performs within defined latency thresholds, and delivers a consistent, token-compliant visual design — reducing accessibility risk, supporting clinical staff at the front desk, and building patient trust through reliability.

**Description**: Implement cross-cutting frontend quality controls applied to all 23 screens. All screens comply with WCAG 2.2 Level AA — no hard-coded hex values outside the token system, all interactive elements have visible keyboard focus indicators with 3:1 contrast ratio, and appointment risk / AI confidence levels use both color AND text/icon (never color alone). Three responsive breakpoints (Mobile 320px+, Tablet 768px+, Desktop 1024px+) are validated with no horizontal scroll. Patient booking, intake, and document upload flows are fully functional on mobile (320px+) — no content clipped. Every API-driven section displays a loading skeleton within 200ms of request initiation. Session timeout warning modal appears at the 13-minute mark with countdown timer. All form field validation errors display inline beneath the field — the form does not submit with invalid fields. Booking conflict errors show immediately with slot calendar reload, preserving all other form field data.

**UI Impact**: Yes

**Screen References**: All 23 screens (SCR-001 through SCR-023)

**Key Deliverables**:
- WCAG 2.2 Level AA compliance across all screens — zero critical WAVE/axe audit errors per screen (UXR-201)
- Session timeout warning modal with countdown timer, "Stay Signed In", and "Save & Sign Out" CTAs — accessible on all authenticated screens (UXR-002)
- ≤3 clicks from any role dashboard to any platform feature; click-count audit passing for all navigation paths (UXR-003)
- Visible keyboard focus indicators with ≥3:1 contrast ratio on all interactive elements (buttons, links, form controls, modals) (UXR-203)
- Risk levels (Low/Medium/High) and AI confidence indicators communicated with BOTH color AND text label/icon — color-blind simulation passes (UXR-205)
- Responsive layout at three breakpoints: Mobile 320px+, Tablet 768px+, Desktop 1024px+; no horizontal scroll at any breakpoint; touch targets ≥44×44px mobile (UXR-301)
- Patient booking, intake, and document upload flows fully functional end-to-end on 320px viewport (UXR-303)
- Design token enforcement: zero hard-coded hex values or pixel overrides outside the token system across all screens (UXR-401)
- Loading skeleton or spinner within 200ms of any API request initiation — no blank content flash (UXR-501)
- Inline form field validation errors displayed beneath the relevant field with descriptive message; form blocked from submit while invalid fields exist (UXR-601)
- Booking conflict error: non-blocking message shown, slot calendar reloads with updated availability, patient name and insurance fields preserved (UXR-602)

**Dependent EPICs**:
- EP-TECH - Foundational - Requires React SPA framework and design token system

---

## Backlog Refinement Required

The following requirements are tagged `[UNCLEAR]` in source documents and have been **excluded from all epics** pending stakeholder clarification. These must be resolved before sprint planning for the affected features.

| Requirement ID | Source | Issue | Clarification Needed |
|---|---|---|---|
| FR-023 [UNCLEAR] (duplicate ID) | spec.md | Duplicate ID — conflicts with FR-023 (no-show risk flag). Requirement text: "System MUST define patient identity matching and merge rules when multiple uploaded documents belong to similarly named individuals." | Is fuzzy matching acceptable or must exact-match-only be used for PHI safety? Who owns the merge decision — Staff or system? |
| FR-024 [UNCLEAR] (duplicate ID) | spec.md | Duplicate ID — conflicts with FR-024 (reminder timing). Requirement text: "System MUST define fallback behavior and service-level expectations when third-party reminder/calendar APIs are unavailable." | What is the acceptable retry queue persistence duration? When should Staff be alerted vs. silent retry? |
| DR-015 [UNCLEAR] | design.md | "System MUST define deterministic patient identity matching rules for deduplication when multiple uploaded documents contain similar but not identical patient name/DOB combinations — clarification required on whether fuzzy matching or exact-match-only is acceptable." | Define: exact-match-only, probabilistic threshold, or fuzzy match with Staff confirmation workflow? |
| TR-016 [UNCLEAR] | design.md | "System MUST define the retry policy and queue persistence strategy for the Hangfire document processing queue when the Python NLP sidecar is unavailable — clarification required on whether documents should remain in queue indefinitely or expire after a defined period." | Define: max queue age, expiry behavior (fail / manual review flag), and Staff alerting threshold. |

**Actions Required Before Implementation**:
1. Product Owner to clarify identity matching strategy (FR-023 UNCLEAR, DR-015)
2. Product Owner to define API fallback SLAs and queue policy (FR-024 UNCLEAR, TR-016)
3. Assign permanent unique IDs to the duplicate-numbered UNCLEAR items upon resolution
4. Add resolved requirements to the appropriate epics (EP-006 for identity matching; EP-004 for API fallback; EP-006/EP-010 for queue policy)

---

## Dependency Validation Report

```
Dependency Validation Report: create-epics
-------------------------------------------------
Source: EP-DATA-I
Target: EP-TECH
Result: [VALID] - Foundational dependency (EP-DATA is decomposed green-field epic)

Source: EP-DATA-II
Target: EP-DATA-I
Result: [VALID] - Decomposed part dependency (EP-DATA-II → EP-DATA-I, sequential)

Source: EP-001
Target: EP-TECH, EP-DATA-I, EP-DATA-II
Result: [VALID] - Foundational dependencies (auth requires User entity + PHI encryption)

Source: EP-002
Target: EP-TECH, EP-DATA-I
Result: [VALID] - Foundational dependencies (booking requires Appointment + Slot entities)

Source: EP-003
Target: EP-TECH, EP-DATA-I
Result: [VALID] - Foundational dependencies (swap requires Appointment + Slot + RowVersion)

Source: EP-004
Target: EP-TECH, EP-DATA-II
Result: [VALID] - Foundational dependencies (notifications require NotificationLog entity)

Source: EP-005
Target: EP-TECH, EP-DATA-I
Result: [VALID] - Foundational dependencies (intake requires IntakeRecord entity)

Source: EP-006
Target: EP-TECH, EP-DATA-I
Result: [VALID] - Foundational dependencies (document upload requires ClinicalDocument entity)

Source: EP-007
Target: EP-TECH, EP-DATA-I
Result: [VALID] - Foundational dependencies (360 view requires PatientClinicalDataPoint + ClinicalConflict)

Source: EP-008
Target: EP-TECH, EP-DATA-I
Result: [VALID] - Foundational dependencies (code verification requires MedicalCodeSuggestion entity)

Source: EP-009
Target: EP-TECH, EP-DATA-I
Result: [VALID] - Foundational dependencies (walk-in booking requires Appointment + Slot entities)

Source: EP-010
Target: EP-TECH, EP-DATA-II
Result: [VALID] - Foundational dependencies (HIPAA controls require AuditLog + encryption from DATA-II)

Source: EP-011
Target: EP-TECH
Result: [VALID] - Foundational dependency (frontend quality is a SPA concern)

No cross-feature dependencies detected.
-------------------------------------------------
Summary: 13 Valid, 0 Invalid
Parallel Execution: EP-002, EP-003, EP-005, EP-006, EP-007, EP-008, EP-009, EP-011 can execute simultaneously after EP-TECH + EP-DATA-I complete (8 independent epics ≥ minimum 3).
```
