# Architecture Design

## Project Overview

A unified patient access and clinical intelligence platform serving healthcare clinics. Combines appointment booking, waitlist management, preferred-slot swap automation, multi-channel reminders, flexible AI-assisted and manual patient intake, insurance pre-check, clinical document upload and extraction, 360-degree patient profile consolidation, clinical conflict detection, and AI-assisted ICD-10/CPT coding with human-in-the-loop validation. Phase 1 targets Patient, Staff, and Admin roles with free/open-source-friendly deployment under HIPAA-aligned controls.

---

## Architecture Goals

- **Architecture Goal 1**: Enforce HIPAA-aligned security and privacy at every layer — PHI encryption, immutable audit logs, strict RBAC, and session management are non-negotiable across all components.
- **Architecture Goal 2**: Deliver deterministic, transactionally safe scheduling — slot reservation, waitlist promotion, and swap automation must be free of race conditions and double-bookings.
- **Architecture Goal 3**: Build a trustworthy AI pipeline — document extraction and coding suggestions are AI-assisted but human-verified; confidence thresholds, evidence links, and fallbacks enforce clinical safety.
- **Architecture Goal 4**: Maintain platform extensibility — domain entities and API contracts are designed to support future payment gateway, provider-facing features, and deeper EHR integrations without structural rework.
- **Architecture Goal 5**: Constrain infrastructure cost to zero in Phase 1 — all technology choices prioritize free/open-source tiers and self-hostable tooling.

---

## Non-Functional Requirements

- **NFR-001**: System MUST respond to booking search, slot reservation, and profile read operations within 2 seconds at P95 under normal load.
- **NFR-002**: System MUST achieve 99.9% monthly uptime for the appointment booking and core patient profile access paths.
- **NFR-003**: System MUST encrypt all PHI data at rest using AES-256 and in transit using TLS 1.2 or higher in all HIPAA-relevant deployment environments.
- **NFR-004**: System MUST generate immutable, append-only audit log entries for every PHI access, booking state change, intake submission, document processing event, and coding approval within 1 second of the triggering action.
- **NFR-005**: System MUST enforce role-based access control (RBAC) such that Patient, Staff, and Admin roles have mutually exclusive permission sets with no privilege escalation path.
- **NFR-006**: System MUST terminate authenticated user sessions after 15 consecutive minutes of inactivity and require re-authentication.
- **NFR-007**: System MUST achieve >= 98% agreement between AI-extracted clinical data points and human-verified ground truth across the evaluation dataset.
- **NFR-008**: System MUST handle concurrent slot booking requests for the same slot using optimistic concurrency control to prevent double-bookings.
- **NFR-009**: System MUST retry failed reminder deliveries up to 3 times per channel and automatically fall back to email when SMS delivery fails, with all outcomes logged.
- **NFR-010**: System MUST expose all backend API endpoints through a machine-readable OpenAPI 3.1 specification, kept synchronized with implementation.
- **NFR-011**: System MUST complete AI-driven clinical document extraction for documents up to 50 pages within 30 seconds, processing asynchronously with status callbacks.
- **NFR-012**: System MUST retain audit logs for a minimum of 7 years to satisfy HIPAA record-keeping requirements.
- **NFR-013**: System MUST perform insurance pre-check validation in-memory against the configured dummy dataset and return results within 500ms.
- **NFR-014**: [UNCLEAR] System MUST define specific concurrent user targets for the waitlist and same-day queue to size database connection pools and background job workers accurately.

---

## Data Requirements

- **DR-001**: System MUST persist User, Patient, Staff, and Admin entities with unique identifiers, role claims, and immutable creation timestamps; Patient entities MUST include a separate PHI-scoped sub-record for PII isolation.
- **DR-002**: System MUST store appointment Slots with version-stamped rows and enforce optimistic locking via concurrency tokens to prevent concurrent double-booking.
- **DR-003**: System MUST store clinical documents as binary-compatible references with associated extraction status, confidence score, source file metadata, and a link to the extracted structured data record.
- **DR-004**: System MUST persist audit logs in an append-only table with no UPDATE or DELETE privileges granted to the application service account; log rows MUST include user ID, action type, resource type, resource ID, timestamp, and client IP.
- **DR-005**: System MUST store PHI-scoped columns (names, dates of birth, addresses, insurance identifiers, clinical data) using column-level encryption or encrypted at-rest tablespace configurations.
- **DR-006**: System MUST perform automated daily full database backups with point-in-time recovery (PITR) capability to a minimum restore granularity of 5 minutes.
- **DR-007**: System MUST manage all schema changes through versioned, idempotent migration scripts executed via a migration tool (e.g., Flyway or EF Core Migrations) with zero-downtime strategies for additive changes.
- **DR-008**: System MUST store vector embeddings for clinical document chunks within the same PostgreSQL instance using the pgvector extension to avoid cross-system PHI transfer.
- **DR-009**: [UNCLEAR] System MUST define deterministic patient identity matching rules (e.g., exact match on DOB + last name + insurance ID) and a manual reconciliation queue for ambiguous cases where automated merge is not safe.

