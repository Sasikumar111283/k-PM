---
title: "Architecture Design – Unified Patient Access & Clinical Intelligence Platform"
version: "1.0"
date: "2026-05-06"
status: "Draft"
source: ".propel/context/docs/spec.md"
---

# Architecture Design

## Project Overview

The Unified Patient Access & Clinical Intelligence Platform is a standalone healthcare web application serving three user roles — Patient, Staff, and Admin. It combines a patient-centric appointment booking system (real-time slot availability, dynamic preferred slot swap, waitlist, multi-channel reminders, calendar sync, soft insurance pre-check) with a "Trust-First" clinical intelligence engine (AI-powered PDF document extraction, 360-Degree Patient View aggregation, conflict detection, and ICD-10/CPT code suggestion with human-in-the-loop verification). The platform targets healthcare organizations seeking to reduce no-show rates from a 15% baseline and cut clinical prep time from 20+ minutes to ≤2 minutes per patient. All infrastructure operates within free/open-source-friendly hosting environments (Netlify, Vercel, GitHub Codespaces, IIS/Windows Services).

---

## Architecture Goals

- **Goal 1 — HIPAA Compliance by Design**: Every PHI access path is encrypted (AES-256 at rest, TLS 1.2+ in transit) and captured in an immutable, tamper-evident audit log. Compliance is a structural constraint, not a feature toggle.
- **Goal 2 — Trust-First AI**: AI suggestions (intake extraction, ICD-10/CPT codes) are never auto-committed. All AI outputs are presented with source citations and require explicit Staff confirmation before persisting to the patient record.
- **Goal 3 — Graceful Degradation**: Every AI-powered workflow has a deterministic manual fallback. Clinical operations continue uninterrupted if the AI pipeline is unavailable.
- **Goal 4 — Free-Tier Viability**: The full production stack operates on free-tier hosting platforms (Netlify/Vercel static frontend, IIS/Windows Services backend) and exclusively open-source tooling. Paid cloud services are excluded from Phase 1.
- **Goal 5 — Modular Monolith for Future Decomposition**: Bounded contexts (Scheduling, Intake, Clinical Intelligence, User Management) are enforced as modules within a single deployable unit, enabling future service extraction without architectural rework.
- **Goal 6 — Atomic Slot Integrity**: Concurrent appointment operations (booking, swap, cancellation) are protected by database-level optimistic locking to prevent double-booking.
- **Goal 7 — Staff-Exclusive Operational Control**: Check-in, walk-in creation, and queue management are role-gated at the API layer; patient-role tokens cannot invoke these endpoints under any path.

---

## Non-Functional Requirements

### Performance

- NFR-001: System MUST respond to patient-facing booking and profile API requests within 2 seconds at the 95th percentile under normal load.
- NFR-002: System MUST reflect slot availability changes (booking, cancellation, swap) in the patient-facing slot display within 30 seconds of the triggering event, leveraging Redis cache invalidation.
- NFR-003: System MUST execute a preferred slot swap — from detecting slot availability to updating the appointment record and dispatching patient notifications — within 5 minutes of the slot becoming available.
- NFR-004: System MUST complete AI document processing (OCR extraction → NLP field mapping → code suggestion generation) for a single PDF document within 10 minutes of upload.
- NFR-005: System MUST deliver AI conversational intake responses within 3 seconds per exchange to maintain a natural conversational UX.

### Security & Compliance

- NFR-006: System MUST encrypt all PHI in transit using TLS 1.2 or higher and at rest using AES-256 or equivalent encryption, in full compliance with the HIPAA Security Rule (45 CFR §164.312).
- NFR-007: System MUST enforce RBAC at the API layer such that no Patient-role token can invoke Staff- or Admin-restricted endpoints, and no role can be self-escalated without explicit Admin action.
- NFR-008: System MUST enforce a 15-minute automatic session timeout for all authenticated users, invalidating the session token server-side upon expiry, with in-progress form state preserved client-side via session storage.
- NFR-009: System MUST lock a user account after 5 consecutive failed authentication attempts and require Admin or email-based unlock before re-entry.
- NFR-010: System MUST retain immutable audit log records for a minimum of 6 years per HIPAA requirements (45 CFR §164.530(j)), with audit log entries being append-only and non-modifiable by any application role.
- NFR-011: System MUST pass OWASP Top 10 mitigations for SQL injection (parameterized queries), XSS (Content Security Policy headers, output encoding), CSRF (anti-forgery tokens), and broken access control (server-side RBAC enforcement on all endpoints).

### Availability & Reliability

