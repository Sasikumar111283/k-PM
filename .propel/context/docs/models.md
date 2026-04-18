# Design Modelling

## UML Models Overview

This document provides the visual architectural models for the **Unified Patient Access and Clinical Intelligence Platform**. All diagrams are derived from [spec.md](.propel/context/docs/spec.md) (use cases, actors, functional requirements) and [design.md](.propel/context/docs/design.md) (architecture decisions, domain entities, technology stack, AI requirements).

**Diagram inventory and navigation:**

| Section | Diagram Type | Tool | Purpose |
|---|---|---|---|
| [System Context](#system-context-diagram) | Context | PlantUML | System boundary and external integrations |
| [Component Architecture](#component-architecture-diagram) | Component | Mermaid | Bounded module breakdown and communication |
| [Deployment Architecture](#deployment-architecture-diagram) | Deployment | PlantUML | Free-tier containerised hosting topology |
| [Data Flow Diagram](#data-flow-diagram) | DFD (L1) | PlantUML | PHI and clinical data processing flows |
| [Logical Data Model / ERD](#logical-data-model-erd) | ERD | Mermaid | Domain entities, attributes, and relationships |
| [AI RAG Pipeline](#ai-rag-pipeline-diagram) | AI Pipeline | Mermaid | Document ingestion and query runtime flows |
| [Sequence — UC-001](#uc-001-patient-books-appointment-with-flexible-intake) | Sequence | Mermaid | Patient books appointment with AI/manual intake |
| [Sequence — UC-002](#uc-002-preferred-slot-swap-automation) | Sequence | Mermaid | Preferred slot swap automation |
| [Sequence — UC-003](#uc-003-reminder-and-calendar-synchronization) | Sequence | Mermaid | Reminder delivery and calendar sync |
| [Sequence — UC-004](#uc-004-staff-handles-walk-in-and-queue) | Sequence | Mermaid | Staff walk-in registration and queue management |
| [Sequence — UC-005](#uc-005-clinical-document-aggregation-and-conflict-review) | Sequence | Mermaid | AI document extraction and conflict review |
| [Sequence — UC-006](#uc-006-coding-suggestion-and-human-validation) | Sequence | Mermaid | ICD-10/CPT suggestion and Staff approval |

---

## Architectural Views

### System Context Diagram

```plantuml
@startuml SystemContext
!define RECTANGLE class
skinparam rectangle {
  BackgroundColor #EFF3FB
  BorderColor #4A90D9
  FontColor #1A1A1A
}
skinparam actor {
  BackgroundColor #FFF8E1
  BorderColor #F5A623
}
skinparam database {
  BackgroundColor #E8F5E9
  BorderColor #43A047
}
skinparam cloud {
  BackgroundColor #FCE4EC
  BorderColor #E91E63
}
skinparam note {
  BackgroundColor #FFFDE7
}

title System Context — Unified Patient Access & Clinical Intelligence Platform

actor "Patient" as Patient
actor "Staff" as Staff
actor "Admin" as Admin

rectangle "Unified Patient Access &\nClinical Intelligence Platform" as System {
  note as N1
    - Appointment Booking & Waitlist
    - Preferred Slot Swap Automation
    - AI + Manual Patient Intake
    - Insurance Pre-Check
    - Clinical Document Extraction (RAG)
    - 360° Profile Consolidation
    - Conflict Detection
    - ICD-10/CPT Coding Suggestions
    - Audit & RBAC
  end note
}

cloud "SendGrid\n(Email, Free Tier)" as SendGrid
cloud "Twilio\n(SMS, Free Tier)" as Twilio
cloud "Google Calendar API" as GCal
cloud "Microsoft Graph API\n(Outlook Calendar)" as MSGraph
cloud "OpenAI API\n(GPT-4o)" as OpenAI

Patient --> System : Search slots, book,\ncomplete intake,\nupload documents
Staff --> System : Walk-in registration,\nqueue management,\nconflict review,\ncoding approval
Admin --> System : User management,\npolicy configuration,\noperational oversight

System --> SendGrid : Send booking\nconfirmation/reminder emails
System --> Twilio : Send SMS reminders
System --> GCal : Create/update calendar events
System --> MSGraph : Create/update calendar events
System --> OpenAI : Document extraction prompts\n(PHI-pseudonymised)\nICD-10/CPT suggestion prompts
System --> Patient : Confirmation emails,\nSMS reminders,\ncalendar invites
@enduml
```

---

### Component Architecture Diagram

```mermaid
graph TD
    subgraph FE["Frontend (Next.js 14 / React 18)"]
        direction TB
        PB["Patient Booking Portal\n(slot search, intake, upload)"]
        SD["Staff Dashboard\n(queue, walk-in, conflict, coding)"]
        AM["Admin Management\n(users, policies, audit view)"]
    end

    subgraph API["API Gateway Layer\n(ASP.NET Core 9)"]
        direction TB
        AUTH["Auth Middleware\n(JWT + RBAC + Session Timeout)"]
        AUDIT_MW["Audit Middleware\n(append-only log on every PHI access)"]
        OPEN_API["OpenAPI 3.1\n(Swashbuckle)"]
    end

    subgraph SCHED["Scheduling Module"]
        direction TB
        SS["Slot Service\n(search, reserve, OCC)"]
        WS["Waitlist Service\n(enqueue, promote)"]
        SWAP["Swap Job\n(Hangfire — preferred slot monitor)"]
    end

    subgraph INTAKE["Intake Module"]
        direction TB
        MF["Manual Form API"]
        AI_INTAKE["AI Conversational Intake\n(Semantic Kernel Tool Calling)"]
        INS["Insurance Pre-Check\n(in-memory dummy dataset)"]
    end

    subgraph NOTIFY["Notifications Module"]
        direction TB
        NQ["Notification Queue\n(Hangfire jobs)"]
        EMAIL["Email Dispatcher\n(SendGrid)"]
        SMS["SMS Dispatcher\n(Twilio)"]
        PDF["PDF Generator\n(QuestPDF)"]
        CAL["Calendar Sync\n(Google / Outlook)"]
    end

    subgraph CLINICAL["Clinical Intelligence Module"]
        direction TB
        DOC_UP["Document Upload API"]
        EXTRACT["Extraction Worker\n(Hangfire + RAG pipeline)"]
        PROFILE["360 Profile Materialiser"]
        CONFLICT["Conflict Detector\n(rule engine + AI description)"]
        CODING["Coding Suggestion Service\n(RAG — ICD-10/CPT)"]
    end

    subgraph AI_INFRA["AI Infrastructure"]
        direction TB
        PSEUDO["PHI Pseudonymisation Service"]
        SK["Semantic Kernel\n(RAG + Tool Calling)"]
        CB["Circuit Breaker\n(Polly)"]
        EMBED["Embedding Service\n(text-embedding-3-small)"]
    end

    subgraph DATA["Data Layer"]
        direction TB
        PG[("PostgreSQL 16\n+ pgvector")]
        REDIS[("Redis\n(Upstash — sessions/cache)")]
        AUDIT_DB[("Audit Log Table\n(append-only, INSERT-only grant)")]
    end

    PB & SD & AM --> AUTH
    AUTH --> AUDIT_MW
    AUDIT_MW --> SCHED & INTAKE & NOTIFY & CLINICAL
    SCHED --> SS & WS
    SWAP -.->|"background job"| SS
    INTAKE --> MF & AI_INTAKE & INS
    AI_INTAKE --> PSEUDO --> SK --> CB
    CODING --> PSEUDO
    EXTRACT --> EMBED --> PG
    SK --> EMBED
    CLINICAL --> DOC_UP & EXTRACT & PROFILE & CONFLICT & CODING
    NOTIFY --> NQ --> EMAIL & SMS & CAL & PDF
    SS & WS & MF & INS & DOC_UP & EXTRACT & PROFILE & CONFLICT & CODING --> PG
    AUTH --> REDIS
    AUDIT_MW --> AUDIT_DB
    CB --> OpenAI_EXT[/"OpenAI API"/]
```

---

### Deployment Architecture Diagram

```plantuml
@startuml DeploymentArchitecture
skinparam node {
  BackgroundColor #EFF3FB
  BorderColor #4A90D9
}
skinparam database {
  BackgroundColor #E8F5E9
  BorderColor #43A047
}
skinparam cloud {
  BackgroundColor #FCE4EC
  BorderColor #E91E63
}
skinparam rectangle {
  BackgroundColor #FFFDE7
  BorderColor #F5A623
}

title Deployment Architecture — Phase 1 (Free-Tier / Self-Hosted Containers)

left to right direction

cloud "User Devices" as Devices {
  node "Browser\n(Patient / Staff / Admin)" as Browser
}

rectangle "Railway / Render\n(Free-Tier PaaS Hosting)" as PaaS {

  node "Docker Container: Frontend\n(Next.js 14)" as FE_NODE {
    [Next.js SSR/CSR App]
  }

  node "Docker Container: Backend\n(ASP.NET Core 9)" as BE_NODE {
    [ASP.NET Core API]
    [Hangfire Server\n(background jobs)]
    [Semantic Kernel\n(AI orchestration)]
    [PHI Pseudonymisation Service]
    [Polly Circuit Breakers]
  }

  node "Docker Container: PostgreSQL 16\n+ pgvector" as DB_NODE {
    database "propeliq_db\n(relational + vector)" as PG_DB
    database "audit_log\n(append-only partition)" as AUDIT_PART
  }

  node "Upstash Redis\n(Free Managed)" as REDIS_NODE {
    database "session-store\nslot-cache" as REDIS_DB
  }
}

cloud "External SaaS (Free Tier)" as SaaS {
  node "SendGrid" as SG
  node "Twilio" as TW
  node "Google Calendar API" as GC
  node "Microsoft Graph API" as MSG
  node "OpenAI API\n(GPT-4o + text-embedding-3-small)" as OAI
}

Browser --> FE_NODE : HTTPS (TLS 1.2+)
FE_NODE --> BE_NODE : HTTPS / REST API
BE_NODE --> DB_NODE : PostgreSQL protocol\n(TLS in transit)
BE_NODE --> REDIS_NODE : TLS (Upstash Redis)
BE_NODE --> SG : HTTPS (email dispatch)
BE_NODE --> TW : HTTPS (SMS dispatch)
BE_NODE --> GC : HTTPS OAuth2
BE_NODE --> MSG : HTTPS OAuth2
BE_NODE --> OAI : HTTPS\n(pseudonymised prompts only)

note right of BE_NODE
  PHI never leaves BE_NODE raw.
  PHI pseudonymised before
  any call to OpenAI API.
end note

note bottom of DB_NODE
  AES-256 at-rest encryption.
  PITR enabled (5-min granularity).
  audit_log: INSERT-only service account.
end note
@enduml
```

#### Enhanced Deployment Details

| Component | Specification | Source |
|---|---|---|
| Frontend Container | Next.js 14, Node 20, Docker; served via PaaS reverse proxy (HTTPS) | NFR-001, TR-003 |
| Backend Container | ASP.NET Core 9, .NET 9, Docker; Hangfire server co-hosted | NFR-002, TR-001, TR-007 |
| PostgreSQL | v16 + pgvector 0.7+; encrypted at rest; PITR 5-min granularity; audit_log INSERT-only grant | DR-001–DR-009, NFR-003 |
| Redis | Upstash free tier; TLS; used for distributed session store and slot-availability cache (TTL-aligned to 15-min timeout) | NFR-006, TR-005 |
| Network | All traffic over TLS 1.2+; no unencrypted inter-service communication | NFR-003 |
| Security | JWT (15-min access token) + HttpOnly refresh cookie; RBAC policy middleware; PHI pseudonymisation before AI calls | NFR-005, NFR-006, AIR-S01 |
| Monitoring | OpenTelemetry SDK → Seq (self-hosted, free) for structured log correlation; health check endpoint `/health` | NFR-002 |

---

### Data Flow Diagram

```plantuml
@startuml DataFlow
skinparam rectangle {
  BackgroundColor #EFF3FB
  BorderColor #4A90D9
}
skinparam database {
  BackgroundColor #E8F5E9
  BorderColor #43A047
}
skinparam cloud {
  BackgroundColor #FCE4EC
  BorderColor #E91E63
}
skinparam process {
  BackgroundColor #FFF8E1
  BorderColor #F5A623
}

title Data Flow Diagram — Level 1

left to right direction

actor "Patient" as Patient
actor "Staff" as Staff
actor "Admin" as Admin

rectangle "Booking & Intake Flow" as BIF {
  process "1. Slot Search &\nAvailability Check" as P1
  process "2. Appointment\nReservation (OCC)" as P2
  process "3. Intake Collection\n(AI / Manual)" as P3
  process "4. Insurance\nPre-Check" as P4
}

rectangle "Notification & Calendar Flow" as NCF {
  process "5. Confirmation\nEmail + PDF" as P5
  process "6. Reminder\nScheduler (Hangfire)" as P6
  process "7. Calendar\nSync" as P7
}

rectangle "Clinical Intelligence Flow" as CIF {
  process "8. Document\nUpload + Virus Check" as P8
  process "9. PHI\nPseudonymisation" as P9
  process "10. RAG Extraction\n(Semantic Kernel)" as P10
  process "11. 360 Profile\nMaterialisation" as P11
  process "12. Conflict\nDetection" as P12
  process "13. ICD-10/CPT\nSuggestion (RAG)" as P13
  process "14. Human\nVerification Gate" as P14
}

database "PostgreSQL 16\n+ pgvector" as PG
database "Redis\n(Upstash)" as Redis
cloud "OpenAI API" as OpenAI
cloud "SendGrid / Twilio" as Notify
cloud "Google / Outlook" as Calendar

Patient --> P1 : search criteria\n(provider/location/date)
P1 --> Redis : slot availability cache read/write
P1 --> PG : query available slots
P1 --> Patient : slot list
Patient --> P2 : slot selection
P2 --> PG : optimistic update (rowVersion check)
P2 --> P3 : booking context
Patient --> P3 : intake responses
P3 --> P4 : insurance name + policy ID
P4 --> PG : in-memory check vs InsuranceRecord
P4 --> P3 : pre-check result
P3 --> PG : persist IntakeData (DRAFT → SUBMITTED)
P2 --> P5 : confirmed booking event
P5 --> PG : persist Notification record
P5 --> Notify : dispatch confirmation email + PDF attachment
P2 --> P6 : schedule reminder jobs
P6 --> PG : persist Notification queue
P6 --> Notify : send email / SMS (with retry + fallback)
P2 --> P7 : calendar sync request
P7 --> Calendar : create/update event (OAuth2)
P7 --> PG : persist CalendarSync status

Patient --> P8 : upload clinical document (PDF/DOCX/image)
P8 --> PG : persist ClinicalDocument metadata (PENDING)
P8 --> P9 : raw document content + patient context
P9 --> P10 : pseudonymised document chunks
P10 --> OpenAI : embedding + extraction prompt
OpenAI --> P10 : extracted structured data + embeddings
P10 --> PG : persist ExtractedDataPoint; store vectors via pgvector
P10 --> P11 : extracted data points
P11 --> PG : update PatientProfile360 (JSONB consolidation)
P11 --> P12 : consolidated profile delta
P12 --> PG : persist ConflictRecord (Open)
P12 --> Staff : high-priority conflict alert
Staff --> P12 : review and resolve conflict
P12 --> PG : update ConflictRecord (Resolved) + AuditLog

Staff --> P13 : open coding workspace
P13 --> PG : read PatientProfile360
P13 --> P9 : patient context
P9 --> OpenAI : pseudonymised coding prompt
OpenAI --> P13 : ICD-10/CPT suggestions + evidence
P13 --> P14 : suggestions in staging (Proposed)
Staff --> P14 : review/edit/approve codes
P14 --> PG : persist CodingSuggestion (Approved) + AuditLog

Admin --> PG : read audit logs, manage users, configure policies
@enduml
```

---

### Logical Data Model (ERD)

```mermaid
erDiagram
    USER {
        uuid id PK
        string email UK
        string passwordHash
        enum role "Patient|Staff|Admin"
        boolean isActive
        timestamp createdAt
        timestamp lastLoginAt
    }
    PATIENT_PROFILE {
        uuid id PK
        uuid userId FK
        date dateOfBirth
        string gender
        string preferredLanguage
        string insuranceId
        string insuranceName
        string emergencyContact
    }
    PROVIDER {
        uuid id PK
        string name
        string specialization
        uuid locationId FK
    }
    LOCATION {
        uuid id PK
        string name
        string address
        string timezone
    }
    SCHEDULE_TEMPLATE {
        uuid id PK
        uuid providerId FK
        uuid locationId FK
        int dayOfWeek
        time startTime
        time endTime
        int slotDurationMinutes
        int capacity
    }
    SLOT {
        uuid id PK
        uuid scheduleTemplateId FK
        timestamp startDateTime
        timestamp endDateTime
        enum status "Available|Booked|Blocked|Released"
        int rowVersion
    }
    APPOINTMENT {
        uuid id PK
        uuid patientId FK
        uuid providerId FK
        uuid slotId FK
        uuid preferredSlotId FK
        uuid intakeDataId FK
        enum status "Pending|Confirmed|Cancelled|Completed"
        timestamp createdAt
        timestamp updatedAt
    }
    WAITLIST_ENTRY {
        uuid id PK
        uuid patientId FK
        jsonb preferredSlotCriteria
        uuid fallbackAppointmentId FK
        enum status "Active|Fulfilled|Expired"
        timestamp createdAt
    }
    INTAKE_DATA {
        uuid id PK
        uuid appointmentId FK
        enum mode "AI|Manual"
        jsonb responses
        enum status "Draft|Submitted|Confirmed"
        timestamp submittedAt
    }
    INSURANCE_RECORD {
        uuid id PK
        string insuranceName
        string policyIdPattern
    }
    CLINICAL_DOCUMENT {
        uuid id PK
        uuid patientId FK
        uuid uploadedByUserId FK
        string fileName
        int fileSizeBytes
        string mimeType
        string storagePath
        enum extractionStatus "Pending|Processing|Completed|Failed"
        timestamp uploadedAt
    }
    EXTRACTED_DATA_POINT {
        uuid id PK
        uuid documentId FK
        enum category "Medication|Diagnosis|Allergy|Lab|Procedure|Demographics"
        string key
        string value
        float confidence
        string extractionModelVersion
    }
    PATIENT_PROFILE_360 {
        uuid id PK
        uuid patientId FK
        jsonb consolidatedData
        timestamp lastComputedAt
    }
    CONFLICT_RECORD {
        uuid id PK
        uuid patientId FK
        string conflictType
        uuid[] sourceDocumentIds
        string description
        enum severity "Low|Medium|High|Critical"
        enum status "Open|Resolved"
        uuid reviewedByUserId FK
        timestamp resolvedAt
    }
    CODING_SUGGESTION {
        uuid id PK
        uuid patientId FK
        uuid encounterId
        jsonb icd10Codes
        jsonb cptCodes
        jsonb evidenceLinks
        enum status "Proposed|Approved|Rejected"
        uuid reviewedByUserId FK
        timestamp generatedAt
        timestamp resolvedAt
    }
    AUDIT_LOG {
        uuid id PK
        uuid userId
        string action
        string resourceType
        uuid resourceId
        string ipAddress
        string userAgent
        timestamp timestamp
        jsonb additionalContext
    }
    NOTIFICATION {
        uuid id PK
        uuid appointmentId FK
        enum channel "Email|SMS"
        enum type "Confirmation|Reminder|SwapAlert"
        enum status "Queued|Sent|Failed"
        timestamp sentAt
        int retryCount
        timestamp lastAttemptAt
    }
    CALENDAR_SYNC {
        uuid id PK
        uuid appointmentId FK
        enum provider "Google|Outlook"
        string externalEventId
        enum status "Synced|Failed|OutOfSync"
        timestamp syncedAt
    }

    USER ||--o| PATIENT_PROFILE : "has PHI profile"
    PATIENT_PROFILE ||--o{ APPOINTMENT : "books"
    PATIENT_PROFILE ||--o{ WAITLIST_ENTRY : "queued in"
    PATIENT_PROFILE ||--o{ CLINICAL_DOCUMENT : "uploads"
    PATIENT_PROFILE ||--o| PATIENT_PROFILE_360 : "aggregated into"
    PATIENT_PROFILE ||--o{ CONFLICT_RECORD : "has conflicts"
    PATIENT_PROFILE ||--o{ CODING_SUGGESTION : "coded for"
    PROVIDER ||--o{ APPOINTMENT : "assigned to"
    PROVIDER }o--|| LOCATION : "at"
    SCHEDULE_TEMPLATE }o--|| PROVIDER : "for"
    SCHEDULE_TEMPLATE }o--|| LOCATION : "at"
    SCHEDULE_TEMPLATE ||--o{ SLOT : "generates"
    SLOT ||--o| APPOINTMENT : "reserved by"
    APPOINTMENT ||--o| INTAKE_DATA : "has"
    APPOINTMENT ||--o{ NOTIFICATION : "triggers"
    APPOINTMENT ||--o{ CALENDAR_SYNC : "synced via"
    WAITLIST_ENTRY }o--o| APPOINTMENT : "fallback"
    CLINICAL_DOCUMENT ||--o{ EXTRACTED_DATA_POINT : "produces"
```

---

### AI RAG Pipeline Diagram

```mermaid
flowchart TD
    subgraph INGEST["Document Ingestion Pipeline (Async — Hangfire Worker)"]
        direction TB
        A["Patient Uploads Document\n(PDF / DOCX / Image)"] --> B["Store ClinicalDocument\nMetadata → PostgreSQL\n(status: Pending)"]
        B --> C["Hangfire Job Enqueued"]
        C --> D["Virus / MIME Type Check"]
        D --> E["OCR / Text Extraction\n(for scanned images)"]
        E --> F["PHI Pseudonymisation\n(PII tokens → UUID map, server-side)"]
        F --> G["Chunking\n(512 tokens, 20% overlap,\nrespect section boundaries)"]
        G --> H["Embedding\n(text-embedding-3-small\n→ 1536-dim vectors)"]
        H --> I["Store Vectors\n(pgvector — cosine index)"]
        I --> J["Store ExtractedDataPoint\n(confidence + model version)"]
        J --> K["Update ClinicalDocument\n(status: Completed)"]
        K --> L["Trigger 360 Profile\nMaterialisation"]
    end

    subgraph QUERY["Query Runtime (Synchronous — per request)"]
        direction TB
        M["Staff / AI Intake Request\nor Coding Workspace Open"] --> N["Build Query Embedding\n(text-embedding-3-small)"]
        N --> O["ACL-Scoped Vector Search\n(pgvector cosine ≥ 0.75,\ntop-5 chunks, patient-scoped)"]
        O --> P["MMR Re-Ranking\n(reduce redundancy)"]
        P --> Q["PHI Pseudonymisation\n(same token map applied\nto assembled context)"]
        Q --> R["Token Budget Enforcement\n(≤ 8000 tokens extraction\n≤ 4000 tokens coding)"]
        R --> S["LLM Prompt Construction\n(Semantic Kernel template)"]
        S --> T{"Circuit Breaker\n(Polly)"}
        T -->|"Open"| U["OpenAI GPT-4o\n(completion)"]
        T -->|"Broken"| V["Degrade to\nManual Review Workflow"]
        U --> W["JSON Schema Validation\n(System.Text.Json ≥ 99% valid)"]
        W -->|"Invalid"| X["Retry with schema-fix prompt\n(max 1 retry)"]
        W -->|"Valid"| Y["De-pseudonymise Output\n(map UUID tokens → PHI)"]
        X --> W
        Y --> Z["Stage Output\n(CodingSuggestion: Proposed\nor ExtractedDataPoint)"]
        Z --> AA["Audit Log\n(pseudonymised prompt +\nraw response + model version)"]
        AA --> AB["Staff Human Review Gate\n→ Approve / Reject"]
        AB --> AC["Persist to Authoritative Record\n(only after human approval)"]
    end

    INGEST --> QUERY
```

---

### Use Case Sequence Diagrams

#### UC-001: Patient Books Appointment With Flexible Intake

**Source**: [spec.md — UC-001](.propel/context/docs/spec.md)

```mermaid
sequenceDiagram
    participant P as Patient
    participant FE as Frontend (Next.js)
    participant API as Booking API
    participant SCHED as Slot Service
    participant REDIS as Redis Cache
    participant INTAKE as Intake Service
    participant INS as Insurance Pre-Check
    participant AI as AI Intake (Semantic Kernel)
    participant DB as PostgreSQL

    Note over P,DB: UC-001 — Patient Books Appointment With Flexible Intake

    P->>FE: Open booking portal, enter search criteria (provider/location/date)
    FE->>API: GET /api/v1/slots?provider=&location=&date=
    API->>REDIS: Check slot availability cache (TTL-keyed)
    alt Cache HIT
        REDIS-->>API: Cached slot list
    else Cache MISS
        API->>SCHED: QueryAvailableSlots(criteria)
        SCHED->>DB: SELECT slots WHERE status=Available AND criteria match
        DB-->>SCHED: Slot rows
        SCHED-->>API: Available slot list
        API->>REDIS: Write cache (short TTL)
    end
    API-->>FE: Slot list with provider/time details
    FE-->>P: Display available slots

    P->>FE: Select slot + choose intake mode (AI or Manual)
    FE->>API: POST /api/v1/appointments (slotId, intakeMode)
    API->>SCHED: ReserveSlot(slotId, rowVersion)
    SCHED->>DB: UPDATE slots SET status=Booked WHERE id=slotId AND rowVersion=N
    alt rowVersion mismatch (concurrent booking)
        DB-->>SCHED: 0 rows affected
        SCHED-->>API: ConcurrencyConflict
        API-->>FE: HTTP 409 — slot taken, refresh and retry
        FE-->>P: "Slot no longer available" — show updated list
    else Reservation successful
        DB-->>SCHED: 1 row updated (rowVersion+1)
        SCHED-->>API: SlotReserved
        API->>DB: INSERT Appointment (status=Pending)
        API->>DB: INSERT IntakeData (mode=AI|Manual, status=Draft)
        API-->>FE: appointmentId, intakeSessionToken
    end

    alt Intake mode = AI
        P->>FE: Respond to AI conversational prompts
        FE->>API: POST /api/v1/intake/ai (message, sessionToken)
        API->>AI: ProcessMessage(message, existingResponses)
        AI-->>API: Next question or structured field extraction
        API-->>FE: AI response / updated form fields
        loop Until all required fields filled
            P->>FE: Provide next response
            FE->>API: POST /api/v1/intake/ai
            API->>AI: ProcessMessage
            AI-->>API: Field updates
            API-->>FE: Updated fields
        end
    else Intake mode = Manual
        P->>FE: Fill manual intake form fields
        FE->>API: PATCH /api/v1/intake (appointmentId, responses)
        API->>DB: UPDATE IntakeData (responses JSONB, status=Draft)
        API-->>FE: Saved
    end

    P->>FE: Review intake summary, optionally edit
    FE->>API: PATCH /api/v1/intake (updated responses)
    API->>DB: UPDATE IntakeData responses

    FE->>API: POST /api/v1/intake/submit (appointmentId)
    API->>INS: CheckInsurance(insuranceName, policyId)
    INS->>DB: Query InsuranceRecord (in-memory lookup)
    DB-->>INS: Match result
    INS-->>API: PreCheckResult (valid/invalid/unknown)
    API->>DB: UPDATE IntakeData status=Submitted
    API->>DB: UPDATE Appointment status=Confirmed
    API->>DB: INSERT AuditLog (BookingConfirmed, patientId, slotId)
    API-->>FE: Booking confirmed, appointmentId
    FE-->>P: Confirmation screen

    Note over API,DB: AppointmentConfirmed domain event triggers Notification + PDF + Calendar workers
```

---

#### UC-002: Preferred Slot Swap Automation

**Source**: [spec.md — UC-002](.propel/context/docs/spec.md)

```mermaid
sequenceDiagram
    participant P as Patient
    participant FE as Frontend
    participant API as Booking API
    participant SCHED as Slot Service
    participant WS as Waitlist Service
    participant SWAP as Swap Job (Hangfire)
    participant NOTIFY as Notification Service
    participant DB as PostgreSQL

    Note over P,DB: UC-002 — Preferred Slot Swap Automation

    P->>FE: Book fallback slot AND flag a preferred (currently unavailable) slot
    FE->>API: POST /api/v1/appointments (fallbackSlotId, preferredSlotId)
    API->>SCHED: ReserveSlot(fallbackSlotId, rowVersion)
    SCHED->>DB: UPDATE Slot status=Booked (fallback)
    DB-->>SCHED: Confirmed
    SCHED-->>API: FallbackReserved
    API->>DB: INSERT Appointment (slotId=fallback, preferredSlotId=preferred, status=Confirmed)
    API->>WS: RegisterSwapPreference(patientId, preferredSlotId, fallbackAppointmentId)
    WS->>DB: INSERT WaitlistEntry (preferredSlotCriteria, fallbackAppointmentId, status=Active)
    API-->>FE: Booking confirmed with swap preference recorded
    FE-->>P: Confirmation — "You are #N on waitlist for preferred slot"

    Note over SWAP,DB: Background — Hangfire recurring job monitors preferred slots

    loop Preferred slot monitor (scheduled interval)
        SWAP->>DB: SELECT slots WHERE id IN (active preferred slot IDs) AND status=Available
        alt Preferred slot became available
            SWAP->>SCHED: AttemptSwap(preferredSlotId, fallbackSlotId, patientId)
            SCHED->>DB: BEGIN TRANSACTION
            SCHED->>DB: UPDATE Slot SET status=Booked WHERE id=preferredSlotId AND status=Available AND rowVersion=N
            alt preferredSlot concurrency conflict
                DB-->>SCHED: 0 rows — another patient grabbed it
                SCHED->>DB: ROLLBACK
                SCHED-->>SWAP: SwapFailed (retry later or alert staff)
            else Swap succeeds
                SCHED->>DB: UPDATE Slot SET status=Released WHERE id=fallbackSlotId
                SCHED->>DB: UPDATE Appointment SET slotId=preferredSlotId, updatedAt=now()
                SCHED->>DB: UPDATE WaitlistEntry SET status=Fulfilled
                SCHED->>DB: INSERT AuditLog (SlotSwapped, patientId)
                SCHED->>DB: COMMIT
                DB-->>SCHED: OK
                SCHED-->>SWAP: SwapSucceeded
                SWAP->>NOTIFY: SendSwapAlert(patientId, newSlot)
                NOTIFY->>DB: INSERT Notification (type=SwapAlert, channel=Email)
                NOTIFY-->>P: Email — "Your appointment moved to preferred slot [date/time]"
            end
        else No preferred slot available yet
            SWAP-->>SWAP: No action — continue monitoring
        end
    end

    alt Preferred slot never opens before appointment date
        SWAP->>DB: UPDATE WaitlistEntry SET status=Expired WHERE appointmentDate passed
        Note over P: Original fallback appointment remains unchanged
    end
```

---

#### UC-003: Reminder and Calendar Synchronization

**Source**: [spec.md — UC-003](.propel/context/docs/spec.md)

```mermaid
sequenceDiagram
    participant API as Booking API
    participant HANG as Hangfire Scheduler
    participant NOTIFY as Notification Service
    participant EMAIL as SendGrid
    participant SMS as Twilio
    participant CAL as Calendar Sync Service
    participant GCAL as Google Calendar API
    participant MS as Microsoft Graph API
    participant DB as PostgreSQL

    Note over API,DB: UC-003 — Reminder and Calendar Synchronization

    Note over API,HANG: Triggered by AppointmentConfirmed domain event

    API->>HANG: Enqueue ReminderJob(appointmentId, patientId, appointmentDateTime)
    HANG->>DB: Persist job record

    Note over HANG,DB: Reminder dispatch (runs on configured schedule — e.g., 24h and 2h before appointment)

    HANG->>NOTIFY: DispatchReminder(appointmentId, channel=Email)
    NOTIFY->>DB: INSERT Notification (type=Reminder, channel=Email, status=Queued)
    NOTIFY->>EMAIL: POST /mail/send (confirmation/reminder content)
    alt Email delivery success
        EMAIL-->>NOTIFY: 202 Accepted
        NOTIFY->>DB: UPDATE Notification status=Sent, sentAt=now()
    else Email delivery failure
        EMAIL-->>NOTIFY: 4xx/5xx
        NOTIFY->>NOTIFY: Increment retryCount (max 3)
        alt retryCount < 3
            NOTIFY->>EMAIL: Retry send
        else retryCount = 3
            NOTIFY->>DB: UPDATE Notification status=Failed
            NOTIFY->>DB: INSERT AuditLog (NotificationFailed, appointmentId)
        end
    end

    HANG->>NOTIFY: DispatchReminder(appointmentId, channel=SMS)
    NOTIFY->>SMS: POST (Twilio messages API)
    alt SMS delivery success
        SMS-->>NOTIFY: 201 Created
        NOTIFY->>DB: UPDATE Notification status=Sent
    else SMS delivery failure
        SMS-->>NOTIFY: Error
        NOTIFY->>NOTIFY: Retry up to 3 times
        alt All SMS retries exhausted
            NOTIFY->>DB: UPDATE Notification status=Failed
            Note over NOTIFY: Automatic fallback — email already dispatched above
        end
    end

    Note over API,GCAL: Calendar sync — triggered by AppointmentConfirmed event

    API->>CAL: SyncCalendarEvent(appointmentId, patient.calendarProvider)
    alt Google Calendar
        CAL->>GCAL: POST /calendars/primary/events (OAuth2)
        alt Sync success
            GCAL-->>CAL: event.id
            CAL->>DB: UPDATE CalendarSync status=Synced, externalEventId=event.id
        else API error
            GCAL-->>CAL: Error
            CAL->>HANG: Enqueue CalendarRetryJob (exponential backoff)
            CAL->>DB: UPDATE CalendarSync status=Failed
            CAL->>DB: INSERT AuditLog (CalendarSyncFailed, appointmentId)
        end
    else Outlook Calendar
        CAL->>MS: POST /me/events (Microsoft Graph OAuth2)
        alt Sync success
            MS-->>CAL: event.id
            CAL->>DB: UPDATE CalendarSync status=Synced
        else API error
            MS-->>CAL: Error
            CAL->>HANG: Enqueue CalendarRetryJob
            CAL->>DB: UPDATE CalendarSync status=Failed
        end
    end
```

---

#### UC-004: Staff Handles Walk-In and Queue

**Source**: [spec.md — UC-004](.propel/context/docs/spec.md)

```mermaid
sequenceDiagram
    participant S as Staff
    participant FE as Staff Dashboard (Next.js)
    participant API as Staff API
    participant SCHED as Slot Service
    participant USR as User Service
    participant QUEUE as Queue Service
    participant DB as PostgreSQL

    Note over S,DB: UC-004 — Staff Handles Walk-In and Queue

    S->>FE: Open same-day queue panel
    FE->>API: GET /api/v1/queue/today
    API->>DB: SELECT appointments WHERE date=today AND (status=Pending|Confirmed|WalkIn) ORDER BY queuePosition
    DB-->>API: Queue entries
    API-->>FE: Queue list with patient details
    FE-->>S: Display same-day queue

    S->>FE: Register walk-in patient
    FE->>API: POST /api/v1/walkin (patientDetails, createAccount?)
    alt Existing patient found (identity match)
        API->>DB: SELECT users WHERE email=patientDetails.email OR (name + DOB match)
        DB-->>API: ExistingUser record
        API->>DB: INSERT Appointment (patientId=existingId, type=WalkIn, status=Pending)
    else New patient — create account
        alt createAccount = true
            API->>USR: CreateUser(patientDetails)
            USR->>DB: INSERT User (role=Patient, isActive=true)
            USR->>DB: INSERT PatientProfile (PHI fields)
            USR-->>API: newUserId
        else createAccount = false (anonymous walk-in)
            API->>DB: INSERT PatientProfile (temporary record, noAccount=true)
        end
        API->>DB: INSERT Appointment (type=WalkIn, status=Pending)
    end

    API->>SCHED: AssignSameDaySlot(appointmentId)
    SCHED->>DB: SELECT slots WHERE date=today AND status=Available LIMIT 1 FOR UPDATE SKIP LOCKED
    alt Same-day slot available
        DB-->>SCHED: Slot
        SCHED->>DB: UPDATE Slot status=Booked
        SCHED->>DB: UPDATE Appointment slotId=slot.id, queuePosition=N
        SCHED-->>API: SlotAssigned
    else No same-day capacity
        SCHED->>QUEUE: PlaceOnOverflowWaitlist(appointmentId)
        QUEUE->>DB: UPDATE Appointment status=OverflowWaiting
        SCHED-->>API: AddedToOverflowWaitlist
    end

    API->>DB: INSERT AuditLog (WalkInRegistered, staffId, patientId)
    API-->>FE: Walk-in registered — queue position / overflow status
    FE-->>S: Confirmation with queue position

    Note over S,DB: Mark patient as arrived

    S->>FE: Mark patient as arrived (patientId / appointmentId)
    FE->>API: PATCH /api/v1/appointments/{id}/arrive
    API->>DB: UPDATE Appointment status=Arrived, arrivedAt=now()
    API->>DB: INSERT AuditLog (PatientArrived, staffId, appointmentId)
    API-->>FE: Status updated
    FE-->>S: Queue updated — patient marked Arrived
```

---

#### UC-005: Clinical Document Aggregation and Conflict Review

**Source**: [spec.md — UC-005](.propel/context/docs/spec.md)

```mermaid
sequenceDiagram
    participant P as Patient
    participant S as Staff
    participant FE as Frontend
    participant API as Clinical API
    participant PSEUDO as PHI Pseudonymisation Service
    participant HANG as Hangfire Worker
    participant SK as Semantic Kernel (RAG)
    participant OAI as OpenAI API
    participant PG as PostgreSQL (+ pgvector)
    participant AUDIT as Audit Log

    Note over P,AUDIT: UC-005 — Clinical Document Aggregation and Conflict Review

    P->>FE: Upload clinical document (PDF/DOCX/image)
    FE->>API: POST /api/v1/patients/{id}/documents (multipart file)
    API->>API: MIME type validation + size check
    API->>PG: INSERT ClinicalDocument (status=Pending, metadata)
    API-->>FE: documentId — processing started
    API->>HANG: Enqueue ExtractionJob(documentId)

    Note over HANG,PG: Async extraction worker

    HANG->>PG: UPDATE ClinicalDocument status=Processing
    HANG->>HANG: OCR if image; text extraction if PDF/DOCX
    HANG->>PSEUDO: Pseudonymise(rawText, patientId)
    PSEUDO-->>HANG: pseudonymisedChunks + tokenMap (stored server-side)
    HANG->>HANG: Chunk text (512 tokens, 20% overlap)

    loop For each chunk
        HANG->>OAI: POST /embeddings (text-embedding-3-small, pseudonymised chunk)
        OAI-->>HANG: embedding vector (1536 dim)
        HANG->>PG: INSERT vector via pgvector
    end

    HANG->>SK: ExtractStructuredData(chunks, contextPrompt)
    SK->>OAI: Completion request (GPT-4o, pseudonymised, ≤8000 tokens)
    OAI-->>SK: Structured JSON (medications, diagnoses, allergies, etc.)
    SK->>SK: JSON schema validation (≥99% validity rule)
    alt Schema valid
        SK->>PSEUDO: De-pseudonymise(extractedData, tokenMap)
        PSEUDO-->>SK: PHI-restored structured data
        SK-->>HANG: ExtractedDataPoints (with confidence scores)
        loop For each data point
            HANG->>PG: INSERT ExtractedDataPoint (confidence, modelVersion)
        end
        HANG->>PG: UPDATE ClinicalDocument status=Completed
    else Schema invalid (retry once)
        SK->>OAI: Retry with schema-fix prompt
        OAI-->>SK: Corrected JSON
        SK->>SK: Re-validate
        SK-->>HANG: ExtractedDataPoints or ExtractionFailed
    end

    HANG->>PG: Materialise PatientProfile360 (merge + deduplicate)
    HANG->>HANG: Run conflict detection rules (medication contradictions, duplicate diagnoses)
    alt Conflict(s) detected
        HANG->>PG: INSERT ConflictRecord (severity, description, Open)
        alt severity = Critical
            HANG->>API: RaiseHighPriorityAlert(staffId, patientId, conflictId)
            API-->>S: Real-time alert — "Critical conflict detected for patient X"
        end
    end
    HANG->>AUDIT: INSERT AuditLog (DocumentExtracted, patientId, documentId)
    HANG-->>API: Extraction complete (status callback)

    Note over S,PG: Staff reviews conflicts

    S->>FE: Open patient profile — conflict panel
    FE->>API: GET /api/v1/patients/{id}/conflicts?status=Open
    API->>PG: SELECT ConflictRecord WHERE patientId AND status=Open
    PG-->>API: Open conflict list with source evidence
    API-->>FE: Conflicts with source document links
    FE-->>S: Conflict list with evidence

    S->>FE: Review conflict, accept resolution or override
    FE->>API: PATCH /api/v1/conflicts/{id}/resolve (resolution, reviewNote)
    API->>PG: UPDATE ConflictRecord status=Resolved, reviewedByUserId, resolvedAt
    API->>AUDIT: INSERT AuditLog (ConflictResolved, staffId, conflictId)
    API-->>FE: Resolved
    FE-->>S: Conflict marked resolved
```

---

#### UC-006: Coding Suggestion and Human Validation

**Source**: [spec.md — UC-006](.propel/context/docs/spec.md)

```mermaid
sequenceDiagram
    participant S as Staff
    participant FE as Staff Dashboard
    participant API as Coding API
    participant PSEUDO as PHI Pseudonymisation Service
    participant SK as Semantic Kernel (RAG)
    participant PG as PostgreSQL (+ pgvector)
    participant OAI as OpenAI API
    participant CB as Circuit Breaker (Polly)
    participant AUDIT as Audit Log

    Note over S,AUDIT: UC-006 — Coding Suggestion and Human Validation

    S->>FE: Open coding workspace for patient encounter
    FE->>API: GET /api/v1/patients/{id}/profile360
    API->>PG: SELECT PatientProfile360.consolidatedData WHERE patientId
    PG-->>API: Consolidated patient context (JSONB)
    API-->>FE: Patient summary for coding context
    FE-->>S: Patient summary displayed

    S->>FE: Request ICD-10/CPT suggestions
    FE->>API: POST /api/v1/coding/suggest (patientId, encounterId)
    API->>PSEUDO: Pseudonymise(patientContext, patientId)
    PSEUDO-->>API: pseudonymisedContext + tokenMap

    API->>SK: GenerateCodingSuggestions(pseudonymisedContext)
    SK->>PG: Vector search (pgvector cosine ≥ 0.75, top-5 chunks, patient-scoped ACL filter)
    PG-->>SK: Relevant clinical context chunks
    SK->>SK: MMR re-ranking + token budget check (≤4000 tokens)
    SK->>CB: Call OpenAI (prompt with context + ICD-10/CPT instruction)
    CB->>OAI: POST /chat/completions (GPT-4o, structured output)
    alt OpenAI available
        OAI-->>CB: JSON response (icd10Codes, cptCodes, evidenceLinks)
        CB-->>SK: Raw completion
        SK->>SK: JSON schema validation
        alt Schema valid
            SK->>PSEUDO: De-pseudonymise(output, tokenMap)
            PSEUDO-->>SK: PHI-restored suggestions
            SK-->>API: Suggestions (codes + evidence)
            API->>PG: INSERT CodingSuggestion (status=Proposed, generatedAt=now())
            API->>AUDIT: INSERT AuditLog (CodingSuggestionGenerated, patientId, pseudonymisedPrompt, modelVersion)
            API-->>FE: Proposed codes with evidence links
            FE-->>S: ICD-10/CPT suggestions with evidence highlighted
        else Schema invalid
            SK->>CB: Retry with schema-fix prompt (once)
            CB->>OAI: Retry
            OAI-->>SK: Corrected response
            SK->>SK: Re-validate
            SK-->>API: Suggestions or SuggestionFailed
        end
    else Circuit open (OpenAI unavailable)
        CB-->>SK: CircuitOpenException
        SK-->>API: ModelUnavailable
        API->>PG: INSERT CodingSuggestion (status=PendingManual)
        API-->>FE: "AI unavailable — manual coding required"
        FE-->>S: Degraded mode — manual coding form shown
    end

    Note over S,PG: Staff reviews, edits, and approves

    S->>FE: Review each suggestion, edit code(s) if needed
    FE->>API: PATCH /api/v1/coding/{id} (editedCodes)
    API->>PG: UPDATE CodingSuggestion (icd10Codes / cptCodes updated)

    S->>FE: Approve final code set
    FE->>API: POST /api/v1/coding/{id}/approve (reviewNote)
    API->>PG: UPDATE CodingSuggestion status=Approved, reviewedByUserId, resolvedAt=now()
    API->>AUDIT: INSERT AuditLog (CodingApproved, staffId, patientId, encounterId)
    API-->>FE: Approved
    FE-->>S: Coding complete — codes persisted

    alt Staff rejects all suggestions
        S->>FE: Reject all suggestions
        FE->>API: POST /api/v1/coding/{id}/reject (rejectionReason)
        API->>PG: UPDATE CodingSuggestion status=Rejected
        API->>AUDIT: INSERT AuditLog (CodingRejected, staffId, patientId, rejectionReason)
        API-->>FE: Rejected — manual coding form
        Note over PG: Rejection feedback stored for model improvement pipeline
    end
```