### Domain Entities

- **User**: `id`, `email` (unique), `passwordHash`, `role` (Patient | Staff | Admin), `isActive`, `createdAt`, `lastLoginAt`. Central identity record; role determines permission scope.
- **PatientProfile**: `id`, `userId` (FK), `dateOfBirth`, `gender`, `preferredLanguage`, `insuranceId`, `insuranceName`, `emergencyContact`. PHI-bearing record linked 1:1 to User.
- **Provider**: `id`, `name`, `specialization`, `locationId`. Read-only reference for scheduling; provider-facing login is out of scope for Phase 1.
- **Location**: `id`, `name`, `address`, `timezone`. Clinic location reference used to scope schedule templates and slot searches.
- **ScheduleTemplate**: `id`, `providerId`, `locationId`, `dayOfWeek`, `startTime`, `endTime`, `slotDurationMinutes`, `capacity`. Defines the recurring availability grid from which Slots are materialized.
- **Slot**: `id`, `scheduleTemplateId`, `startDateTime`, `endDateTime`, `status` (Available | Booked | Blocked | Released), `rowVersion`. The atomic unit of booking; `rowVersion` enables optimistic concurrency.
- **Appointment**: `id`, `patientId`, `providerId`, `slotId`, `status` (Pending | Confirmed | Cancelled | Completed), `preferredSlotId` (nullable), `intakeDataId`, `createdAt`, `updatedAt`.
- **WaitlistEntry**: `id`, `patientId`, `preferredSlotCriteria` (JSONB — provider, location, date range), `fallbackAppointmentId` (nullable), `status` (Active | Fulfilled | Expired), `createdAt`.
- **IntakeData**: `id`, `appointmentId`, `mode` (AI | Manual), `responses` (JSONB), `status` (Draft | Submitted | Confirmed), `submittedAt`.
- **InsuranceRecord**: `id`, `insuranceName`, `policyIdPattern`. Internal dummy dataset for Phase 1 insurance pre-check; populated via seed migration.
- **ClinicalDocument**: `id`, `patientId`, `uploadedByUserId`, `fileName`, `fileSizeBytes`, `mimeType`, `storagePath`, `extractionStatus` (Pending | Processing | Completed | Failed), `uploadedAt`.
- **ExtractedDataPoint**: `id`, `documentId`, `category` (Medication | Diagnosis | Allergy | Lab | Procedure | Demographics), `key`, `value`, `confidence`, `extractionModelVersion`.
- **PatientProfile360**: `id`, `patientId`, `consolidatedData` (JSONB), `lastComputedAt`. Materialized view of all verified data points for a patient.
- **ConflictRecord**: `id`, `patientId`, `conflictType`, `sourceDocumentIds` (array), `description`, `severity` (Low | Medium | High | Critical), `status` (Open | Resolved), `reviewedByUserId`, `resolvedAt`.
- **CodingSuggestion**: `id`, `patientId`, `encounterId`, `icd10Codes` (JSONB array), `cptCodes` (JSONB array), `evidenceLinks` (JSONB), `status` (Proposed | Approved | Rejected), `reviewedByUserId`, `generatedAt`, `resolvedAt`.
- **AuditLog**: `id`, `userId`, `action`, `resourceType`, `resourceId`, `ipAddress`, `userAgent`, `timestamp`, `additionalContext` (JSONB). Append-only; no FK on `userId` to survive user deletion.
- **Notification**: `id`, `appointmentId`, `channel` (Email | SMS), `type` (Confirmation | Reminder | SwapAlert), `status` (Queued | Sent | Failed), `sentAt`, `retryCount`, `lastAttemptAt`.
- **CalendarSync**: `id`, `appointmentId`, `provider` (Google | Outlook), `externalEventId`, `status` (Synced | Failed | OutOfSync), `syncedAt`.