- NFR-012: System MUST achieve 99.9% uptime for the appointment booking and core patient profile access paths, measured over any rolling 30-day window.
- NFR-013: System MUST continue to accept manual intake form submissions, appointment bookings, and staff queue operations without degradation when the AI processing pipeline is unavailable or returns an error.
- NFR-014: System MUST retry failed notification deliveries (SMS and email) up to 3 times with exponential backoff before logging the failure to a dead-letter notification log for Staff visibility.
- NFR-015: System MUST prevent double-booking under concurrent load by using database-level optimistic locking (row version / ETag) on appointment slot records during booking and swap operations.
- NFR-016: System MUST queue uploaded clinical documents for asynchronous background processing and retain documents in the upload queue without data loss even under burst load conditions.
- NFR-017: System MUST fall back to presenting an empty code suggestion panel with a "Manual Coding Required" indicator when the AI medical coding pipeline returns a confidence score below the configured threshold or encounters a processing failure.
- NFR-018: System MUST complete appointment booking confirmation (record creation + PDF email) independently of calendar sync success; calendar sync failures MUST be logged but MUST NOT block the booking flow.

### Scalability

- NFR-019: System MUST support concurrent multi-user appointment booking without slot contention or data corruption, using atomic database transactions and optimistic locking.
- NFR-020: System MUST cache appointment slot availability data in Upstash Redis with a maximum staleness of 30 seconds to reduce primary database load during peak booking periods.

### Maintainability

- NFR-021: System MUST support zero-downtime database schema changes through versioned, forward-compatible migration scripts (EF Core Migrations) that can be applied without taking the application offline.
- NFR-022: System MUST emit structured JSON application logs to stdout for all API requests, background job executions, AI pipeline events, and error conditions, enabling log aggregation and search without agent installation.

---

## Data Requirements

- DR-001: System MUST store User entities with fields: `UserId` (UUID PK), `Email` (unique, encrypted), `PasswordHash`, `Role` (Patient/Staff/Admin discriminator), `IsActive`, `CreatedAt`, `LastLoginAt`, and demographic fields (name, phone, DOB) stored with column-level encryption for PHI fields.
- DR-002: System MUST store Appointment entities with: `AppointmentId` (UUID PK), `PatientId` (FK → User), `SlotId` (FK → AppointmentSlot), `PreferredSlotId` (nullable FK → AppointmentSlot), `AppointmentType`, `Status` (Draft/Confirmed/Arrived/Completed/Cancelled — state machine enforced at application layer), `NoShowRiskScore`, `NoShowRiskLevel` (Low/Medium/High), `InsurancePreCheckResult`, `CreatedAt`, `RowVersion` (optimistic lock).
- DR-003: System MUST store AppointmentSlot entities with: `SlotId` (UUID PK), `StartDateTime`, `EndDateTime`, `Status` (Available/Booked/Reserved), `RowVersion` (optimistic lock), indexed on `(StartDateTime, Status)` for availability queries.
- DR-004: System MUST store IntakeRecord entities with: `IntakeId` (UUID PK), `AppointmentId` (FK), `Source` (AI/Manual), `Vitals` (JSONB), `MedicalHistory` (JSONB), `Medications` (JSONB), `Allergies` (JSONB), `IsConfirmedByPatient` (bool), `SubmittedAt`, `LastEditedAt`.
- DR-005: System MUST store ClinicalDocument entities with: `DocumentId` (UUID PK), `PatientId` (FK), `FileName`, `FileSizeBytes`, `StoragePath` (encrypted), `UploadedBy` (FK → User), `UploadedAt`, `ProcessingStatus` (Queued/Processing/Completed/Failed), `ProcessingCompletedAt`.
- DR-006: System MUST store PatientClinicalDataPoint entities forming the 360-Degree View: `DataPointId` (UUID PK), `PatientId` (FK), `Category` (Vital/Medication/Diagnosis/Allergy), `FieldName`, `FieldValue` (encrypted), `SourceDocumentId` (FK), `ExtractedAt`, `IsDuplicate` (bool), `MergedIntoDataPointId` (nullable FK for dedup chain).
- DR-007: System MUST store ClinicalConflict entities: `ConflictId` (UUID PK), `PatientId` (FK), `ConflictType` (MedicationInteraction/DiagnosisContradiction), `Severity` (Critical/High), `DataPointId_A` (FK), `DataPointId_B` (FK), `DetectedAt`, `IsAcknowledged` (bool), `AcknowledgedBy` (nullable FK).
- DR-008: System MUST store MedicalCodeSuggestion entities: `SuggestionId` (UUID PK), `PatientId` (FK), `CodeType` (ICD10/CPT), `CodeValue`, `CodeDescription`, `ConfidenceScore` (decimal 0–1), `SourceDocumentId` (FK), `ExtractedTextSnippet`, `StaffAction` (Pending/Accepted/Rejected/Substituted), `StaffSubstituteCode` (nullable), `ReviewedBy` (nullable FK), `ReviewedAt` (nullable).
- DR-009: System MUST store AuditLog entities in an append-only table: `AuditId` (UUID PK), `ActorUserId`, `ActorRole`, `Action` (VIEW/CREATE/UPDATE/DELETE/LOGIN/LOGOUT/SWAP/CHECKIN), `EntityType`, `EntityId`, `Timestamp`, `SourceIPAddress`, `AdditionalContext` (JSONB). This table MUST have no UPDATE or DELETE permissions granted to any application database user.
- DR-010: System MUST store InsuranceRecord entities (internal dummy set): `InsuranceRecordId` (UUID PK), `ProviderName`, `MemberId`, `IsActive`.
- DR-011: System MUST store NotificationLog entities: `NotificationId` (UUID PK), `AppointmentId` (FK), `Channel` (SMS/Email), `RecipientContact`, `MessageType` (Confirmation/Reminder/SwapAlert/Waitlist), `Status` (Pending/Sent/Failed), `AttemptCount`, `LastAttemptAt`.
- DR-012: System MUST enforce column-level encryption on all PHI fields (email, name, phone, DOB, clinical data values, storage paths) using application-layer encryption (e.g., .NET Data Protection API) before persisting to PostgreSQL.
- DR-013: System MUST perform a full database backup daily and support point-in-time recovery (WAL archiving for PostgreSQL), with backup retention of 30 days minimum.
- DR-014: System MUST use EF Core versioned migration scripts for all schema changes, with migrations applied in CI/CD pipeline and backward-compatible for at least one prior version to enable zero-downtime deployments.
- DR-015: [UNCLEAR] System MUST define deterministic patient identity matching rules for deduplication when multiple uploaded documents contain similar but not identical patient name/DOB combinations — clarification required on whether fuzzy matching or exact-match-only is acceptable.

