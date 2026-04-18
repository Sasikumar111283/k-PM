# Epic Decomposition — Unified Patient Access & Clinical Intelligence Platform

## Epic Summary Table

> **Project Type**: Green-field (no existing codebase, no codeanalysis.md). EP-TECH included as first epic.
> **Data Layer**: EP-DATA triggered (18 domain entities in design.md ERD; 8 DR-XXX requirements).
> **[UNCLEAR] Requirements excluded**: FR-023, FR-024, NFR-014, DR-009, TR-016 — see [Backlog Refinement Required](#backlog-refinement-required).

| Epic ID | Epic Title | Mapped Requirement IDs |
|---|---|---|
| EP-TECH | Project Scaffolding & Base Infrastructure | TR-001, TR-002, TR-003, TR-005, TR-006, TR-013, NFR-010 |
| EP-DATA | Domain Data Model & Persistence Layer | DR-001, DR-002, DR-003, DR-004, DR-005, DR-006, DR-007, DR-008, TR-004, TR-008 |
| EP-001 | RBAC, Authentication & Session Management | FR-001, FR-021, FR-022, NFR-003, NFR-005, NFR-006 |
| EP-002 | Appointment Booking & Slot Management | FR-002, FR-003, FR-005, FR-008, NFR-001, NFR-008, NFR-013, TR-015 |
| EP-003 | Waitlist & Preferred Slot Swap Automation | FR-007, FR-009, TR-007 |
| EP-004 | Patient Intake — AI Conversational & Manual | FR-004, FR-006, TR-011, AIR-003, AIR-005 |
| EP-005 | Notifications, PDF Confirmation & Calendar Sync | FR-010, FR-011, FR-012, NFR-009, TR-014 |
| EP-006 | Staff Walk-In Registration & Same-Day Queue | FR-013, FR-014 |
| EP-007 | Clinical Document Ingestion & AI Extraction | FR-015, NFR-007, NFR-011, AIR-001, AIR-004, AIR-R01, AIR-R02, AIR-R03 |
| EP-008 | 360° Patient Profile & Conflict Detection | FR-016, FR-017 |
| EP-009 | ICD-10/CPT Coding Suggestion & Human Approval | FR-018, FR-019, AIR-002, AIR-Q02 |
| EP-010 | AI Safety, Guardrails & Operational Resilience | AIR-S01, AIR-S02, AIR-S03, AIR-O01, AIR-O02, AIR-O03, AIR-Q01, AIR-Q03, TR-010, TR-012 |
| EP-011 | Audit Logging, Compliance & Observability | FR-020, NFR-002, NFR-004, NFR-012, TR-009 |

**Requirement coverage summary:**

| Category | Total | Mapped | Excluded ([UNCLEAR]) |
|---|---|---|---|
| FR-XXX | 24 | 22 | 2 (FR-023, FR-024) |
| NFR-XXX | 14 | 13 | 1 (NFR-014) |
| TR-XXX | 16 | 15 | 1 (TR-016) |
| DR-XXX | 9 | 8 | 1 (DR-009) |
| AIR-XXX | 17 | 17 | 0 |
| **Total** | **80** | **75** | **5** |

---

## Epic Descriptions

---

### EP-TECH: Project Scaffolding & Base Infrastructure

**Business Value**: Establishes the full development foundation — solution structure, containerisation, CI/CD pipeline, API gateway wiring, and distributed session infrastructure — so that all feature epics can be built and deployed without rework on foundational concerns.

**Description**: Sets up the ASP.NET Core 9 backend solution with bounded module folder structure (Scheduling, Intake, ClinicalIntelligence, Notifications, Audit), Next.js 14 frontend scaffold, Docker Compose local development environment, Redis session store, JWT authentication wiring (without RBAC policies — those are EP-001), Swashbuckle/OpenAPI 3.1 configuration, and Railway/Render deployment pipeline. This epic produces a "hello world" end-to-end runnable skeleton that all other epics build on.

**UI Impact**: Yes

**Screen References**: N/A (scaffold only — no content screens)

**Key Deliverables**:
- ASP.NET Core 9 solution with bounded module folders and shared domain event bus
- Next.js 14 project scaffolded with TypeScript strict mode and Tailwind CSS
- Docker and Docker Compose manifests (frontend + backend + PostgreSQL + Redis containers)
- Railway/Render deployment configuration
- Swashbuckle/OpenAPI 3.1 auto-generation configured on all controllers
- Redis (Upstash) connection wiring for session store and slot-availability cache
- JWT token issuance and refresh token rotation skeleton (no RBAC policies yet)
- Shared health check endpoint (`/health`)
- OpenTelemetry + Seq structured logging baseline

**Dependent EPICs**:
- None

---

### EP-DATA: Domain Data Model & Persistence Layer

**Business Value**: Creates the complete, validated data foundation — all 18 domain entities, optimistic concurrency controls, PHI encryption, append-only audit partition, vector embedding storage, and migration tooling — so that every feature epic can persist and retrieve data without schema debt or retroactive refactoring.

**Description**: Implements the full PostgreSQL 16 schema using EF Core 9 Migrations for all entities defined in [design.md — Domain Entities](design.md): User, PatientProfile, Provider, Location, ScheduleTemplate, Slot (with `rowVersion` for OCC), Appointment, WaitlistEntry, IntakeData, InsuranceRecord, ClinicalDocument, ExtractedDataPoint, PatientProfile360, ConflictRecord, CodingSuggestion, AuditLog (append-only, INSERT-only grant), Notification, and CalendarSync. Installs and configures pgvector extension. Configures column-level PHI encryption helpers. Seeds InsuranceRecord dummy dataset. Sets up PITR-capable backup policy and daily backup job.

**UI Impact**: No

**Screen References**: N/A

**Key Deliverables**:
- EF Core 9 DbContext with all 18 entity configurations and value converters
- Initial migration script creating all tables with constraints, indexes, and foreign keys
- `rowVersion` concurrency token on Slot entity (DR-002)
- AuditLog table with INSERT-only service account grant; no FK on `userId` (DR-004)
- pgvector extension installed; HNSW cosine index on document embedding column (DR-008)
- ASP.NET Core Data Protection API wiring for PHI column encryption helpers (DR-005)
- InsuranceRecord seed migration (dummy dataset for Phase 1 insurance pre-check)
- PITR backup configuration documentation; daily backup schedule (DR-006)
- EF Core migration CI gate (fail pipeline if pending migrations not applied) (TR-008)

**Dependent EPICs**:
- EP-TECH — Foundational — Requires solution structure, Docker containers, and PostgreSQL container running

---

### EP-001: RBAC, Authentication & Session Management

**Business Value**: Protects all patient health information and platform operations behind correctly scoped identities. Prevents privilege escalation and enforces HIPAA-aligned session controls that are prerequisite to every user-facing feature.

**Description**: Implements ASP.NET Core Identity for user registration and credential management; policy-based RBAC middleware enforcing Patient, Staff, and Admin permission sets with no privilege escalation paths; JWT access token issuance (15-minute expiry) with HttpOnly refresh token cookie rotation; Redis-backed distributed session store with 15-minute inactivity timeout (server-enforced sliding window); TLS 1.2+ enforcement; and AES-256 PHI encryption at the transport and storage layers (working with EP-DATA column helpers). Maps to UC-001 authentication precondition and all use case actor authentication gates.

**UI Impact**: Yes

**Screen References**: N/A (no figma_spec.md available — auth screens scoped via FR-001)

**Key Deliverables**:
- ASP.NET Core Identity user store with role claims (Patient | Staff | Admin)
- Policy-based authorization middleware with per-role permission sets registered at startup
- JWT access token generation (15-min expiry) + rotating HttpOnly refresh token
- Redis session store wiring with 15-minute sliding inactivity window (NFR-006)
- TLS 1.2+ enforced on all routes (NFR-003)
- Session timeout middleware returning 401 with `WWW-Authenticate` on expiry
- HIPAA-aligned control documentation in `SECURITY.md` (FR-022)
- Unit tests: role claim validation, token expiry, session timeout enforcement

**Dependent EPICs**:
- EP-TECH — Foundational — Requires JWT wiring skeleton and Redis session store from project scaffold

---

### EP-002: Appointment Booking & Slot Management

**Business Value**: Delivers the primary revenue-generating patient workflow — slot discovery, reservation, and intake data attachment — and eliminates double-bookings through transactional concurrency controls, directly addressing the no-show reduction goal via frictionless booking.

**Description**: Implements the full appointment booking API covering slot search (with Redis caching for availability, TTL-aligned to slot status), slot reservation with optimistic concurrency control (rowVersion check; HTTP 409 on conflict), appointment entity persistence (status: Pending → Confirmed), intake data stub creation, insurance pre-check endpoint (in-memory lookup against InsuranceRecord seed data, ≤500ms, NFR-013), and preferred-slot designation at booking time (without auto-swap logic — that is EP-003). Also covers patient edits to intake responses before final confirmation. Maps to UC-001 success scenario and FR-002, FR-003, FR-005, FR-008.

**UI Impact**: Yes

**Screen References**: N/A (no figma_spec.md available — screens scoped via FR-002, FR-003)

**Key Deliverables**:
- `GET /api/v1/slots` — paginated slot search with Redis cache layer (NFR-001)
- `POST /api/v1/appointments` — reserve slot with OCC (rowVersion), create Appointment + IntakeData stubs
- HTTP 409 response on concurrency conflict with retry guidance (TR-015, NFR-008)
- `PATCH /api/v1/intake/{id}` — patient edits intake responses (status: Draft)
- `POST /api/v1/intake/submit` — finalise intake, trigger insurance pre-check, set Appointment status=Confirmed
- In-memory InsuranceRecord lookup service (loaded at startup, NFR-013)
- `POST /api/v1/appointments` support for `preferredSlotId` field (FR-008, feeds EP-003)
- Redis slot-availability cache with invalidation on Slot status change
- Integration tests: concurrent booking, OCC collision, slot cache hit/miss, insurance pre-check latency

**Dependent EPICs**:
- EP-TECH — Foundational — Requires API scaffold, Redis, JWT auth
- EP-DATA — Foundational — Requires Slot, Appointment, IntakeData, InsuranceRecord entities

---

### EP-003: Waitlist & Preferred Slot Swap Automation

**Business Value**: Eliminates manual staff intervention for slot swaps and reduces appointment churn by automatically promoting patients to their preferred time when it becomes available, directly supporting the no-show reduction success criterion.

**Description**: Implements waitlist entry creation (WaitlistEntry entity, preferredSlotCriteria JSONB), a Hangfire recurring background job that monitors preferred slot IDs for availability, transactional swap logic (BEGIN TRANSACTION → reserve preferred → release fallback → update Appointment + WaitlistEntry → COMMIT), concurrency conflict retry, and a SwapAlert notification trigger. Also covers patients placed on a general waitlist when no suitable slot is available (FR-007). Maps to UC-002 success and alternative flows.

**UI Impact**: No

**Screen References**: N/A

**Key Deliverables**:
- `POST /api/v1/appointments` — waitlist path: create WaitlistEntry when no slot available (FR-007)
- Hangfire recurring job: `PreferredSlotMonitor` — runs on configurable interval, queries active WaitlistEntry records
- Transactional swap service: optimistic attempt, rollback on concurrency collision, retry logic
- WaitlistEntry status lifecycle: Active → Fulfilled | Expired
- Slot release on successful swap; Appointment `slotId` updated atomically
- SwapAlert notification event raised (consumed by EP-005 dispatcher)
- AuditLog entry on SlotSwapped domain event (consumed by EP-011)
- Unit tests: swap success, swap concurrency collision, expiry on appointment date passed

**Dependent EPICs**:
- EP-TECH — Foundational — Requires Hangfire server wiring
- EP-DATA — Foundational — Requires Slot, Appointment, WaitlistEntry entities

---

### EP-004: Patient Intake — AI Conversational & Manual

**Business Value**: Reduces intake abandonment by letting patients choose their preferred interaction style, and accelerates data collection accuracy by using AI-driven structured extraction — cutting staff pre-visit data preparation time toward the ≤2-minute target.

**Description**: Implements the dual-mode patient intake flow: (1) manual form API accepting JSONB responses with PATCH/submit lifecycle, and (2) AI conversational intake using Semantic Kernel Tool Calling (GPT-4o) to ask questions, extract structured field values, and populate the IntakeData JSONB incrementally. Mode switching preserves all previously entered data without loss. Also implements insurance pre-check invocation from the intake submission path (coordinating with EP-002's in-memory service). Maps to UC-001 intake steps, FR-004, FR-005, FR-006.

**UI Impact**: Yes

**Screen References**: N/A (no figma_spec.md available — intake screens scoped via FR-004)

**Key Deliverables**:
- `POST /api/v1/intake/ai` — Semantic Kernel Tool Calling endpoint: accepts patient message, returns structured field updates and next AI prompt
- AI intake session state maintained in Redis (keyed by appointmentId + sessionToken) for mode-switch continuity
- Mode switch API: `PATCH /api/v1/intake/{id}/mode` — switches AI↔Manual, preserves `responses` JSONB
- Manual form validation: required fields enforced before `status=Submitted` transition
- Semantic Kernel prompt template for intake Tool Calling (per-field function definitions)
- Fallback to manual review when AI confidence < threshold (AIR-005): flag fields in `responses` JSONB
- Insurance pre-check service call from intake submit path (returns pre-check result in intake summary)
- Integration tests: AI intake field extraction, mode switch data preservation, confidence-below-threshold fallback

**Dependent EPICs**:
- EP-TECH — Foundational — Requires Semantic Kernel wiring, Redis session, API scaffold
- EP-DATA — Foundational — Requires IntakeData, InsuranceRecord entities

---

### EP-005: Notifications, PDF Confirmation & Calendar Sync

**Business Value**: Reduces no-show rates by delivering timely multi-channel appointment reminders and calendar events, and provides the professional PDF confirmation that builds patient trust and reduces inbound call volume.

**Description**: Implements the notification subsystem driven by domain events: SendGrid email dispatch (multi-channel reminder jobs via Hangfire), Twilio SMS dispatch with 3-retry logic and automatic email fallback on SMS failure, QuestPDF server-side PDF appointment confirmation generation, and Google Calendar / Microsoft Graph calendar event creation with retry and circuit-breaker protection. All notification outcomes (queued, sent, failed) are persisted to the Notification entity. Maps to UC-003, FR-010, FR-011, FR-012.

**UI Impact**: No

**Screen References**: N/A

**Key Deliverables**:
- `AppointmentConfirmed` domain event handler enqueuing: ConfirmationEmailJob + ReminderSchedulerJob + CalendarSyncJob
- Hangfire reminder jobs: configurable lead times (24h, 2h before appointment)
- SendGrid email dispatcher with retry (max 3) and structured error logging
- Twilio SMS dispatcher with retry (max 3) and automatic email fallback on exhaustion (NFR-009)
- QuestPDF appointment confirmation template (patient name, provider, date/time, location) rendered server-side and attached to confirmation email (TR-014)
- Google Calendar API integration (OAuth2, event create/update, exponential backoff retry)
- Microsoft Graph API integration (OAuth2, event create/update, exponential backoff retry)
- Notification status lifecycle: Queued → Sent | Failed, persisted to Notification entity
- CalendarSync status: Synced | Failed | OutOfSync, with dead-letter retry job
- Integration tests: SMS-to-email fallback path, calendar sync retry on API error

**Dependent EPICs**:
- EP-TECH — Foundational — Requires Hangfire, Docker container, API scaffold
- EP-DATA — Foundational — Requires Appointment, Notification, CalendarSync entities

---

### EP-006: Staff Walk-In Registration & Same-Day Queue

**Business Value**: Enables front desk operations to handle unscheduled patients efficiently within the platform, ensuring all patient interactions are captured in the system for continuity, compliance, and operational reporting.

**Description**: Implements Staff-only walk-in registration flow: identity search against existing patients (email or name+DOB match), conditional new account creation (User + PatientProfile), Appointment creation with type=WalkIn, same-day slot assignment (SELECT FOR UPDATE SKIP LOCKED for fairness), overflow waitlist placement when no same-day capacity exists, queue position management, and patient arrival marking (`status=Arrived`). All actions are Staff-role-gated (FR-013). Maps to UC-004.

**UI Impact**: Yes

**Screen References**: N/A (no figma_spec.md available — staff dashboard screens scoped via FR-013, FR-014)

**Key Deliverables**:
- `GET /api/v1/queue/today` — Staff-only: same-day queue with patient details, ordered by position
- `POST /api/v1/walkin` — Staff-only: identity lookup, optional account creation, Appointment(WalkIn) creation
- Same-day slot assignment: `SELECT ... SKIP LOCKED` fair queue assignment
- Overflow path: WaitlistEntry with type=Overflow when no same-day capacity
- `PATCH /api/v1/appointments/{id}/arrive` — Staff-only: set status=Arrived, arrivedAt timestamp
- Role gate: all endpoints enforce Staff role claim via RBAC policy (FR-013)
- AuditLog entries: WalkInRegistered, PatientArrived domain events (consumed by EP-011)
- Integration tests: existing patient match, new patient creation, overflow waitlist path, arrival marking

**Dependent EPICs**:
- EP-TECH — Foundational — Requires RBAC middleware, API scaffold
- EP-DATA — Foundational — Requires User, PatientProfile, Appointment, WaitlistEntry, Slot entities

---

### EP-007: Clinical Document Ingestion & AI Extraction

**Business Value**: Converts the highest-effort manual task — reviewing stacks of clinical documents — into an automated, structured data extraction pipeline that reduces staff pre-visit preparation time from ~20 minutes toward the ≤2-minute target and achieves ≥98% AI-human agreement.

**Description**: Implements the full asynchronous clinical document ingestion and RAG extraction pipeline: multi-format upload API (PDF, DOCX, image), MIME type/size validation, ClinicalDocument metadata persistence (status=Pending), Hangfire extraction worker (OCR for images, text extraction for PDF/DOCX, 512-token chunking with 20% overlap, text-embedding-3-small embedding, pgvector storage, GPT-4o extraction with JSON schema validation), ExtractedDataPoint persistence with confidence scores and model version, re-ranking (MMR), and source traceability linking (every extracted fact linked to source chunk + document + page). Maps to UC-005 steps 1–4, FR-015.

**UI Impact**: Yes

**Screen References**: N/A (no figma_spec.md available — document upload UI scoped via FR-015)

**Key Deliverables**:
- `POST /api/v1/patients/{id}/documents` — multipart upload; MIME/size validation; ClinicalDocument(status=Pending) persisted
- Hangfire `ExtractionWorker`: OCR → text extraction → chunking (512 tokens, 20% overlap, AIR-R01) → embedding (AIR-R01) → pgvector storage
- Vector search: cosine similarity ≥ 0.75, top-5 retrieval (AIR-R02), scoped to patientId ACL filter
- MMR re-ranking before context assembly (AIR-R03)
- GPT-4o extraction prompt via Semantic Kernel; structured output (JSON schema validation ≥99%, AIR-Q03)
- Schema-invalid retry (one retry with schema-fix prompt)
- ExtractedDataPoint persistence: category, key, value, confidence, extractionModelVersion (AIR-004)
- Source traceability: chunk reference + documentId + page stored on each ExtractedDataPoint
- ClinicalDocument status lifecycle: Pending → Processing → Completed | Failed
- `GET /api/v1/patients/{id}/documents/{docId}/status` — status callback endpoint
- Integration tests: end-to-end extraction happy path, low-confidence field flagging, schema validation retry

**Dependent EPICs**:
- EP-TECH — Foundational — Requires Semantic Kernel, Hangfire, pgvector container, API scaffold
- EP-DATA — Foundational — Requires ClinicalDocument, ExtractedDataPoint entities with pgvector column

---

### EP-008: 360° Patient Profile & Conflict Detection

**Business Value**: Transforms siloed, multi-document clinical data into a single, trustworthy patient view with explicit conflict surfacing — enabling Staff to verify patient data in minutes rather than cross-referencing multiple documents, and catching dangerous discrepancies (medication contradictions) before they reach the clinical encounter.

**Description**: Implements the PatientProfile360 materialisation job (triggered by `DocumentExtracted` domain event): consolidates all verified ExtractedDataPoints into a JSONB view with deduplication and source attribution. Implements the conflict detection engine: rule-based checks (medication contradictions, duplicate diagnoses, conflicting demographic values) plus AI-assisted natural-language conflict description (GPT-4o Tool Calling). Persists ConflictRecord with severity classification (Low/Medium/High/Critical) and raises real-time high-priority alerts to Staff for Critical severity. Implements Staff conflict review and resolution API. Maps to UC-005 steps 4–5, FR-016, FR-017.

**UI Impact**: Yes

**Screen References**: N/A (no figma_spec.md available — conflict review UI scoped via FR-017)

**Key Deliverables**:
- `Profile360Materialiser` service: triggered by `DocumentExtracted` event; merges + deduplicates ExtractedDataPoints into PatientProfile360.consolidatedData JSONB
- Source attribution preserved in consolidatedData (each fact linked to documentId + extractedDataPointId)
- Conflict detection rule engine: medication duplication, diagnosis conflict, demographic mismatch checks
- AI-assisted conflict description: GPT-4o Tool Calling generates human-readable conflict narrative from structured diff
- ConflictRecord persistence with severity classification
- Critical severity real-time alert mechanism (Staff notification via domain event → real-time channel)
- `GET /api/v1/patients/{id}/conflicts?status=Open` — Staff: open conflict list with source evidence
- `PATCH /api/v1/conflicts/{id}/resolve` — Staff: resolution recording; ConflictRecord status=Resolved + AuditLog
- `GET /api/v1/patients/{id}/profile360` — consolidated patient view for Staff coding workspace
- Integration tests: profile materialisation on extraction complete, conflict rule triggers, resolution workflow

**Dependent EPICs**:
- EP-TECH — Foundational — Requires Semantic Kernel, domain event bus, API scaffold
- EP-DATA — Foundational — Requires PatientProfile360, ConflictRecord, ExtractedDataPoint entities

---

### EP-009: ICD-10/CPT Coding Suggestion & Human Approval

**Business Value**: Accelerates clinical coding from minutes to seconds per encounter with AI-generated, evidence-linked suggestions while keeping a mandatory human approval gate — achieving the ≥98% AI-human agreement success criterion and eliminating coding bottlenecks.

**Description**: Implements the ICD-10/CPT coding suggestion workflow: Staff opens coding workspace, system retrieves PatientProfile360, RAG pipeline (pgvector cosine retrieval, MMR re-rank, ≤4,000-token budget) assembles patient context, GPT-4o generates structured code arrays with evidenceLinks, JSON schema validation enforces output, circuit breaker degrades to manual coding mode on provider failure. Staff reviews, optionally edits, then approves or rejects. Approved codes persist with full reviewer audit trail. Rejection captures feedback for future model improvement. Maps to UC-006, FR-018, FR-019.

**UI Impact**: Yes

**Screen References**: N/A (no figma_spec.md available — coding workspace UI scoped via FR-018, FR-019)

**Key Deliverables**:
- `POST /api/v1/coding/suggest` — Staff: triggers RAG suggestion generation; CodingSuggestion(status=Proposed) persisted
- RAG retrieval: pgvector cosine search scoped to patientId ACL; top-5, cosine ≥ 0.75; MMR re-rank
- Token budget enforcement: ≤4,000 tokens per coding request (AIR-O01 — shared with EP-010)
- GPT-4o structured output: `{ icd10Codes: [...], cptCodes: [...], evidenceLinks: [...] }` with JSON schema validation
- Schema-invalid retry (one retry with schema-fix prompt)
- Degraded mode: CodingSuggestion(status=PendingManual) when circuit breaker open
- `PATCH /api/v1/coding/{id}` — Staff: edit suggested codes before approval
- `POST /api/v1/coding/{id}/approve` — Staff: approve; CodingSuggestion(status=Approved) + AuditLog (FR-019)
- `POST /api/v1/coding/{id}/reject` — Staff: reject with reason; CodingSuggestion(status=Rejected) + feedback stored
- P95 end-to-end latency target: ≤5 seconds (AIR-Q02)
- Integration tests: full RAG suggestion flow, circuit breaker degraded mode, approve/reject lifecycle

**Dependent EPICs**:
- EP-TECH — Foundational — Requires Semantic Kernel, circuit breaker wiring, API scaffold
- EP-DATA — Foundational — Requires CodingSuggestion, PatientProfile360 entities

---

### EP-010: AI Safety, Guardrails & Operational Resilience

**Business Value**: Ensures that PHI never leaves the application boundary unprotected, that AI model failures degrade gracefully without blocking clinical workflows, and that every AI interaction is auditable — making the platform HIPAA-compatible and safe for clinical use.

**Description**: Implements the cross-cutting AI safety and operational resilience layer: PHI pseudonymisation service (deterministic UUID-mapped tokenisation of PII fields applied before every AI prompt, with server-side token map storage — PHI never transmitted to OpenAI); ACL-scoped vector retrieval enforcement; Polly circuit breaker wrappers around all OpenAI API calls; token budget middleware (≤8,000 tokens for extraction, ≤4,000 for coding); AI prompt/response audit logging (pseudonymised prompt + raw response + model version + retention tag); JSON schema output validation service (shared by EP-007 and EP-009); model version metadata stored on every AI-generated record for rollback support; extraction accuracy monitoring hook (quarterly evaluation dataset runner). This epic produces shared infrastructure consumed by EP-004, EP-007, EP-008, EP-009.

**UI Impact**: No

**Screen References**: N/A

**Key Deliverables**:
- `PhiPseudonymisationService`: deterministic token map (UUID → PII field value), scoped per request session, stored server-side only (AIR-S01)
- ACL filter middleware for pgvector queries: enforces `WHERE patientId = :scopedPatientId` on all retrieval calls (AIR-S02)
- Polly circuit breaker policy registered for OpenAI HTTP client: threshold, open duration, half-open probe (TR-012, AIR-O02)
- Token budget interceptor: counts tokens pre-call, splits requests exceeding budget into sequential sub-requests (AIR-O01)
- AI audit log writer: appends pseudonymised prompt, raw response, model version, timestamp to AuditLog (AIR-S03)
- JSON schema validation service: validates AI response against registered schemas; retry trigger on violation (AIR-Q03)
- Model version metadata column on ExtractedDataPoint + CodingSuggestion: supports rollback identification (AIR-O03)
- Extraction accuracy evaluation runner: compares AI output vs ground truth dataset on demand; reports against ≥98% threshold (AIR-Q01)
- Integration tests: PHI token map round-trip (pseudonymise → de-pseudonymise), circuit breaker open/close transitions, token budget split

**Dependent EPICs**:
- EP-TECH — Foundational — Requires Semantic Kernel, Polly, HTTP client factory, API scaffold

---

### EP-011: Audit Logging, Compliance & Observability

**Business Value**: Provides the immutable audit trail required for HIPAA compliance, enables operational monitoring to meet the 99.9% uptime SLA, and delivers the structured log correlation needed to detect and diagnose incidents before they impact patient access.

**Description**: Implements the domain event–driven audit log infrastructure: every domain event (AppointmentConfirmed, SlotSwapped, IntakeSubmitted, DocumentExtracted, ConflictResolved, CodingApproved, PHIAccessed) is handled by a dedicated `AuditLogHandler` that writes to the append-only AuditLog table (INSERT-only service account, no FK on userId). Implements 7-year log archival job (Hangfire, moves records to archive table after HIPAA retention window). Implements OpenTelemetry structured logging and metrics wired to Seq for uptime monitoring, alerting, and distributed trace correlation. Maps to FR-020, NFR-002, NFR-004, NFR-012, TR-009.

**UI Impact**: No

**Screen References**: N/A

**Key Deliverables**:
- `AuditLogHandler`: subscribes to all domain events; appends userId, action, resourceType, resourceId, ipAddress, userAgent, timestamp, additionalContext (JSONB) within 1 second (NFR-004)
- AuditLog table INSERT-only service account validation test (verifies UPDATE/DELETE are denied)
- 7-year archival Hangfire job: moves AuditLog rows older than retention window to `audit_log_archive` table (NFR-012)
- OpenTelemetry SDK configuration: traces, metrics, and structured logs exported to Seq
- Health check endpoint wired to uptime monitoring (NFR-002)
- Alerting rule: alert when error rate > threshold or health check fails for > 1 minute
- Admin-only `GET /api/v1/audit?resourceType=&userId=&from=&to=` — paginated, read-only audit log query
- Integration tests: audit entry written on each domain event type, INSERT-only constraint enforcement, archival job correctness

**Dependent EPICs**:
- EP-TECH — Foundational — Requires domain event bus, Hangfire, OpenTelemetry, API scaffold
- EP-DATA — Foundational — Requires AuditLog entity with INSERT-only grant

---

## Backlog Refinement Required

The following requirements are tagged `[UNCLEAR]` in their source documents and are **excluded from all epic mappings** until clarified. They must not be implemented or story-pointed until the questions below are resolved.

| Requirement ID | Source | Clarification Needed |
|---|---|---|
| FR-023 | spec.md | Define deterministic patient identity matching rules (e.g., exact match criteria: DOB + last name + insurance ID) and specify the manual reconciliation queue workflow when automated merge is not safe. |
| FR-024 | spec.md | Define fallback behavior and service-level expectations when third-party reminder/calendar APIs are unavailable (e.g., retry window, user notification, SLA breach threshold). |
| NFR-014 | design.md | Provide specific concurrent user targets for the waitlist and same-day queue to size PostgreSQL connection pools and Hangfire worker counts accurately. |
| DR-009 | design.md | Confirm the deterministic patient identity matching rules (aligned with FR-023 resolution) to define the `PatientIdentityMatcher` data contract and manual reconciliation queue schema. |
| TR-016 | design.md | Clarify whether Google Calendar and Outlook sync use webhook-based acknowledgement or scheduled polling reconciliation given Phase 1 free-tier webhook limitations. |

**Action Required**: Resolve these items in a backlog refinement session before planning the sprint(s) in which affected capabilities (patient identity matching, API failure SLAs, queue sizing, calendar sync pattern) would be implemented.

---

## Dependency Validation Report

```
Dependency Validation — create-epics
-------------------------------------------------
EP-TECH → None                          [VALID] No dependency (foundational, greenfield first)
EP-DATA → EP-TECH                       [VALID] Foundational dependency
EP-001  → EP-TECH                       [VALID] Foundational dependency
EP-002  → EP-TECH, EP-DATA              [VALID] Foundational dependencies
EP-003  → EP-TECH, EP-DATA              [VALID] Foundational dependencies
EP-004  → EP-TECH, EP-DATA              [VALID] Foundational dependencies
EP-005  → EP-TECH, EP-DATA              [VALID] Foundational dependencies
EP-006  → EP-TECH, EP-DATA              [VALID] Foundational dependencies
EP-007  → EP-TECH, EP-DATA              [VALID] Foundational dependencies
EP-008  → EP-TECH, EP-DATA              [VALID] Foundational dependencies
EP-009  → EP-TECH, EP-DATA              [VALID] Foundational dependencies
EP-010  → EP-TECH                       [VALID] Foundational dependency
EP-011  → EP-TECH, EP-DATA              [VALID] Foundational dependencies
-------------------------------------------------
Summary: 13 Valid, 0 Invalid
Parallel execution: After EP-TECH + EP-DATA, all 11 feature epics (EP-001 → EP-011) can execute simultaneously.
Max dependency depth: 2 (EP-TECH → EP-DATA → feature epic)
```