---

## AI Consideration

**Status:** Applicable

The spec.md contains the following upstream AI tags:
- `[AI-CANDIDATE]`: FR-015 (clinical document extraction), FR-018 (ICD-10/CPT code suggestions)
- `[HYBRID]`: FR-004 (conversational intake), FR-016 (360-degree profile consolidation), FR-017 (clinical conflict detection)

**GenAI Fit Assessment:**

| Feature | AI Fit Score (1–5) | Classification | Rationale |
|---|---|---|---|
| AI Conversational Intake (FR-004) | 4 | HIGH-FIT | Structured data collection via natural language is a core NLU use case; function calling constrains output schema |
| Clinical Document Extraction (FR-015) | 5 | HIGH-FIT | Multi-format unstructured-to-structured extraction is canonical RAG territory; high ROI vs hand-coded parsers |
| 360 Profile Consolidation (FR-016) | 3 | HYBRID | Consolidation logic is deterministic (deduplication, merge rules); AI assists evidence linking but rules govern final merge |
| Conflict Detection (FR-017) | 2 | HYBRID | Clinical rule sets (e.g., drug interaction tables) drive detection; AI assists with natural-language conflict description, not detection logic |
| ICD-10/CPT Code Suggestion (FR-018) | 4 | HIGH-FIT | Coding from clinical context is established LLM capability; RAG over ICD/CPT reference data grounds suggestions |

**Decision Gate:** Features scoring ≥ 3 present → PROCEED with AI Requirements and HYBRID architecture.

---

## AI Requirements

### AI Functional Requirements

- **AIR-001**: System MUST ingest uploaded clinical documents (PDF, DOCX, image formats), chunk and embed content into pgvector, and retrieve contextually relevant chunks to extract structured data points (medications, diagnoses, allergies, labs, procedures) using a RAG pipeline.
- **AIR-002**: System MUST generate ICD-10 and CPT code suggestions from the consolidated 360-degree patient context using a RAG pattern over encoded patient data, returning structured code arrays with supporting evidence references.
- **AIR-003**: System MUST support AI-driven conversational intake by accepting freeform patient responses and using Tool Calling to populate structured intake form fields, maintaining session continuity if the patient switches to manual mode.
- **AIR-004**: System MUST provide source-document traceability for every AI-generated data point and coding suggestion, linking each output to the specific document chunk and page from which it was derived.
- **AIR-005**: System MUST fall back to mandatory human review workflow whenever AI output confidence falls below the defined threshold, without blocking the booking flow.

### AI Quality Requirements

- **AIR-Q01**: System MUST maintain document extraction agreement with human-verified ground truth at >= 98% across quarterly evaluation sets; extractions below 85% confidence on individual fields MUST be flagged for mandatory staff review.
- **AIR-Q02**: System MUST achieve ICD-10/CPT suggestion end-to-end latency <= 5 seconds at P95 for standard patient records.
- **AIR-Q03**: System MUST enforce structured output schema validity >= 99% for all AI responses using JSON schema validation before persisting extracted data or coding suggestions.

### AI Safety Requirements

- **AIR-S01**: System MUST pseudonymize PHI (names, DOB, policy IDs) in all prompts before transmission to external model providers using a deterministic token mapping stored server-side; raw PHI MUST NOT leave the application boundary.
- **AIR-S02**: System MUST enforce document-level ACL filtering in the retrieval pipeline so that vector search results are scoped to documents the requesting user is authorized to access before context is assembled.
- **AIR-S03**: System MUST log all AI prompt/response pairs — including pseudonymized prompt, raw response, model version, and patient context token — in the audit log with the same 7-year retention policy as PHI audit events.

### AI Operational Requirements

- **AIR-O01**: System MUST enforce a maximum token budget of 8,000 tokens per document extraction request and 4,000 tokens per coding suggestion request, with requests exceeding the budget split into sequential sub-requests.
- **AIR-O02**: System MUST implement a circuit breaker pattern for AI model provider calls; on provider failure, document extraction MUST queue for retry and coding suggestions MUST degrade to a "pending manual coding" workflow.
- **AIR-O03**: System MUST support rollback to the prior AI model version within 4 hours of a detected quality regression, using model version metadata stored with every AI-generated record.