### Domain Entities

- **User**: Represents Patient, Staff, and Admin accounts. Role-discriminated. PHI fields encrypted at column level. Source of all actor identities in audit trail.
- **AppointmentSlot**: Calendar time slot with availability state (Available/Booked/Reserved). Protected by optimistic locking (`RowVersion`) to prevent concurrent double-booking.
- **Appointment**: Core booking record linking Patient to a Slot. Carries preferred slot reference, status state machine (Draft→Confirmed→Arrived→Completed/Cancelled), no-show risk score, and insurance pre-check result.
- **WaitlistEntry**: Links a Patient to a desired time window. Triggered when no available slot is found; resolved when a slot opens and matches the window.
- **IntakeRecord**: Pre-appointment health data gathered via AI conversational or manual form. All AI-extracted fields carry a patient-confirmation flag before being persisted as confirmed.
- **ClinicalDocument**: Uploaded PDF with lifecycle tracking (upload → queue → processing → complete/failed). Physical file stored in encrypted storage; metadata in DB.
- **PatientClinicalDataPoint**: Atomic extracted clinical fact (vital reading, diagnosis, medication, allergy) linked to source document. De-duplication is tracked via `IsDuplicate` and `MergedIntoDataPointId` to maintain source traceability.
- **ClinicalConflict**: Surfaced conflict between two data points (e.g., contradictory medications). Acknowledged by Staff with attribution.
- **MedicalCodeSuggestion**: AI-generated ICD-10 or CPT code suggestion with confidence score, source snippet, and Staff accept/reject/substitute workflow state.
- **AuditLog**: Append-only compliance ledger. DB role restricted to INSERT only — no application-layer UPDATE or DELETE permitted.
- **InsuranceRecord**: Static internal dummy dataset used for soft insurance pre-check. No external connectivity.
- **NotificationLog**: Tracks every SMS/email dispatch attempt with retry count and final status for operational observability.
- **ReminderConfiguration**: Per-appointment-type configuration for reminder timing, frequency, and message template, editable by Admin/Staff.

---

## AI Consideration

**Status:** Applicable

The spec.md contains 5 `[AI-CANDIDATE]` tags (FR-035, FR-036, FR-038, FR-039, FR-040) and 3 `[HYBRID]` tags (FR-017, FR-021, FR-041), yielding 8 AI-tagged requirements. AI features score 3–5 on the fit classification matrix. AI architecture sections are required.

---

## AI Requirements

### AI Functional Requirements

- AIR-001: System MUST provide an AI-assisted conversational intake workflow (FR-017) using a locally hosted open-source LLM (via Ollama) for natural language understanding, extracting structured intake fields (symptoms, medications, history, allergies) from patient free-text responses, with all extracted items presented for explicit patient confirmation before saving. Traces to NFR-005, NFR-013.
- AIR-002: System MUST execute a PDF document processing pipeline (FR-035) that applies OCR (Tesseract) to scanned documents, extracts text using Apache Tika, and applies a clinical NLP model (medspaCy / Clinical BERT) to identify and structure patient data fields (vitals, diagnoses, medications, allergies) with field-level confidence scores. Traces to NFR-004.
- AIR-003: System MUST aggregate extracted clinical data points from multiple documents (FR-036) into the 360-Degree Patient View using semantic similarity comparison (pgvector cosine similarity) to detect and flag near-duplicate records across documents, collapsing duplicates while retaining source document references. Traces to DR-006, NFR-016.
- AIR-004: System MUST detect critical clinical conflicts (FR-038) across aggregated data points — specifically drug-drug interactions (checked against an open-source drug interaction database, e.g., RxNorm/OpenFDA) and contradictory diagnoses — and surface detected conflicts as high-priority alerts on the patient 360-Degree View with severity classification (Critical/High). Traces to DR-007, NFR-013.
- AIR-005: System MUST map aggregated patient clinical data to ICD-10 diagnosis codes (FR-039) using a clinical NLP classification model fine-tuned on medical text, presenting each suggested code with a confidence score and the source text snippet that supports the suggestion. Traces to AIR-Q01.
- AIR-006: System MUST map aggregated patient clinical data to CPT procedure codes (FR-040) using the same clinical NLP pipeline as AIR-005, with per-code confidence scores and source text citations. Traces to AIR-Q01.
- AIR-007: System MUST fall back to a manual entry mode (FR-017, FR-041) for any AI workflow component that returns a confidence score below the configured threshold (default: 0.70) or encounters a pipeline exception, ensuring clinical operations are never blocked by AI unavailability. Traces to NFR-013, NFR-017.