### RAG Pipeline Requirements

- **AIR-R01**: System MUST chunk clinical documents into 512-token segments with 20% overlap (approximately 102 tokens) before embedding, preserving document structure boundaries (page breaks, section headers) where detectable.
- **AIR-R02**: System MUST retrieve the top-5 most relevant chunks per query with cosine similarity >= 0.75; chunks below the threshold MUST be excluded from the context window.
- **AIR-R03**: System MUST re-rank retrieved chunks using semantic similarity scoring (Maximal Marginal Relevance or equivalent) before assembling the final context to reduce redundancy and improve grounding quality.

### AI Architecture Pattern

**Selected Pattern:** Hybrid (RAG + Tool Calling)

| Use Case | Pattern | Rationale |
|---|---|---|
| Clinical document extraction | RAG | Unstructured PDF/DOCX → vector retrieval → structured extraction; source traceability required |
| ICD-10/CPT code suggestions | RAG | Patient context retrieval from 360 profile + ICD/CPT reference knowledge |
| AI conversational intake | Tool Calling | Constrained structured output (form fields); function calling enforces schema; session stateful |
| 360 profile conflict description | Tool Calling | AI generates human-readable conflict narrative from structured diff; rules detect conflict, AI describes it |

---

## Architecture and Design Decisions

- **Decision 1 — Monolith-first with domain-bounded modules**: Given Phase 1 free-tier hosting constraints and team size assumptions, the system is structured as a modular monolith with bounded contexts (Scheduling, Intake, Clinical Intelligence, Notifications, Audit). Domain events provide decoupling without distributed system overhead. Migration to microservices is possible per module without API contract changes.
- **Decision 2 — Optimistic concurrency for slot management**: Slot rows carry a `rowVersion` column. Booking transactions read the current version and include it in the WHERE clause of the UPDATE. If the row was modified concurrently, the update affects 0 rows and the operation retries or returns a conflict error. This eliminates SELECT FOR UPDATE locks at scale.
- **Decision 3 — pgvector for vector storage (no separate vector DB)**: Embedding PHI-adjacent document chunks in a separate hosted vector database (Pinecone, Weaviate) would create a secondary PHI data processor requiring its own BAA and increasing compliance surface. Using pgvector keeps all PHI-adjacent data inside the existing PostgreSQL instance under the same encryption and access controls.
- **Decision 4 — Async document processing via background job queue**: Clinical document extraction is compute-intensive and latency-tolerant (staff reviews before appointment). Processing is asynchronous via Hangfire with per-job status callbacks. The booking flow is never blocked by extraction latency.
- **Decision 5 — Human-in-the-loop gate for all AI outputs persisted to clinical record**: No AI-generated data point (extracted fact, conflict description, coding suggestion) is persisted to the authoritative patient record without explicit Staff confirmation. AI outputs live in staging tables until approved, preventing hallucination contamination of the clinical record.
- **Decision 6 — PHI pseudonymization before external model calls**: PHI is replaced with deterministic tokens (UUID-mapped server-side) before prompt construction. The mapping is never sent to the provider. This satisfies HIPAA minimum necessary and reduces exposure even if a BAA is in place.
- **Decision 7 — Immutable audit log via append-only table with revoked DML permissions**: The application service account is granted INSERT-only on the audit log table. UPDATE and DELETE privileges are withheld even from the application. Log rotation and archival are managed by a dedicated privileged maintenance role.
- **Decision 8 — Free-tier calendar and notification integrations with retry queues**: Google Calendar API and Microsoft Graph API are used at free tier with exponential backoff retry (up to 3 attempts) and a dead-letter queue for failed sync events. Failed SMS retries fall back to email. No business flow is blocked by third-party API failures.

---

## Technology Stack

| Layer | Technology | Version | Justification |
|---|---|---|---|
| Frontend | React + TypeScript (Next.js) | React 18, Next.js 14 | NFR-001 (SSR reduces TTFB); NFR-005 (server-side session gate); strong ecosystem for accessible UI (WCAG 2.2) |
| Mobile | N/A | — | Phase 1 web-only; mobile deferred |
| Backend | ASP.NET Core | 9.0 | NFR-003 (mature HIPAA tooling, data protection APIs); NFR-004 (structured logging, audit middleware); NFR-005 (policy-based authorization built-in) |
| Database | PostgreSQL + pgvector | 16, pgvector 0.7+ | DR-001 through DR-009; AIR-R01/R02 (pgvector co-location); free/open-source; PITR support |
| Cache | Redis (Upstash free tier) | 7.x | NFR-001 (slot availability caching); NFR-006 (distributed session store for timeout enforcement); spec constraint |
| AI / LLM | OpenAI API (GPT-4o) | Latest stable | AIR-001/002/003 (RAG + Tool Calling); AIR-Q02 (latency); BAA available for HIPAA; AIR-S01 (pseudonymization applied before call) |
| Vector Store | pgvector (PostgreSQL extension) | 0.7+ | AIR-R01/R02/R03 (Decision 3 — PHI co-location, no secondary BAA required) |
| AI Orchestration | LangChain.NET / Semantic Kernel | 1.x | AIR-O01 (token budget enforcement); AIR-O02 (circuit breaker integration); structured output parsing |
| Background Jobs | Hangfire | 1.8+ | NFR-009 (reminder retry); NFR-011 (async document extraction); TR-008 |
| Notifications | SendGrid (email, free tier) + Twilio (SMS, free tier) | API | NFR-009 (multi-channel with fallback); FR-010/FR-011 |
| PDF Generation | iTextSharp / QuestPDF | 8.x (QuestPDF) | FR-011 (appointment confirmation PDF); open-source, no runtime fee |
| Calendar Integration | Google Calendar API + Microsoft Graph API | v3 / v1.0 | FR-012; free tier sufficient for Phase 1 volume |
| Testing | xUnit + Playwright | xUnit 2.x, Playwright 1.x | NFR-010; unit, integration, and E2E coverage |
| Infrastructure | Docker + Docker Compose | 26+ | Containerized local and hosted deployment; free self-hosted |
| Deployment | Railway / Render (free tier) | — | Phase 1 free-tier constraint; Docker image deploy |
| Security | ASP.NET Data Protection API + BouncyCastle | — | NFR-003 (AES-256 at rest via column encryption helpers) |
| Auth | ASP.NET Core Identity + JWT (refresh token rotation) | — | NFR-005/NFR-006; TR-007 |
| Schema Migration | EF Core Migrations / Flyway | EF Core 9 | DR-007 (versioned, idempotent, zero-downtime additive migrations) |
| Monitoring | OpenTelemetry + Seq (free self-hosted) | OTel 1.x | NFR-002 (uptime alerting); structured log correlation |
| Documentation | Swashbuckle (Swagger UI) | 6.x | NFR-010 (OpenAPI 3.1 auto-generated from controllers) |

### Alternative Technology Options

- **Node.js + Express (Backend alternative)**: Strong async I/O; however, ASP.NET Core 9 selected due to superior built-in data protection APIs, structured policy-based authorization, and stronger typed domain modelling for HIPAA-sensitive entities.
- **SQL Server (Database alternative)**: Allowed by spec constraint; PostgreSQL selected because pgvector extension avoids a separate vector database, and PostgreSQL has broader free-tier hosting support (Neon, Supabase, Railway Postgres).
- **ChromaDB / Qdrant (Vector store alternative)**: Both are self-hostable and capable; rejected because co-locating vectors in pgvector eliminates a separate PHI data processor and reduces operational surface without meaningful performance penalty at Phase 1 scale.
- **Azure OpenAI (AI provider alternative)**: Offers native HIPAA BAA and private endpoint; rejected for Phase 1 because it requires paid Azure subscription (violates free-tier constraint); re-evaluate for Phase 2.
- **Ollama (Self-hosted LLM alternative)**: Zero data-egress risk; rejected because GPT-4o extraction quality is materially better for clinical document comprehension at Phase 1 scale; revisit if BAA complexity or cost becomes a Phase 2 concern.

### AI Component Stack