### AI Quality Requirements

- AIR-Q01: System MUST achieve and maintain an AI-Human Agreement Rate of ≥98% for ICD-10 and CPT code suggestions accepted without modification by Staff, measured per coding session and reported in aggregate by Admin dashboard.
- AIR-Q02: System MUST complete the full AI document processing pipeline (OCR → NLP → code suggestions) for a single PDF document within 10 minutes at the 95th percentile, measured from document upload to suggestion availability. Traces to NFR-004.
- AIR-Q03: System MUST validate all AI pipeline outputs against the defined clinical data model schema before persisting; any output that fails schema validation MUST be discarded and logged with the raw model output for debugging, without raising an unhandled exception.

### AI Safety Requirements

- AIR-S01: System MUST process all AI inference (LLM conversational intake, NLP extraction, code classification) entirely on-premise using locally hosted models (Ollama / local Python NLP service) without transmitting any PHI or patient data to external third-party model APIs. Traces to NFR-006, NFR-011.
- AIR-S02: System MUST implement the Trust-First presentation model for all AI suggestions: every suggested code, extracted clinical fact, or intake inference MUST be displayed with its source document reference and extracted text snippet before Staff or Patient can accept it; no AI output is auto-committed to the patient record. Traces to FR-041.
- AIR-S03: System MUST log all AI inference events (model invoked, input token count, output schema validation result, field mappings produced, confidence scores) in the immutable audit trail with a minimum retention of 6 years, with PHI fields redacted from the logged prompt representation. Traces to NFR-010, DR-009.

### AI Operational Requirements

- AIR-O01: System MUST enforce a token budget of ≤4,096 tokens per AI inference request to the local LLM, truncating or chunking input documents as needed, to maintain performance within free-tier resource constraints.
- AIR-O02: System MUST implement a circuit breaker pattern on the AI processing pipeline: if the pipeline fails 3 consecutive times within a 5-minute window, the circuit opens, queued documents are paused, and Staff is alerted via dashboard notification; manual coding mode is activated automatically.
- AIR-O03: System MUST pin the active model version for both the LLM and NLP classifiers; model version changes MUST be deployed via the standard CI/CD pipeline with a rollback capability within 24 hours if AI-Human Agreement Rate drops below 95% post-deployment.

### AI Architecture Pattern

**Selected Pattern:** Hybrid (NLP Pipeline + Local LLM)

| Use Case | Pattern | Rationale |
|----------|---------|-----------|
| PDF Data Extraction (AIR-002) | NLP Pipeline | Deterministic field extraction from structured medical text; medspaCy excels at NER on clinical text; no generative hallucination risk |
| Semantic Deduplication (AIR-003) | Vector Similarity (pgvector) | Embedding-based cosine similarity for near-duplicate detection across multi-document clinical data points |
| Drug Interaction Conflict Detection (AIR-004) | Rule + Lookup (OpenFDA) | Drug-drug interaction checking is rule-based against a known database; AI adds little value over deterministic lookup |
| ICD-10/CPT Classification (AIR-005, AIR-006) | NLP Classifier | Fine-tuned clinical NLP classifier (Clinical BERT / medspaCy) for code suggestion; confidence thresholds control when manual override is required |
| Conversational Intake (AIR-001) | Local LLM (Ollama) | NLU over patient free-text; local model ensures PHI never leaves the deployment boundary (AIR-S01) |

**RAG excluded:** No Q&A-over-documents use case in Phase 1 — extraction is structured field mapping, not open-ended retrieval. **Fine-tuning excluded:** Phase 1 uses pre-trained clinical models; fine-tuning deferred to post-Phase 1 when sufficient feedback data is available.

---

## Architecture and Design Decisions