| Component | Technology | Purpose |
|---|---|---|
| Model Provider | OpenAI GPT-4o | LLM inference for extraction, coding suggestion, and conversational intake |
| Embedding Model | text-embedding-3-small | Document chunk and query embedding (1536 dimensions, cost-effective) |
| Vector Store | pgvector (PostgreSQL) | Embedding storage, cosine similarity search, ACL-scoped retrieval |
| AI Orchestration | Semantic Kernel 1.x (.NET) | RAG pipeline, Tool Calling, token budget enforcement, prompt templates |
| Guardrails | JSON schema validation (System.Text.Json) | Structured output enforcement; reject and retry on schema violation |
| AI Gateway | Custom ASP.NET Core middleware | Pseudonymization, circuit breaker, token budget enforcement, audit logging |

### Technology Decision

| Metric (from NFR/DR/AIR) | PostgreSQL + pgvector | SQL Server + separate Qdrant | Rationale |
|---|---|---|---|
| PHI data boundary (NFR-003, AIR-S02) | Single encrypted instance | Two services, dual BAA surface | PostgreSQL wins — single trust boundary |
| Free-tier hosting availability | Neon, Supabase, Railway | Limited free SQL Server hosting | PostgreSQL wins |
| Vector search capability (AIR-R01–R03) | Native pgvector 0.7 (HNSW index) | Requires separate Qdrant | PostgreSQL wins — fewer moving parts |
| PITR backup (DR-006) | Native WAL-based PITR | Available but costlier | Comparable; PostgreSQL edge on free hosting |
| Optimistic concurrency (DR-002) | Row version via `xmin` or explicit column | Rowversion column | Comparable; both viable |

---

## Technical Requirements

- **TR-001**: System MUST use ASP.NET Core 9 as the primary backend framework, implementing policy-based authorization middleware for RBAC enforcement (justified by NFR-003, NFR-004, NFR-005).
- **TR-002**: System MUST expose all public APIs as RESTful endpoints with HTTP verb semantics, versioned under `/api/v1/`, and documented via OpenAPI 3.1 through Swashbuckle (justified by NFR-010).
- **TR-003**: System MUST use React 18 with Next.js 14 for the frontend, implementing server-side rendering for initial page loads and client-side routing for SPA interactions (justified by NFR-001, NFR-005).
- **TR-004**: System MUST use PostgreSQL 16 with the pgvector extension as the sole persistent data store for both relational data and vector embeddings (justified by DR-001–DR-009, AIR-R01–R03, Decision 3).
- **TR-005**: System MUST use Redis (Upstash free tier) for distributed session storage and slot-availability caching with TTLs aligned to session timeout policy (justified by NFR-001, NFR-006, spec constraint).
- **TR-006**: System MUST implement JWT-based authentication with short-lived access tokens (15-minute expiry) and rotating refresh tokens stored in HttpOnly cookies (justified by NFR-005, NFR-006).
- **TR-007**: System MUST use Hangfire with a PostgreSQL persistence store for background job scheduling, including reminder delivery jobs and document extraction workers (justified by NFR-009, NFR-011).
- **TR-008**: System MUST use EF Core 9 Migrations for all database schema changes, with each migration reviewed for backward compatibility before deployment (justified by DR-007).
- **TR-009**: System MUST publish all domain state changes as internal domain events (e.g., `AppointmentConfirmed`, `SlotSwapped`, `DocumentExtracted`) consumed by the audit log handler and notification dispatcher (justified by NFR-004, NFR-012, Decision 7).
- **TR-010**: System MUST implement a PHI pseudonymization service that replaces identifiable fields with deterministic session-scoped tokens before constructing any AI model prompt (justified by AIR-S01, NFR-003).
- **TR-011**: System MUST use Semantic Kernel 1.x for RAG pipeline orchestration, Tool Calling structured output, token budget enforcement, and model version management (justified by AIR-O01, AIR-O02, AIR-O03).
- **TR-012**: System MUST implement a circuit breaker (Polly library) around all external service calls — AI provider, SMS, email, calendar APIs — with defined thresholds and fallback behaviors per dependency (justified by AIR-O02, NFR-009).
- **TR-013**: System MUST package all backend and frontend services as Docker containers with a Docker Compose manifest for local development and hosted deployment environments (justified by deployment flexibility, free-tier hosting compatibility).
- **TR-014**: System MUST use QuestPDF for server-side PDF generation of appointment confirmation documents, rendering templates server-side without browser dependency (justified by FR-011).
- **TR-015**: System MUST implement slot locking during the booking transaction using optimistic concurrency (rowVersion column on Slot entity) and return HTTP 409 on concurrency conflict with retry guidance (justified by NFR-008, DR-002).
- **TR-016**: [UNCLEAR] System MUST define whether Google Calendar and Outlook sync use a webhook-based acknowledgement pattern or a scheduled polling reconciliation job, given Phase 1 free-tier webhook limitations.