- **Decision 1 — Modular Monolith over Microservices**: Free-tier hosting constraints (single IIS/Windows Services deployment) make distributed services impractical in Phase 1. The application is structured as bounded modules (Scheduling, ClinicalIntelligence, UserManagement, Notifications) with enforced internal API boundaries that allow future service extraction without code redesign.
- **Decision 2 — PostgreSQL + pgvector over SQL Server**: PostgreSQL (free, open-source) + pgvector extension supports both relational PHI storage (DR-001 to DR-014) and embedding-based semantic similarity (AIR-003) in a single database engine, eliminating a separate vector store dependency. SQL Server is excluded due to licensing cost at scale.
- **Decision 3 — Local LLM via Ollama over Hosted API (OpenAI/Anthropic)**: AIR-S01 mandates that no PHI reaches external APIs. Ollama enables on-premise inference with open-source models (Llama 3.1 8B / Mistral 7B). Hosted APIs are excluded for Phase 1 regardless of cost.
- **Decision 4 — .NET 8 ASP.NET Core over Java**: Windows Services / IIS native deployment (TR-015) and the ecosystem's strong EF Core ORM, Data Protection API (column-level encryption), Hangfire (background jobs), and QuestPDF align with the stack constraints. Java Spring Boot is a valid alternative but adds cross-platform hosting complexity for IIS.
- **Decision 5 — Hangfire over Native .NET BackgroundService for Job Processing**: Preferred slot swap detection, reminder dispatch, and document processing queue require durable, retry-capable background jobs with a management dashboard. Hangfire (free community edition) provides persistence on PostgreSQL and a built-in UI without additional infrastructure.
- **Decision 6 — Optimistic Locking for Slot Concurrency**: Pessimistic locking would serialize all booking requests; optimistic locking (EF Core `[Timestamp]` / `RowVersion`) enables high-throughput concurrent booking with conflict detection at commit time, satisfying NFR-015 without serialization bottlenecks.
- **Decision 7 — Append-Only Audit Log Table with Restricted DB Role**: The AuditLog table is owned by a dedicated PostgreSQL role with INSERT-only grants. The application's runtime DB user has no UPDATE or DELETE access on this table, enforcing immutability at the infrastructure layer (NFR-010, DR-009).
- **Decision 8 — React (Single-Page App) over Angular**: Both are valid per spec constraints. React is selected for its lighter bundle footprint (relevant for Netlify/Vercel free-tier bandwidth limits), larger community component ecosystem, and better alignment with free-tier SPA deployment patterns. Angular is documented as an alternative.
- **Decision 9 — Python Sidecar Service for NLP Pipeline**: medspaCy, spaCy, and Tesseract have no native .NET bindings. A lightweight Python sidecar (FastAPI) exposes NLP processing as an internal HTTP API consumed by the .NET backend. This isolates Python dependency management from the .NET runtime.

---

## Technology Stack

| Layer | Technology | Version | Justification |
|-------|------------|---------|---------------|
| Frontend | React (SPA) | 18.x | NFR-001, NFR-012; lightweight SPA deployable to Netlify/Vercel free tier; component ecosystem for scheduling UI |
| Mobile | N/A | — | Out of scope — no patient self-check-in; web-only |
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS | TR-002; IIS/Windows Services native deployment; EF Core, Data Protection API, Hangfire ecosystem |
| Database | PostgreSQL + pgvector extension | PostgreSQL 16 | DR-001–DR-014, AIR-003; free/open-source; pgvector enables embedding similarity for dedup; strong ACID guarantees for slot locking |
| AI/ML | Ollama (LLM runtime) + Llama 3.1 8B / Mistral 7B (LLM) + medspaCy + spaCy (NLP) + Tesseract OCR + Apache Tika | Ollama 0.3+, spaCy 3.7+, Tesseract 5.x | AIR-001–AIR-007, AIR-S01; fully local; no external API calls; free/open-source |
| Vector Store | pgvector (PostgreSQL extension) | 0.7+ | AIR-003; embedded in PostgreSQL; no separate vector DB required; cosine similarity for semantic dedup |
| Caching | Upstash Redis | Redis 7.x | NFR-002, NFR-020; slot availability cache with 30s TTL; free tier; eliminates repeated DB slot queries |
| Background Jobs | Hangfire | 1.8+ | TR-010; durable job queue on PostgreSQL; preferred slot swap, reminders, document processing; free Community edition |
| PDF Generation | QuestPDF | 2024.x | TR-013; free/open-source .NET PDF library; appointment confirmation PDF (FR-014) |
| PDF Extraction | Apache Tika + Tesseract OCR | Tika 2.x, Tesseract 5.x | TR-005, AIR-002; free/open-source; Tika for text PDFs, Tesseract for scanned images |
| Clinical NLP | medspaCy + spaCy + Clinical BERT | spaCy 3.7, medspaCy 1.x | TR-006, AIR-002, AIR-005, AIR-006; medical NER, ICD-10/CPT classification; pre-trained on clinical text |
| NLP Sidecar | FastAPI (Python) | FastAPI 0.111+ | Hosts NLP pipeline as internal HTTP API; separates Python runtime from .NET backend |
| Email | MailKit (SMTP) | 4.x | TR-011; free .NET SMTP client; reminder and confirmation emails (FR-014, FR-024) |
| SMS | Twilio free tier / TextBelt | Latest | TR-011; free-tier SMS for reminders and swap alerts; fallback to email-only if quota exceeded |
| Calendar | Google Calendar API + Microsoft Graph API | v3 / v1.0 | TR-012; free-tier calendar sync (FR-026); OAuth 2.0 authorization per user |
| Authentication | ASP.NET Core Identity + JWT | .NET 8 | TR-008; stateless JWT with refresh token rotation; RBAC via claims; 15-min expiry (NFR-008) |
| ORM / Migrations | Entity Framework Core + Migrations | EF Core 8 | TR-014, DR-014; versioned schema migrations; optimistic locking via `RowVersion`; PostgreSQL provider |
| Drug Interaction | OpenFDA API / RxNorm (open datasets) | Current | AIR-004; free public datasets for drug-drug interaction lookup; no PHI transmitted (batch lookup by drug name) |
| Testing | xUnit (.NET) + pytest (Python) + Playwright (E2E) | xUnit 2.x, pytest 8.x | NFR-019; unit, integration, and E2E test coverage across .NET and Python sidecar |
| Infrastructure | IIS (Windows Server) + Windows Services | IIS 10 | TR-015; native deployment target; no container runtime required for free-tier hosting |
| Deployment (SPA) | Netlify / Vercel | Current | NFR-012; free-tier static SPA hosting with CDN; automatic deployment from Git |
| Security | .NET Data Protection API (column encryption) + CORS middleware + Rate limiting middleware | .NET 8 | NFR-006, NFR-011; AES-256 column encryption; CORS origin allowlist; API rate limiting |
| Monitoring | Serilog (structured JSON logging) → file / Seq (free single-user) | Serilog 3.x, Seq (free) | NFR-022; structured log emission; Seq provides searchable log UI without paid APM |
| Documentation | Swagger / OpenAPI (Swashbuckle) | Swashbuckle 6.x | Developer API documentation; auto-generated from controller attributes |

### Alternative Technology Options

- **Angular (frontend alternative)**: Angular 17+ (standalone components, signals) is an equally valid spec-compliant choice. Not selected because React's smaller bundle footprint is better suited for Netlify/Vercel free-tier bandwidth limits. If the team has Angular expertise, this is the recommended alternative.
- **SQL Server (database alternative)**: SQL Server 2022 (Express edition — free, limited) would satisfy the spec constraint, but Express has a 10GB database size cap and lacks WAL-based point-in-time recovery. PostgreSQL is preferred for production scalability on free tooling.
- **Java Spring Boot (backend alternative)**: Spring Boot 3.x with Spring Security, Spring Data JPA, and Spring Batch is a valid alternative to .NET 8. Not selected because IIS/Windows Services native deployment is simpler with ASP.NET Core; however, if the team has Java expertise, Spring Boot is fully viable.
- **Kafka / RabbitMQ (messaging alternative)**: For document processing queue and slot swap events, a message broker would provide stronger durability guarantees. Excluded because free-tier hosting cannot run a standalone broker; Hangfire on PostgreSQL provides sufficient durability for Phase 1 volumes.

### AI Component Stack

| Component | Technology | Purpose |
|-----------|------------|---------|
| LLM Runtime | Ollama 0.3+ | On-premise LLM inference server; serves Llama 3.1 8B for conversational intake |
| Language Model | Llama 3.1 8B / Mistral 7B (Instruct) | NLU for patient conversational intake (AIR-001); 4,096 token budget (AIR-O01) |
| Clinical NLP | medspaCy 1.x + spaCy 3.7 | Named entity recognition for clinical text; pre-trained en_core_sci_lg model |
| ICD-10/CPT Classifier | Clinical BERT (HuggingFace) fine-tuned | Medical code classification (AIR-005, AIR-006) |
| OCR | Tesseract 5.x | Scanned PDF text extraction (AIR-002 fallback) |
| Document Parser | Apache Tika 2.x | Text-based PDF extraction (AIR-002 primary) |
| Vector Store | pgvector (PostgreSQL extension) | Embedding storage and cosine similarity for semantic deduplication (AIR-003) |
| Drug Interaction DB | OpenFDA / RxNorm open dataset | Deterministic drug-drug interaction lookup (AIR-004) |
| NLP Sidecar API | FastAPI (Python 3.11) | Internal HTTP gateway exposing NLP pipeline to .NET backend |
| Guardrails | Custom schema validator (.NET) | Validates AI output against clinical data model; discards non-conforming outputs (AIR-Q03) |

### Technology Decision Matrix