---

## Technical Constraints & Assumptions

- **Constraint 1**: All infrastructure and SaaS integrations must operate within free/open-source tiers in Phase 1. Paid cloud (Azure, AWS, GCP managed services) is excluded.
- **Constraint 2**: The data layer is constrained to PostgreSQL or SQL Server per spec. PostgreSQL 16 is selected; SQL Server remains a viable swap if hosting dictates.
- **Constraint 3**: Redis (Upstash free tier) is the designated caching layer per spec constraint.
- **Constraint 4**: Session timeout is fixed at 15 minutes inactivity; this value is not configurable via UI — it is a HIPAA-aligned security baseline.
- **Constraint 5**: Provider-facing login and actions are out of scope for Phase 1; Provider entity exists as a read-only scheduling reference only.
- **Constraint 6**: Family profile management, patient self-check-in via QR, bi-directional EHR integration, and payment gateways are out of scope for Phase 1.
- **Assumption 1**: External SMS and email APIs (Twilio, SendGrid) are available at acceptable free-tier quotas for Phase 1 patient volume.
- **Assumption 2**: Google Calendar API and Microsoft Graph API free-tier quotas are sufficient for Phase 1 calendar sync volume.
- **Assumption 3**: Clinical documents submitted by patients are in supported formats (PDF, DOCX, JPG/PNG scans) and are sufficiently legible for OCR/extraction pipeline processing.
- **Assumption 4**: OpenAI API is accessible from the deployment environment and a HIPAA Business Associate Agreement (BAA) is in place or PHI pseudonymization is applied consistently to satisfy minimum necessary requirements.
- **Assumption 5**: The insurance pre-check dataset is a small (<10,000 records) internal dummy record set that can be loaded into memory at startup, eliminating a round-trip to a secondary database for pre-check operations.

---

## Development Workflow

1. **Scaffold solution structure** — Create bounded module folders (Scheduling, Intake, ClinicalIntelligence, Notifications, Audit), shared domain events bus, and EF Core DbContext with initial migration.
2. **Implement RBAC and authentication** — Configure ASP.NET Core Identity, JWT token issuance, refresh token rotation, Redis session store, and 15-minute inactivity timeout middleware.
3. **Build Scheduling domain** — Implement ScheduleTemplate, Slot, Appointment, WaitlistEntry entities; slot reservation with optimistic concurrency; preferred-slot swap background job; waitlist promotion logic.
4. **Build Intake domain** — Implement IntakeData entity; manual form API; AI conversational intake via Semantic Kernel Tool Calling; mode-switch preserving previously entered data.
5. **Build Notifications and Calendar Sync** — Implement Hangfire jobs for reminder scheduling, SendGrid/Twilio dispatch with retry and fallback, Google Calendar and Outlook sync with circuit breaker.
6. **Build Clinical Intelligence domain** — Implement document upload endpoint, async extraction Hangfire worker (pgvector chunking/embedding), ExtractedDataPoint persistence, 360 profile materialization, conflict detection, staging table pattern for human review gate.
7. **Build Coding Suggestion workflow** — Implement RAG-based ICD-10/CPT suggestion generation, evidence linking, Staff approval/rejection API, approved codes persistence with audit metadata.
8. **Implement Audit Log infrastructure** — Wire domain event handlers to append-only AuditLog table; validate INSERT-only service account permissions; implement 7-year retention policy via archival job.
9. **Implement PHI pseudonymization service** — Build deterministic token mapping, integrate into AI prompt construction pipeline, validate no raw PHI reaches external model provider.
10. **Integrate PDF generation** — Implement QuestPDF appointment confirmation template; trigger on `AppointmentConfirmed` domain event; attach to SendGrid email dispatch.
11. **Frontend implementation** — Build React/Next.js pages for patient booking flow, intake (AI + manual), staff dashboard (walk-in, queue, conflict review, coding approval), admin management.
12. **Testing and validation** — Unit tests (xUnit) for domain logic, integration tests for API endpoints, Playwright E2E for critical patient and staff flows; validate NFR targets (response times, concurrency, extraction accuracy).