| Metric (from NFR/DR/AIR) | PostgreSQL + pgvector | SQL Server Express |
|--------------------------|----------------------|--------------------|
| Free/open-source (Hosting constraint) | ✅ Fully open-source | ⚠️ Express free but limited |
| AI vector similarity (AIR-003) | ✅ pgvector native | ❌ No vector extension |
| ACID guarantees for slot locking (NFR-015) | ✅ Full ACID | ✅ Full ACID |
| Point-in-time recovery (DR-013) | ✅ WAL archiving | ⚠️ Express lacks log shipping |
| Database size limit | ✅ Unlimited | ⚠️ 10GB Express cap |
| **Winner** | **PostgreSQL** | — |

| Metric | Local LLM (Ollama) | Hosted API (OpenAI) |
|--------|-------------------|---------------------|
| PHI data safety (AIR-S01) | ✅ On-premise, no data egress | ❌ PHI would leave deployment |
| Cost (Free-tier constraint) | ✅ Free | ❌ Per-token cost |
| Latency (NFR-005) | ⚠️ 2–4s on CPU; GPU improves | ✅ ~1s API response |
| Model quality | ⚠️ Smaller open models | ✅ State-of-the-art |
| HIPAA compliance | ✅ No BAA required | ⚠️ BAA required; paid service |
| **Winner** | **Ollama (Local LLM)** | — |

---

## Technical Requirements

- TR-001: System MUST use React 18.x as the single-page application frontend, deployed as a static build to Netlify or Vercel free-tier hosting, justified by NFR-001 (response performance via CDN) and the free hosting infrastructure constraint.
- TR-002: System MUST use ASP.NET Core (.NET 8 LTS) as the backend API framework, deployed as a Windows Service or IIS-hosted application, justified by TR-015 (native Windows deployment), NFR-006 (Data Protection API encryption), and NFR-010 (EF Core append-only audit enforcement).
- TR-003: System MUST use PostgreSQL 16 with the pgvector extension (0.7+) as the primary data store, justified by DR-001–DR-014 (relational PHI storage), AIR-003 (vector similarity for semantic deduplication), and the free/open-source infrastructure constraint.
- TR-004: System MUST use Upstash Redis for appointment slot availability caching with a maximum TTL of 30 seconds, justified by NFR-002 and NFR-020 (slot availability performance without repeated DB queries).
- TR-005: System MUST use Apache Tika 2.x for text-extractable PDF parsing and Tesseract OCR 5.x for scanned/image-based PDFs in the AI document processing pipeline, justified by AIR-002 and the free/open-source tooling constraint.
- TR-006: System MUST use a Python 3.11 FastAPI sidecar service hosting medspaCy 1.x, spaCy 3.7 (en_core_sci_lg model), and a Clinical BERT classifier for clinical NLP entity recognition and ICD-10/CPT code classification, justified by AIR-002, AIR-005, AIR-006, and the absence of native .NET clinical NLP libraries.
- TR-007: System MUST use Ollama 0.3+ as the on-premise LLM inference runtime with Llama 3.1 8B or Mistral 7B Instruct as the conversational intake model, justified by AIR-001, AIR-S01 (no PHI data egress), and the free/open-source constraint.
- TR-008: System MUST implement authentication using ASP.NET Core Identity with JWT bearer tokens (15-minute expiry) and refresh token rotation, with RBAC enforced via JWT claims validated on every API request, justified by NFR-007, NFR-008, NFR-009.
- TR-009: System MUST expose all backend functionality via versioned RESTful HTTP APIs (`/api/v1/`) with OpenAPI documentation (Swashbuckle), enforcing Content Security Policy, CORS origin allowlist, and anti-CSRF headers, justified by NFR-011.
- TR-010: System MUST use Hangfire (Community edition, PostgreSQL-backed) for all durable background job processing — preferred slot swap detection (NFR-003), reminder dispatch (FR-024), and clinical document processing queue (NFR-016) — justified by the need for retry-capable, persistent job execution without a separate message broker.
- TR-011: System MUST use MailKit for SMTP-based email delivery (appointment confirmations, reminders, slot swap alerts) and a free-tier SMS provider (Twilio free tier or TextBelt) for SMS reminders, with delivery retry logic (3 attempts, exponential backoff) justified by NFR-014.
- TR-012: System MUST integrate with Google Calendar API v3 and Microsoft Graph API v1.0 using per-user OAuth 2.0 authorization for calendar event creation and update, with calendar sync failures handled as non-blocking logged events, justified by FR-026 and NFR-018.
- TR-013: System MUST use QuestPDF (free/open-source .NET library) for generating appointment confirmation PDFs delivered via email, justified by FR-014 and the free tooling constraint.
- TR-014: System MUST apply all database schema changes through EF Core versioned migration scripts, with each migration being forward-compatible to support zero-downtime deployment, justified by NFR-021 and DR-014.
- TR-015: System MUST support native deployment to IIS 10 (Windows Server) and as a Windows Service, without requiring Docker, Kubernetes, or any container runtime in Phase 1, justified by the free hosting constraint and the spec's explicit IIS/Windows Services infrastructure requirement.
- TR-016: [UNCLEAR] System MUST define the retry policy and queue persistence strategy for the Hangfire document processing queue when the Python NLP sidecar is unavailable — clarification required on whether documents should remain in queue indefinitely or expire after a defined period.

---

## Technical Constraints & Assumptions

- **Constraint 1 — No Paid Cloud Infrastructure**: The entire system MUST run within free-tier hosting platforms (Netlify/Vercel for SPA, IIS/Windows Services for backend). AWS, Azure, GCP, and any paid managed services are excluded from Phase 1. All AI inference, job processing, and storage are self-hosted.
- **Constraint 2 — No External AI API Calls with PHI**: AIR-S01 prohibits transmitting patient health information to any external model API. All LLM inference runs on-premise via Ollama. This constrains model quality to what is achievable with ≤8B parameter open-source models.
- **Constraint 3 — IIS/Windows Services Target**: The .NET backend must deploy to IIS or Windows Services without containerization. This precludes Linux-only tooling and requires Windows-compatible native libraries for OCR and NLP if not isolated to the Python sidecar.
- **Constraint 4 — Free-Tier Resource Limits**: Upstash Redis, Netlify/Vercel, and Hangfire on PostgreSQL all have free-tier throughput caps. The architecture is designed for healthcare organization-scale (hundreds to low thousands of monthly appointments), not enterprise at-scale deployment. Architecture must be re-evaluated before scaling beyond free-tier thresholds.
- **Constraint 5 — No Provider-Facing Features**: No provider login, scheduling template management, or provider-side clinical views are in scope for Phase 1. The data model must not assume provider entities exist but must be extensible to add them post-Phase 1.
- **Assumption 1 — Google and Microsoft Calendar API Free Quotas Are Sufficient**: Calendar sync volume (one event per appointment booking) is expected to remain within Google Calendar API (1,000,000 requests/day free) and Microsoft Graph API free quotas for Phase 1 user volumes.
- **Assumption 2 — Local LLM Hardware**: The deployment environment has sufficient CPU RAM (≥16GB) to run Ollama with Llama 3.1 8B in CPU-only mode. GPU acceleration is optional but improves conversational intake latency (AIR-001 target: ≤3s per exchange; CPU-only may approach the limit).
- **Assumption 3 — SMS Free Tier Quotas Are Acceptable**: Twilio free tier (limited monthly messages) or TextBelt (1 free SMS/day/IP) may be insufficient for high-volume reminder dispatch. The architecture must support swapping the SMS provider with zero code changes (adapter pattern) when quotas are exceeded.
- **Assumption 4 — OpenFDA/RxNorm Data Is Batch-Loaded**: Drug-drug interaction checking (AIR-004) uses a locally cached copy of OpenFDA/RxNorm data rather than real-time API calls. The dataset is loaded on application startup and refreshed on a configurable schedule. This avoids external API dependency during clinical data processing.

---

## Development Workflow

1. **Schema-First**: Define and migrate all domain entities (DR-001–DR-015) with EF Core before building any feature. Establish the append-only AuditLog table and restricted DB role on day one.
2. **Auth & RBAC Foundation**: Implement ASP.NET Core Identity, JWT generation, RBAC claim enforcement, and the 15-minute session timeout middleware before any feature endpoint goes live (NFR-007, NFR-008, NFR-009).
3. **Core Booking Engine**: Implement the appointment booking flow — slot availability (Redis-cached), booking with optimistic locking, preferred slot preference storage, waitlist, cancellation, and the Hangfire-backed slot swap job (NFR-015, NFR-003).
4. **Notifications & Calendar Sync**: Implement MailKit SMTP email, SMS adapter, PDF generation (QuestPDF), Google Calendar, and Microsoft Graph API integrations. All integrations wrapped in retry logic and non-blocking for booking confirmation (NFR-014, NFR-018).
5. **Patient Intake**: Implement manual intake form first (FR-018); then layer the AI conversational intake (AIR-001) using the Ollama sidecar with a feature flag to enable/disable independently of the manual path.
6. **Python NLP Sidecar**: Build and test the FastAPI NLP sidecar independently (Tesseract → Tika → spaCy/medspaCy → classifier → pgvector embedding). Integration with .NET backend via internal HTTP API after sidecar is validated.
7. **Clinical Intelligence Engine**: Implement document upload, processing queue (Hangfire), 360-View aggregation, conflict detection, and ICD-10/CPT suggestion pipeline backed by the NLP sidecar (AIR-001–AIR-007).
8. **Trust-First Verification UI**: Implement the Staff code review panel showing AI suggestions with source citations, accept/reject/substitute workflow, and AI-Human Agreement Rate tracking.
9. **Audit & Compliance Hardening**: Validate audit log coverage for all PHI access paths, verify encryption on all PHI columns, run OWASP Top 10 checklist, and confirm HIPAA control mapping before any go-live activity.
10. **End-to-End Testing**: Execute Playwright E2E tests covering all critical UC-XXX flows, load test slot availability and booking under concurrency (NFR-015), and validate AI pipeline fallback behavior (NFR-013, NFR-017) before production deployment.
