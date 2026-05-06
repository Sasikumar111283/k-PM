---
title: "Design Models – Unified Patient Access & Clinical Intelligence Platform"
version: "1.0"
date: "2026-05-06"
status: "Draft"
source: ".propel/context/docs/design.md, .propel/context/docs/spec.md"
---

# Design Modelling

## UML Models Overview

This document contains the complete set of UML architectural views and sequence diagrams for the Unified Patient Access & Clinical Intelligence Platform. The diagrams are derived from:

- **[spec.md](.propel/context/docs/spec.md)** — source of all use cases (UC-001 through UC-012), actors, and functional flows
- **[design.md](.propel/context/docs/design.md)** — source of architectural decisions, technology stack, domain entities (DR-001–DR-014), and AI requirements (AIR-XXX)

**Navigation Guide:**
1. **System Context** — understand the platform boundary and all external actors/systems
2. **Component Architecture** — understand the modular monolith structure and bounded contexts
3. **Deployment Architecture** — understand the IIS/Windows Services + Netlify hosting topology
4. **Data Flow Diagram** — understand how data moves through the booking and AI clinical pipelines
5. **Logical Data Model (ERD)** — understand all domain entities and their relationships
6. **AI Architecture** — understand the Hybrid NLP Pipeline + Local LLM pattern
7. **Sequence Diagrams (UC-001 to UC-012)** — understand the dynamic message flow for each use case

---

## Architectural Views

### System Context Diagram

```plantuml
@startuml System-Context
!define RECTANGLE class
skinparam rectangle {
  BackgroundColor #EEF2FF
  BorderColor #4F46E5
}
skinparam actor {
  BackgroundColor #FEF3C7
  BorderColor #D97706
}
skinparam database {
  BackgroundColor #D1FAE5
  BorderColor #059669
}
skinparam cloud {
  BackgroundColor #FEE2E2
  BorderColor #DC2626
}

title System Context – Unified Patient Access & Clinical Intelligence Platform

actor Patient
actor Staff
actor Admin

rectangle "Unified Patient Access & Clinical Intelligence Platform" as SYS {
  rectangle "Scheduling Module" as SCH
  rectangle "Clinical Intelligence Module" as CLI
  rectangle "User Management Module" as USR
  rectangle "Notification Module" as NOT
}

cloud "Google Calendar API\n(Free Tier)" as GCAL
cloud "Microsoft Graph API\n(Free Tier)" as MGRAPH
cloud "SMS Provider\n(Twilio / TextBelt Free)" as SMS
cloud "SMTP Email Server\n(Free Tier)" as SMTP
cloud "OpenFDA / RxNorm\n(Open Dataset)" as FDA

database "PostgreSQL 16\n+ pgvector" as DB
database "Upstash Redis\n(Cache)" as REDIS

Patient --> SYS : Book appointments\nComplete intake\nUpload documents\nView 360 profile
Staff --> SYS : Manage walk-ins\nQueue & check-in\nReview AI suggestions\nVerify clinical codes
Admin --> SYS : Manage users\nConfigure reminders\nView reports

SYS --> GCAL : Calendar sync\n(OAuth 2.0)
SYS --> MGRAPH : Calendar sync\n(OAuth 2.0)
SYS --> SMS : SMS reminders\n& swap alerts
SYS --> SMTP : Email confirmations\n& reminders
SYS --> FDA : Drug interaction\nlookup (batch, no PHI)

SYS --> DB : PHI storage\n(AES-256 encrypted)
SYS --> REDIS : Slot availability\ncache (30s TTL)
@enduml
```

---

### Component Architecture Diagram

```mermaid
graph TB
    subgraph "Frontend – React 18 SPA (Netlify/Vercel)"
        UI_BOOKING[Booking & Scheduling UI]
        UI_INTAKE[Patient Intake UI\nAI Chat + Manual Form]
        UI_CLINICAL[360° Patient View\n& Code Verification UI]
        UI_ADMIN[Admin Dashboard]
        UI_STAFF[Staff Queue &\nWalk-In UI]
    end

    subgraph "Backend – ASP.NET Core .NET 8 (IIS / Windows Services)"
        subgraph "UserManagement Module"
            AUTH[Auth & RBAC\nJWT + Identity]
            USER_SVC[User Service\nAdmin CRUD]
        end

        subgraph "Scheduling Module"
            BOOKING_SVC[Booking Service\nSlot Availability + Lock]
            SLOT_SVC[Slot Swap Service\nHangfire Background Job]
            WAITLIST_SVC[Waitlist Service]
            INSURANCE_SVC[Insurance Pre-Check\nDummy Record Validation]
            RISK_SVC[No-Show Risk Scoring\nRule Engine]
        end

        subgraph "Notification Module"
            NOTIF_SVC[Notification Service\nMailKit + SMS Adapter]
            CALENDAR_SVC[Calendar Sync Service\nGoogle + Microsoft Graph]
            PDF_SVC[PDF Generator\nQuestPDF]
        end

        subgraph "ClinicalIntelligence Module"
            DOC_SVC[Document Upload Service]
            AGG_SVC[360 View Aggregation Service]
            CONFLICT_SVC[Conflict Detection Service\nOpenFDA Lookup]
            CODE_SVC[Medical Code Verification Service\nTrust-First Workflow]
        end

        subgraph "Cross-Cutting"
            AUDIT[Audit Log Middleware\nAppend-Only]
            ENCRYPT[Data Protection API\nAES-256 Column Encryption]
            SERILOG[Serilog Structured Logging]
        end

        HANGFIRE[Hangfire Job Server\nSlot Swap / Reminders /\nDoc Processing Queue]
    end

    subgraph "NLP Sidecar – FastAPI Python 3.11"
        TIKA[Apache Tika\nPDF Text Extraction]
        OCR[Tesseract OCR\nScanned PDF Fallback]
        NLP[medspaCy + spaCy\nClinical NER]
        CLASSIFIER[Clinical BERT\nICD-10 / CPT Classifier]
        EMBEDDING[Sentence Embeddings\nfor pgvector Dedup]
    end

    subgraph "Local LLM – Ollama Runtime"
        LLM[Llama 3.1 8B / Mistral 7B\nConversational Intake NLU]
    end

    subgraph "Data Layer"
        PG[(PostgreSQL 16\n+ pgvector)]
        REDIS_CACHE[(Upstash Redis\nSlot Availability Cache)]
    end

    UI_BOOKING & UI_INTAKE & UI_CLINICAL & UI_ADMIN & UI_STAFF -->|HTTPS REST /api/v1/| AUTH
    AUTH --> BOOKING_SVC & USER_SVC & DOC_SVC & CODE_SVC
    BOOKING_SVC --> SLOT_SVC & WAITLIST_SVC & INSURANCE_SVC & RISK_SVC
    BOOKING_SVC --> REDIS_CACHE
    SLOT_SVC --> HANGFIRE
    HANGFIRE --> NOTIF_SVC & CALENDAR_SVC & DOC_SVC
    DOC_SVC --> HANGFIRE
    HANGFIRE -->|Internal HTTP| TIKA & OCR & NLP & CLASSIFIER & EMBEDDING
    AGG_SVC --> CONFLICT_SVC & CODE_SVC
    AUTH & BOOKING_SVC & DOC_SVC & CODE_SVC -->|Writes| AUDIT
    AUDIT & BOOKING_SVC & AGG_SVC & CODE_SVC --> PG
    ENCRYPT -.->|Wraps PHI writes| PG
    BOOKING_SVC --> PDF_SVC
    UI_INTAKE -->|Conversational Turns| LLM
```

---

### Deployment Architecture Diagram

```plantuml
@startuml Deployment-Architecture
!define NODE rectangle
skinparam defaultTextAlignment center
skinparam rectangle {
  BackgroundColor #EEF2FF
  BorderColor #4F46E5
  FontSize 12
}
skinparam node {
  BackgroundColor #FEF9C3
  BorderColor #CA8A04
}
skinparam database {
  BackgroundColor #D1FAE5
  BorderColor #059669
}
skinparam cloud {
  BackgroundColor #DBEAFE
  BorderColor #2563EB
}

title Deployment Architecture – Unified Patient Access & Clinical Intelligence Platform

left to right direction

cloud "CDN (Netlify / Vercel Free Tier)" as CDN {
  node "Static SPA Build\nReact 18 (dist/)" as SPA
}

node "Windows Server (IIS 10 / Windows Services)" as WIN {
  node "IIS Application Pool\n.NET 8 Runtime" as IIS {
    rectangle "ASP.NET Core API\n(UserMgmt | Scheduling |\nNotification | ClinicalIntelligence)" as API
    rectangle "Hangfire Server\n(Background Jobs)" as HF
    rectangle "QuestPDF | MailKit | Calendar SDK" as LIBS
  }
  node "Python 3.11 Process\n(Windows Service)" as PY {
    rectangle "FastAPI NLP Sidecar\n(Tika | Tesseract | spaCy | medspaCy | BERT)" as NLP_SVC
  }
  node "Ollama Runtime\n(Windows Service)" as OLLAMA {
    rectangle "Llama 3.1 8B / Mistral 7B\n(CPU / GPU)" as LLM_MODEL
  }
  node "Encrypted File Storage\n(Local Disk / Network Share)" as FILESYS
}

node "Database Server (PostgreSQL 16)" as DBSRV {
  database "Primary DB\n+ pgvector extension\n+ AuditLog (INSERT-only role)" as PG_DB
  database "Upstash Redis\n(Slot Availability Cache)" as REDIS
  database "Hangfire DB\n(Job Persistence)" as HF_DB
}

cloud "External Services" as EXT {
  rectangle "Google Calendar API\nMicrosoft Graph API" as CALAPI
  rectangle "SMTP Server\nSMS Provider (Free Tier)" as NOTIFAPI
  rectangle "OpenFDA / RxNorm\n(Drug Interaction Dataset)" as FDAAPI
}

CDN --> WIN : HTTPS (TLS 1.2+)\nAPI Calls /api/v1/
SPA ..> CDN : Served via CDN
API --> PG_DB : EF Core\n(encrypted PHI)
API --> REDIS : Slot cache\nread/write
HF --> HF_DB : Job persistence
HF --> NLP_SVC : Internal HTTP\n127.0.0.1:8001
HF --> LLM_MODEL : Ollama REST\n127.0.0.1:11434
API --> FILESYS : Encrypted\nDocument Storage
API --> CALAPI : OAuth 2.0\nCalendar Sync
API --> NOTIFAPI : Email / SMS\nDelivery
NLP_SVC --> FDAAPI : Drug lookup\n(no PHI)
@enduml
```

---

### Data Flow Diagram

```plantuml
@startuml Data-Flow
!define PROCESS rectangle
!define STORE database
skinparam rectangle {
  BackgroundColor #DBEAFE
  BorderColor #2563EB
}
skinparam database {
  BackgroundColor #D1FAE5
  BorderColor #059669
}
skinparam actor {
  BackgroundColor #FEF3C7
  BorderColor #D97706
}

title Data Flow Diagram – Booking & Clinical Intelligence Pipelines

actor Patient
actor Staff

' ========= BOOKING PIPELINE =========
rectangle "1. Authentication\n(JWT / RBAC)" as AUTH_P
rectangle "2. Slot Availability\nQuery (Redis Cache)" as SLOT_P
rectangle "3. Booking Record\nCreation (Optimistic Lock)" as BOOK_P
rectangle "4. Insurance\nPre-Check" as INS_P
rectangle "5. No-Show Risk\nScoring (Rule Engine)" as RISK_P
rectangle "6. Notification\nDispatch (Hangfire Job)" as NOTIF_P
rectangle "7. PDF Confirmation\nGeneration (QuestPDF)" as PDF_P
rectangle "8. Calendar Sync\n(Google / Outlook API)" as CAL_P

database "PostgreSQL\nUsers / Appointments\nSlots / AuditLog" as DB1
database "Upstash Redis\nSlot Cache" as CACHE
database "InsuranceRecord\n(Internal Dummy Set)" as INS_DB
database "NotificationLog" as NOTIF_DB

Patient --> AUTH_P : Credentials
AUTH_P --> SLOT_P : Authenticated Request
SLOT_P --> CACHE : Read Slot Availability
CACHE --> SLOT_P : Available Slots
SLOT_P --> DB1 : Cache Miss → DB Query
SLOT_P --> BOOK_P : Selected Slot + Preferences
BOOK_P --> INS_P : Insurance Name + MemberID
INS_P --> INS_DB : Lookup
INS_DB --> INS_P : Match Result
INS_P --> RISK_P : Insurance Status
BOOK_P --> RISK_P : Booking Data + History
RISK_P --> DB1 : Store Risk Score
BOOK_P --> DB1 : Write Appointment Record\n(RowVersion lock)
BOOK_P --> NOTIF_P : Trigger Notification Job
NOTIF_P --> PDF_P : Generate Confirmation PDF
NOTIF_P --> NOTIF_DB : Log Delivery Attempt
NOTIF_P --> CAL_P : Calendar Event Data

' ========= CLINICAL INTELLIGENCE PIPELINE =========
rectangle "9. Document Upload\n(Validation + Encrypt)" as UPLOAD_P
rectangle "10. Hangfire Queue\n(Document Processing)" as QUEUE_P
rectangle "11. Apache Tika\nText Extraction" as TIKA_P
rectangle "12. Tesseract OCR\n(Scanned PDF Fallback)" as OCR_P
rectangle "13. medspaCy / NLP\nClinical NER" as NLP_P
rectangle "14. pgvector\nSemantic Dedup" as DEDUP_P
rectangle "15. OpenFDA Lookup\nConflict Detection" as CONFLICT_P
rectangle "16. Clinical BERT\nICD-10 / CPT Classification" as CODE_P
rectangle "17. Trust-First UI\nStaff Verification" as VERIFY_P

database "ClinicalDocument\n(Encrypted Storage)" as DOC_DB
database "PatientClinicalDataPoint\n(360° View)" as DP_DB
database "ClinicalConflict" as CONFLICT_DB
database "MedicalCodeSuggestion" as CODE_DB
database "AuditLog\n(Append-Only)" as AUDIT_DB

Patient --> UPLOAD_P : PDF Clinical Document
Staff --> UPLOAD_P : PDF Clinical Document
UPLOAD_P --> DOC_DB : Encrypted File Storage
UPLOAD_P --> QUEUE_P : Enqueue Processing Job
QUEUE_P --> TIKA_P : Text-based PDF
QUEUE_P --> OCR_P : Scanned PDF
TIKA_P --> NLP_P : Extracted Text
OCR_P --> NLP_P : OCR Text
NLP_P --> DEDUP_P : Structured Data Points
DEDUP_P --> DP_DB : Store Unique Data Points
DEDUP_P --> CONFLICT_P : Aggregated Data
CONFLICT_P --> CONFLICT_DB : Store Detected Conflicts
CONFLICT_P --> CODE_P : Clinical Context
CODE_P --> CODE_DB : ICD-10 / CPT Suggestions\n(Pending Staff Review)
CODE_DB --> VERIFY_P : Suggestions + Source Citations
Staff --> VERIFY_P : Accept / Reject / Substitute
VERIFY_P --> CODE_DB : Update Staff Action
VERIFY_P --> AUDIT_DB : Log Code Review Event
AUTH_P --> AUDIT_DB : Log Every PHI Access
@enduml
```

---

### Logical Data Model (ERD)

```mermaid
erDiagram
    User {
        uuid UserId PK
        string Email "encrypted, unique"
        string PasswordHash
        string Role "Patient|Staff|Admin"
        bool IsActive
        datetime CreatedAt
        datetime LastLoginAt
        string FullName "encrypted PHI"
        string Phone "encrypted PHI"
        date DateOfBirth "encrypted PHI"
    }

    AppointmentSlot {
        uuid SlotId PK
        datetime StartDateTime
        datetime EndDateTime
        string Status "Available|Booked|Reserved"
        bytes RowVersion "optimistic lock"
    }

    Appointment {
        uuid AppointmentId PK
        uuid PatientId FK
        uuid SlotId FK
        uuid PreferredSlotId FK "nullable"
        string AppointmentType
        string Status "Draft|Confirmed|Arrived|Completed|Cancelled"
        decimal NoShowRiskScore
        string NoShowRiskLevel "Low|Medium|High"
        string InsurancePreCheckResult "Verified|Unverified|NotFound"
        datetime CreatedAt
        bytes RowVersion "optimistic lock"
    }

    WaitlistEntry {
        uuid WaitlistId PK
        uuid PatientId FK
        datetime DesiredWindowStart
        datetime DesiredWindowEnd
        string Status "Active|Fulfilled|Expired"
        datetime CreatedAt
    }

    IntakeRecord {
        uuid IntakeId PK
        uuid AppointmentId FK
        string Source "AI|Manual"
        jsonb Vitals
        jsonb MedicalHistory
        jsonb Medications
        jsonb Allergies
        bool IsConfirmedByPatient
        datetime SubmittedAt
        datetime LastEditedAt
    }

    InsuranceRecord {
        uuid InsuranceRecordId PK
        string ProviderName
        string MemberId
        bool IsActive
    }

    ClinicalDocument {
        uuid DocumentId PK
        uuid PatientId FK
        uuid UploadedBy FK
        string FileName
        int FileSizeBytes
        string StoragePath "encrypted"
        string ProcessingStatus "Queued|Processing|Completed|Failed"
        datetime UploadedAt
        datetime ProcessingCompletedAt
    }

    PatientClinicalDataPoint {
        uuid DataPointId PK
        uuid PatientId FK
        uuid SourceDocumentId FK
        string Category "Vital|Medication|Diagnosis|Allergy"
        string FieldName
        string FieldValue "encrypted PHI"
        bool IsDuplicate
        uuid MergedIntoDataPointId FK "nullable"
        datetime ExtractedAt
    }

    ClinicalConflict {
        uuid ConflictId PK
        uuid PatientId FK
        uuid DataPointId_A FK
        uuid DataPointId_B FK
        string ConflictType "MedicationInteraction|DiagnosisContradiction"
        string Severity "Critical|High"
        bool IsAcknowledged
        uuid AcknowledgedBy FK "nullable"
        datetime DetectedAt
    }

    MedicalCodeSuggestion {
        uuid SuggestionId PK
        uuid PatientId FK
        uuid SourceDocumentId FK
        uuid ReviewedBy FK "nullable"
        string CodeType "ICD10|CPT"
        string CodeValue
        string CodeDescription
        decimal ConfidenceScore
        string ExtractedTextSnippet
        string StaffAction "Pending|Accepted|Rejected|Substituted"
        string StaffSubstituteCode "nullable"
        datetime ReviewedAt "nullable"
    }

    AuditLog {
        uuid AuditId PK
        uuid ActorUserId
        string ActorRole
        string Action "VIEW|CREATE|UPDATE|DELETE|LOGIN|LOGOUT|SWAP|CHECKIN"
        string EntityType
        uuid EntityId
        datetime Timestamp
        string SourceIPAddress
        jsonb AdditionalContext
    }

    NotificationLog {
        uuid NotificationId PK
        uuid AppointmentId FK
        string Channel "SMS|Email"
        string RecipientContact
        string MessageType "Confirmation|Reminder|SwapAlert|Waitlist"
        string Status "Pending|Sent|Failed"
        int AttemptCount
        datetime LastAttemptAt
    }

    ReminderConfiguration {
        uuid ConfigId PK
        string AppointmentType
        int ReminderHoursBefore
        int MaxAttempts
        string MessageTemplate
        bool IsActive
    }

    User ||--o{ Appointment : "books (Patient)"
    User ||--o{ Appointment : "creates (Staff walk-in)"
    User ||--o{ ClinicalDocument : "uploads"
    User ||--o{ WaitlistEntry : "joins"
    Appointment ||--o| IntakeRecord : "has"
    Appointment }o--|| AppointmentSlot : "occupies"
    Appointment }o--o| AppointmentSlot : "prefers"
    Appointment ||--o{ NotificationLog : "triggers"
    ClinicalDocument ||--o{ PatientClinicalDataPoint : "yields"
    PatientClinicalDataPoint ||--o{ ClinicalConflict : "involved in (A)"
    PatientClinicalDataPoint ||--o{ ClinicalConflict : "involved in (B)"
    PatientClinicalDataPoint }o--o| PatientClinicalDataPoint : "merged into"
    ClinicalDocument ||--o{ MedicalCodeSuggestion : "supports"
    User ||--o{ MedicalCodeSuggestion : "reviews (Staff)"
    User ||--o{ ClinicalConflict : "acknowledges (Staff)"
```

---

### AI Architecture Diagram

```mermaid
flowchart TD
    subgraph "Conversational Intake Pipeline (AIR-001)"
        P_INPUT[Patient Free-Text Input]
        OLLAMA_SVC[Ollama Runtime\nLlama 3.1 8B / Mistral 7B]
        INTENT[Intent + Entity Extraction\nSymptoms / Meds / History / Allergies]
        CONFIRM[Patient Confirmation UI\nAll AI items presented for review]
        INTAKE_DB[(IntakeRecord\nIsConfirmedByPatient = true)]

        P_INPUT --> OLLAMA_SVC
        OLLAMA_SVC --> INTENT
        INTENT --> CONFIRM
        CONFIRM --> INTAKE_DB
        CONFIRM -->|Rejected / Below Threshold| MANUAL_FORM[Manual Intake Form\nFallback - AIR-007]
    end

    subgraph "Clinical Document Processing Pipeline (AIR-002 to AIR-006)"
        PDF_UPLOAD[PDF Upload\nPatient or Staff]
        TIKA[Apache Tika\nText Extraction]
        TESSERACT[Tesseract OCR\nScanned PDF Fallback]
        NLP_NER[medspaCy NLP\nClinical NER\nVitals / Meds / Diagnoses / Allergies]
        SCHEMA_VALID[Schema Validator\nAIR-Q03]
        EMBED[Sentence Embeddings\nfor pgvector]
        PGVECTOR[(pgvector\nEmbedding Store)]
        DEDUP[Semantic Dedup\nCosine Similarity ≥ Threshold]
        DP_STORE[(PatientClinicalDataPoint\n360° View)]
        CONFLICT_CHECK[OpenFDA / RxNorm\nDrug Interaction Lookup\nAIR-004]
        CONFLICT_DB[(ClinicalConflict\nSeverity: Critical / High)]
        ICD_CPT[Clinical BERT Classifier\nICD-10 + CPT Suggestion\nAIR-005 / AIR-006]
        CODE_DB[(MedicalCodeSuggestion\nStaffAction = Pending)]
        TRUST_FIRST[Trust-First Verification UI\nSource Citation + Snippet\nAIR-S02]
        STAFF_REVIEW[Staff Accept / Reject / Substitute]
        AUDIT_LOG[(AuditLog\nAppend-Only\nAIR-S03)]

        PDF_UPLOAD --> TIKA
        PDF_UPLOAD --> TESSERACT
        TIKA --> NLP_NER
        TESSERACT --> NLP_NER
        NLP_NER --> SCHEMA_VALID
        SCHEMA_VALID -->|Valid| EMBED
        SCHEMA_VALID -->|Invalid| DISCARD[Discard + Log Raw Output]
        EMBED --> PGVECTOR
        PGVECTOR --> DEDUP
        DEDUP --> DP_STORE
        DP_STORE --> CONFLICT_CHECK
        CONFLICT_CHECK --> CONFLICT_DB
        DP_STORE --> ICD_CPT
        ICD_CPT -->|Confidence ≥ 0.70| CODE_DB
        ICD_CPT -->|Confidence < 0.70| MANUAL_CODE[Manual Coding Required\nAIR-007]
        CODE_DB --> TRUST_FIRST
        TRUST_FIRST --> STAFF_REVIEW
        STAFF_REVIEW --> CODE_DB
        STAFF_REVIEW --> AUDIT_LOG
    end

    subgraph "Circuit Breaker (AIR-O02)"
        CB[Circuit Breaker Monitor\n3 failures / 5 min → Open]
        CB -->|Circuit Open| ALERT_STAFF[Staff Dashboard Alert\nManual Mode Activated]
    end

    TIKA & TESSERACT & NLP_NER -.->|Health Probe| CB
```

---

## Use Case Sequence Diagrams

### UC-001: Patient Registration & Authentication

**Source**: [spec.md – UC-001](.propel/context/docs/spec.md#UC-001-Patient-Registration--Authentication)

```mermaid
sequenceDiagram
    participant P as Patient
    participant SPA as React SPA
    participant API as ASP.NET Core API
    participant AUTH as Auth & RBAC Module
    participant DB as PostgreSQL
    participant EMAIL as Email (SMTP/MailKit)
    participant AUDIT as AuditLog

    Note over P,AUDIT: UC-001 – Patient Registration & Authentication

    P->>SPA: Submit registration form\n(email, password, demographics)
    SPA->>API: POST /api/v1/auth/register
    API->>AUTH: Validate email format, password strength
    AUTH->>DB: Check email uniqueness
    DB-->>AUTH: Email available
    AUTH->>DB: Create User (IsActive=false, Role=Patient)
    AUTH->>EMAIL: Send email verification link\n(signed token, 24hr expiry)
    API-->>SPA: 201 Created – "Verify your email"
    SPA-->>P: Show "Check your inbox" message

    P->>SPA: Click email verification link
    SPA->>API: GET /api/v1/auth/verify?token=...
    API->>AUTH: Validate token (signature + expiry)
    AUTH->>DB: Set IsActive=true
    AUTH->>AUDIT: Log CREATE User event
    API-->>SPA: 200 OK – Account activated
    SPA-->>P: Show "Account activated – Login"

    P->>SPA: Submit login (email + password)
    SPA->>API: POST /api/v1/auth/login
    API->>AUTH: Verify credentials
    alt Invalid credentials (≤4 failures)
        AUTH-->>API: 401 Unauthorized
        API-->>SPA: Error – invalid credentials
        SPA-->>P: Show error message
    else 5th consecutive failure
        AUTH->>DB: Lock account (IsActive=false)
        AUTH->>AUDIT: Log LOGIN_FAILED + LOCKED event
        API-->>SPA: 403 – Account locked
    else Valid credentials
        AUTH->>DB: Update LastLoginAt
        AUTH->>AUDIT: Log LOGIN event
        AUTH-->>API: Issue JWT (15-min) + Refresh token
        API-->>SPA: 200 OK – JWT + Refresh token
        SPA-->>P: Redirect to Patient Dashboard
    end
```

---

### UC-002: Appointment Booking with Preferred Slot Selection

**Source**: [spec.md – UC-002](.propel/context/docs/spec.md#UC-002-Appointment-Booking-with-Preferred-Slot-Selection)

```mermaid
sequenceDiagram
    participant P as Patient
    participant SPA as React SPA
    participant API as ASP.NET Core API
    participant CACHE as Upstash Redis
    participant DB as PostgreSQL
    participant RISK as Risk Scoring Engine
    participant HANGFIRE as Hangfire Jobs
    participant PDF as QuestPDF
    participant EMAIL as Email (SMTP)
    participant CAL as Calendar API
    participant AUDIT as AuditLog

    Note over P,AUDIT: UC-002 – Appointment Booking with Preferred Slot Selection

    P->>SPA: Select appointment type + date range
    SPA->>API: GET /api/v1/slots?type=...&from=...&to=...
    API->>CACHE: Check slot availability cache
    alt Cache hit (< 30s stale)
        CACHE-->>API: Available slots
    else Cache miss
        API->>DB: Query AppointmentSlot WHERE Status=Available
        DB-->>API: Slot list
        API->>CACHE: Update cache (TTL=30s)
    end
    API-->>SPA: Available slots list
    SPA-->>P: Display slot calendar

    P->>SPA: Select available slot + insurance details\n+ optional preferred slot
    SPA->>API: POST /api/v1/insurance/check
    API->>DB: Lookup InsuranceRecord (name + memberID)
    DB-->>API: Verified | Unverified | Not Found
    API-->>SPA: Insurance pre-check result
    SPA-->>P: Show result with soft-check disclaimer

    P->>SPA: Confirm booking
    SPA->>API: POST /api/v1/appointments
    API->>DB: BEGIN TRANSACTION\nSELECT slot FOR UPDATE (RowVersion check)
    alt Slot still available
        API->>DB: INSERT Appointment (Status=Confirmed)\nUPDATE Slot Status=Booked
        API->>RISK: Evaluate no-show risk rules
        RISK-->>API: Risk score + level (Low/Medium/High)
        API->>DB: UPDATE Appointment.NoShowRiskLevel
        API->>DB: COMMIT
        API->>AUDIT: Log CREATE Appointment event
        API->>HANGFIRE: Schedule confirmation email job\nSchedule reminder jobs\nSchedule calendar sync job
        HANGFIRE->>PDF: Generate confirmation PDF
        PDF-->>HANGFIRE: PDF bytes
        HANGFIRE->>EMAIL: Send confirmation PDF email
        HANGFIRE->>CAL: Sync calendar event (non-blocking)
        API-->>SPA: 201 Created – Appointment confirmed
        SPA-->>P: Booking confirmation page
    else Slot taken (RowVersion conflict)
        API->>DB: ROLLBACK
        API-->>SPA: 409 Conflict – Slot no longer available
        SPA-->>P: Show updated available slots
    end
```

---

### UC-003: Dynamic Preferred Slot Swap Automation

**Source**: [spec.md – UC-003](.propel/context/docs/spec.md#UC-003-Dynamic-Preferred-Slot-Swap-Automation)

```mermaid
sequenceDiagram
    participant TRIGGER as Cancellation/Reschedule Event
    participant HANGFIRE as Hangfire Job Server
    participant API as Slot Swap Service
    participant DB as PostgreSQL
    participant CACHE as Upstash Redis
    participant EMAIL as Email (SMTP)
    participant SMS as SMS Provider
    participant AUDIT as AuditLog
    participant P as Patient (Passive Recipient)

    Note over TRIGGER,P: UC-003 – Dynamic Preferred Slot Swap Automation

    TRIGGER->>DB: Appointment cancelled/rescheduled\nSlotId → Status=Available
    DB->>HANGFIRE: Trigger SlotSwapDetection job\n(via Hangfire trigger or polling)

    HANGFIRE->>API: Execute slot swap detection
    API->>DB: SELECT Appointments WHERE PreferredSlotId = freed_slot\nORDER BY CreatedAt ASC (FIFO)
    DB-->>API: Eligible patients list (ordered)

    loop For each eligible patient (first wins)
        API->>DB: BEGIN TRANSACTION\nSELECT freed slot FOR UPDATE (RowVersion)
        alt Slot still available
            API->>DB: UPDATE Appointment: SlotId = PreferredSlotId\nStatus=Confirmed
            API->>DB: UPDATE old slot: Status=Available
            API->>DB: CLEAR PreferredSlotId on Appointment
            API->>DB: COMMIT
            API->>AUDIT: Log SWAP event (old slot → preferred slot)
            API->>CACHE: Invalidate slot availability cache
            API->>HANGFIRE: Schedule swap notification job
            HANGFIRE->>EMAIL: Send swap alert email\n(new appointment details)
            HANGFIRE->>SMS: Send swap alert SMS
            EMAIL-->>P: "Your appointment has been swapped!"
            SMS-->>P: SMS notification
            Note over API,DB: Break – slot awarded to first eligible patient
        else Concurrent conflict – slot taken
            API->>DB: ROLLBACK
            Note over API: Skip this patient, try next
        end
    end
```

---

### UC-004: Patient Intake (AI Conversational & Manual Fallback)

**Source**: [spec.md – UC-004](.propel/context/docs/spec.md#UC-004-Patient-Intake-AI-Conversational--Manual-Fallback)

```mermaid
sequenceDiagram
    participant P as Patient
    participant SPA as React SPA
    participant API as ASP.NET Core API
    participant OLLAMA as Ollama LLM Service
    participant DB as PostgreSQL
    participant RISK as Risk Scoring Engine
    participant AUDIT as AuditLog

    Note over P,AUDIT: UC-004 – Patient Intake (AI Conversational & Manual Fallback)

    P->>SPA: Open intake workflow from dashboard
    SPA->>API: GET /api/v1/appointments/{id}/intake
    API->>DB: Check existing intake record
    DB-->>API: No existing intake
    API-->>SPA: Intake form (AI mode default)
    SPA-->>P: Display AI chat interface

    loop AI Conversational Exchange
        P->>SPA: Patient free-text response
        SPA->>OLLAMA: POST /api/chat (prompt + context)\n≤4096 tokens (AIR-O01)
        OLLAMA-->>SPA: Extracted structured fields\n(symptoms, meds, history, allergies)
        SPA-->>P: Show extracted items for confirmation
        alt Patient confirms item
            Note over P,SPA: Item marked IsConfirmed=true
        else Patient rejects / corrects item
            P->>SPA: Provide correction
            Note over P,SPA: Patient-corrected value replaces AI suggestion
        end
    end

    alt Patient switches to Manual Form
        P->>SPA: Click "Switch to Manual Form"
        SPA-->>P: Render manual form pre-populated\nwith AI-captured data (no data loss)
        P->>SPA: Complete remaining fields manually
    end

    P->>SPA: Submit intake
    SPA->>API: POST /api/v1/appointments/{id}/intake
    API->>DB: INSERT IntakeRecord (Source=AI|Manual, IsConfirmedByPatient=true)
    API->>RISK: Recalculate no-show risk (intake complete)
    RISK-->>API: Updated risk score
    API->>DB: UPDATE Appointment.NoShowRiskScore
    API->>AUDIT: Log CREATE IntakeRecord event
    API-->>SPA: 201 Created
    SPA-->>P: "Intake submitted successfully"

    opt Patient edits after submission
        P->>SPA: Click "Edit Intake"
        SPA->>API: PUT /api/v1/appointments/{id}/intake
        API->>DB: UPDATE IntakeRecord (LastEditedAt = now)
        API->>AUDIT: Log UPDATE IntakeRecord event
        API-->>SPA: 200 OK
        SPA-->>P: Updated intake saved
    end
```

---

### UC-005: No-Show Risk Assessment

**Source**: [spec.md – UC-005](.propel/context/docs/spec.md#UC-005-No-Show-Risk-Assessment)

```mermaid
sequenceDiagram
    participant BOOKING as Booking Service
    participant RISK as Risk Scoring Engine
    participant DB as PostgreSQL
    participant HANGFIRE as Hangfire Jobs
    participant STAFF_UI as Staff Dashboard (SPA)
    participant AUDIT as AuditLog

    Note over BOOKING,AUDIT: UC-005 – No-Show Risk Assessment

    BOOKING->>RISK: Trigger risk assessment\n(on appointment confirmation)
    RISK->>DB: SELECT prior no-show history (PatientId)
    DB-->>RISK: Historical no-show count

    RISK->>RISK: Evaluate rule set:\n1. Prior no-shows (weighted score)\n2. Lead time days (weight)\n3. Insurance validation status\n4. Intake completion status

    alt No prior history (new patient)
        RISK->>RISK: Default score = Medium\nFlag as "New Patient"
    else Rule configuration missing
        RISK->>RISK: Default score = Low\nLog config warning
    else Rules evaluated
        RISK->>RISK: Compute composite score → Low/Medium/High
    end

    RISK-->>BOOKING: Risk score + level
    BOOKING->>DB: UPDATE Appointment\nNoShowRiskScore = score\nNoShowRiskLevel = level
    BOOKING->>AUDIT: Log RISK_ASSESSED event

    alt High-risk appointment
        BOOKING->>HANGFIRE: Schedule additional reminder job\n(extra SMS + email at 24h + 4h)
        HANGFIRE->>STAFF_UI: Push dashboard alert\n(High-risk flag on appointment)
    end

    STAFF_UI->>DB: GET /api/v1/appointments?risk=High
    DB-->>STAFF_UI: High-risk appointments with indicators
    STAFF_UI-->>STAFF_UI: Display risk badge on appointment cards
```

---

### UC-006: Appointment Reminders & Calendar Sync

**Source**: [spec.md – UC-006](.propel/context/docs/spec.md#UC-006-Appointment-Reminders--Calendar-Sync)

```mermaid
sequenceDiagram
    participant HANGFIRE as Hangfire Scheduler
    participant API as Notification Service
    participant DB as PostgreSQL
    participant EMAIL as MailKit SMTP
    participant SMS as SMS Provider
    participant GCAL as Google Calendar API
    participant MSFT as Microsoft Graph API
    participant NOTIF_LOG as NotificationLog
    participant P as Patient (Recipient)
    participant AUDIT as AuditLog

    Note over HANGFIRE,AUDIT: UC-006 – Appointment Reminders & Calendar Sync

    HANGFIRE->>HANGFIRE: Reminder job fires\n(configured interval: e.g. 72h, 24h before appt)
    HANGFIRE->>DB: SELECT upcoming appointments\n(Status=Confirmed, ReminderDue=true)
    DB-->>HANGFIRE: Appointment + patient contact list

    loop For each appointment
        HANGFIRE->>API: Dispatch reminder

        API->>EMAIL: Send email reminder\n(appointment details + reschedule link)
        alt Email delivered
            EMAIL-->>P: Reminder email
            API->>NOTIF_LOG: Log Status=Sent
        else Email fails (up to 3 retries)
            API->>NOTIF_LOG: Log Status=Failed\nAttemptCount++
        end

        API->>SMS: Send SMS reminder\n(date, time, cancellation link)
        alt SMS delivered
            SMS-->>P: Reminder SMS
            API->>NOTIF_LOG: Log Status=Sent
        else SMS fails (up to 3 retries)
            API->>NOTIF_LOG: Log Status=Failed\nAttemptCount++
        end

        API->>AUDIT: Log REMINDER_DISPATCHED event
    end

    Note over HANGFIRE,MSFT: Calendar Sync (triggered at booking confirmation)

    HANGFIRE->>DB: Check patient CalendarAuthToken
    alt Token exists (authorized)
        HANGFIRE->>GCAL: Create/Update calendar event\n(OAuth 2.0 Bearer token)
        alt Google Calendar success
            GCAL-->>HANGFIRE: Event created
        else Google Calendar failure
            HANGFIRE->>AUDIT: Log CALENDAR_SYNC_FAILED (non-blocking)
        end
        HANGFIRE->>MSFT: Create/Update calendar event\n(Microsoft Graph API)
        alt Outlook success
            MSFT-->>HANGFIRE: Event created
        else Outlook failure
            HANGFIRE->>AUDIT: Log CALENDAR_SYNC_FAILED (non-blocking)
        end
    else No token (patient did not authorize)
        HANGFIRE->>AUDIT: Log CALENDAR_SYNC_SKIPPED
    end
```

---

### UC-007: Insurance Pre-Check

**Source**: [spec.md – UC-007](.propel/context/docs/spec.md#UC-007-Insurance-Pre-Check)

```mermaid
sequenceDiagram
    participant P as Patient
    participant SPA as React SPA
    participant API as ASP.NET Core API
    participant INS_SVC as Insurance Pre-Check Service
    participant DB as PostgreSQL
    participant AUDIT as AuditLog
    participant STAFF_UI as Staff Dashboard

    Note over P,STAFF_UI: UC-007 – Insurance Pre-Check

    P->>SPA: Enter insurance provider name\n+ member ID during booking
    SPA->>API: POST /api/v1/insurance/check\n{providerName, memberId}
    API->>INS_SVC: Validate insurance details

    INS_SVC->>DB: SELECT InsuranceRecord\nWHERE ProviderName ILIKE :name

    alt Provider not found in dummy set
        DB-->>INS_SVC: No rows
        INS_SVC-->>API: Result = "Not Found"
    else Provider found – validate member ID format
        DB-->>INS_SVC: Provider record(s)
        alt Member ID exists in record set
            INS_SVC-->>API: Result = "Verified"
        else Member ID format mismatch
            INS_SVC-->>API: Result = "Unverified"\n+ format guidance
        end
    end

    API->>AUDIT: Log INSURANCE_CHECK event (no PHI in log)
    API-->>SPA: Pre-check result + disclaimer\n"Soft check only – not real-time eligibility"
    SPA-->>P: Display result with disclaimer

    Note over STAFF_UI,DB: Staff viewing appointment details

    STAFF_UI->>API: GET /api/v1/appointments/{id}
    API->>DB: SELECT Appointment\n(includes InsurancePreCheckResult)
    DB-->>API: Appointment record
    API-->>STAFF_UI: Appointment + insurance result
    STAFF_UI-->>STAFF_UI: Display insurance status in detail panel
```

---

### UC-008: Staff Walk-In Booking & Queue Management

**Source**: [spec.md – UC-008](.propel/context/docs/spec.md#UC-008-Staff-Walk-In-Booking--Queue-Management)

```mermaid
sequenceDiagram
    participant S as Staff
    participant SPA as React SPA (Staff UI)
    participant API as ASP.NET Core API
    participant RBAC as RBAC Middleware
    participant DB as PostgreSQL
    participant AUDIT as AuditLog

    Note over S,AUDIT: UC-008 – Staff Walk-In Booking & Queue Management

    S->>SPA: Navigate to Walk-In Booking screen
    SPA->>API: GET /api/v1/slots/today
    API->>RBAC: Validate Staff role claim
    RBAC-->>API: Authorized
    API->>DB: SELECT available same-day slots
    DB-->>API: Today's slots
    API-->>SPA: Same-day slot list
    SPA-->>S: Display walk-in booking form

    S->>SPA: Enter patient details (name, phone)\n+ select slot or queue position
    SPA->>API: POST /api/v1/appointments/walkin\n{demographics, slotId or queueOnly}
    API->>RBAC: Validate Staff role (walk-in endpoint restricted)
    RBAC-->>API: Authorized

    opt Create patient account
        API->>DB: INSERT User (Role=Patient, optional)
    end

    API->>DB: INSERT Appointment (Status=WalkInConfirmed)\nADD to same-day queue
    API->>AUDIT: Log CREATE WalkIn event (StaffId + PatientId)
    API-->>SPA: 201 Created – Queue position assigned
    SPA-->>S: Queue updated with new walk-in

    loop Staff manages queue
        alt Reorder queue position
            S->>SPA: Drag/reorder patient in queue
            SPA->>API: PATCH /api/v1/queue/{id}/position
            API->>DB: UPDATE queue position
            API->>AUDIT: Log QUEUE_REORDER event
            API-->>SPA: Queue updated
        else Remove from queue
            S->>SPA: Remove patient from queue
            SPA->>API: DELETE /api/v1/queue/{id}
            alt Patient already marked Arrived
                API-->>SPA: 400 – Require reason code
                S->>SPA: Provide reason code
                SPA->>API: DELETE /api/v1/queue/{id}?reason=...
            end
            API->>DB: Update queue / appointment status
            API->>AUDIT: Log QUEUE_REMOVE event
            API-->>SPA: Patient removed
        end
    end
```

---

### UC-009: Staff-Initiated Arrival Marking

**Source**: [spec.md – UC-009](.propel/context/docs/spec.md#UC-009-Staff-Initiated-Arrival-Marking)

```mermaid
sequenceDiagram
    participant S as Staff
    participant SPA as React SPA (Staff UI)
    participant API as ASP.NET Core API
    participant RBAC as RBAC Middleware
    participant DB as PostgreSQL
    participant AUDIT as AuditLog

    Note over S,AUDIT: UC-009 – Staff-Initiated Arrival Marking

    S->>SPA: Open appointment or queue management view
    SPA->>API: GET /api/v1/appointments/today
    API->>RBAC: Validate Staff role claim
    RBAC-->>API: Authorized
    API->>DB: SELECT today's appointments + queue
    DB-->>API: Appointment list with statuses
    API-->>SPA: Appointments with status indicators
    SPA-->>S: Queue view with patient list

    S->>SPA: Click "Mark as Arrived" for patient
    SPA->>API: PATCH /api/v1/appointments/{id}/arrive
    API->>RBAC: Validate Staff role (check-in endpoint restricted)
    RBAC-->>API: Authorized

    Note over API: Patient self-check-in is BLOCKED\nat API layer – Patient role tokens\ncannot reach this endpoint (NFR-007)

    API->>DB: BEGIN TRANSACTION\nUPDATE Appointment\nStatus = Arrived\nCheckInTimestamp = NOW()
    API->>DB: COMMIT
    API->>AUDIT: Log CHECKIN event\n(ActorUserId=Staff, EntityId=AppointmentId\nTimestamp, SourceIPAddress)
    API-->>SPA: 200 OK – Status updated to Arrived
    SPA-->>S: Appointment card shows "Arrived" status\nwith check-in timestamp

    alt Walk-in patient with no account
        Note over API,DB: Uses demographic record\n(no UserId FK required for check-in)
    end
```

---

### UC-010: Clinical Document Upload

**Source**: [spec.md – UC-010](.propel/context/docs/spec.md#UC-010-Clinical-Document-Upload)

```mermaid
sequenceDiagram
    participant U as Patient or Staff
    participant SPA as React SPA
    participant API as ASP.NET Core API
    participant ENCRYPT as Data Protection API
    participant FILESYS as Encrypted File Storage
    participant DB as PostgreSQL
    participant HANGFIRE as Hangfire Job Queue
    participant AUDIT as AuditLog

    Note over U,AUDIT: UC-010 – Clinical Document Upload

    U->>SPA: Navigate to Clinical Documents section
    U->>SPA: Select PDF file(s) for upload
    SPA->>SPA: Client-side validation\n(type: PDF, size: ≤20MB)
    alt Client validation fails
        SPA-->>U: Show file type / size error
    else Validation passes
        SPA->>API: POST /api/v1/patients/{id}/documents\n(multipart/form-data, PDF bytes)
        API->>API: Server-side re-validate\n(PDF magic bytes + size check)

        alt Server validation fails
            API-->>SPA: 400 – Invalid file
            SPA-->>U: Error message
        else Validation passes
            API->>ENCRYPT: Encrypt file bytes\n(AES-256 via Data Protection API)
            ENCRYPT-->>API: Encrypted payload
            API->>FILESYS: Write encrypted file to storage
            FILESYS-->>API: StoragePath
            API->>DB: INSERT ClinicalDocument\n(ProcessingStatus=Queued)
            API->>AUDIT: Log UPLOAD event\n(UserId, DocumentId, PatientId)
            API->>HANGFIRE: Enqueue DocumentProcessingJob\n(DocumentId)
            API-->>SPA: 201 Created – "Document queued for processing"
            SPA-->>U: Show "Processing" status indicator

            Note over HANGFIRE: Async processing continues\n(see UC-011 for pipeline detail)

            HANGFIRE-->>SPA: Processing complete notification\n(in-app or email)
            SPA-->>U: "Document processed – 360 view updated"
        end
    end
```

---

### UC-011: 360-Degree Patient View Generation

**Source**: [spec.md – UC-011](.propel/context/docs/spec.md#UC-011-360-Degree-Patient-View-Generation)

```mermaid
sequenceDiagram
    participant HANGFIRE as Hangfire Job
    participant NLP_API as FastAPI NLP Sidecar
    participant TIKA as Apache Tika
    participant OCR as Tesseract OCR
    participant MEDSPACY as medspaCy NLP Engine
    participant EMBED as Sentence Embeddings
    participant PGVECTOR as pgvector (PostgreSQL)
    participant DB as PostgreSQL
    participant OPENFDADB as OpenFDA Drug DB
    participant AUDIT as AuditLog
    participant STAFF_UI as Staff 360° View UI

    Note over HANGFIRE,STAFF_UI: UC-011 – 360-Degree Patient View Generation

    HANGFIRE->>DB: Dequeue DocumentProcessingJob (DocumentId)
    HANGFIRE->>DB: SELECT ClinicalDocument (StoragePath)
    HANGFIRE->>NLP_API: POST /process {documentPath, patientId}

    NLP_API->>TIKA: Extract text (text-based PDF)
    alt PDF is text-based
        TIKA-->>NLP_API: Extracted text
    else PDF is scanned/image
        NLP_API->>OCR: Apply Tesseract OCR
        OCR-->>NLP_API: OCR text
        alt OCR fails
            NLP_API-->>HANGFIRE: ProcessingStatus=Failed\n"Manual Review Required"
            HANGFIRE->>DB: UPDATE ClinicalDocument Status=Failed
        end
    end

    NLP_API->>MEDSPACY: Run clinical NER\n(vitals, meds, diagnoses, allergies)
    MEDSPACY-->>NLP_API: Structured data points + confidence scores

    NLP_API->>NLP_API: Schema validation (AIR-Q03)
    alt Schema invalid
        NLP_API->>DB: Log raw output for debugging
        NLP_API-->>HANGFIRE: Discard invalid output
    else Schema valid
        NLP_API->>EMBED: Generate sentence embeddings for each data point
        EMBED-->>NLP_API: Embedding vectors

        NLP_API->>PGVECTOR: Cosine similarity search\n(existing patient data points)
        PGVECTOR-->>NLP_API: Near-duplicate candidates

        loop For each data point
            alt Near-duplicate found (similarity ≥ threshold)
                NLP_API->>DB: Mark IsDuplicate=true\nMergedIntoDataPointId = existing
            else Unique data point
                NLP_API->>DB: INSERT PatientClinicalDataPoint
            end
        end

        NLP_API->>OPENFDADB: Drug interaction lookup\n(medication names, no PHI)
        OPENFDADB-->>NLP_API: Interaction flags

        NLP_API->>DB: INSERT ClinicalConflict records\n(if interactions detected)
        NLP_API->>NLP_API: Trigger ICD-10 / CPT classification\n(→ UC-012 pipeline)
        NLP_API-->>HANGFIRE: Processing complete
    end

    HANGFIRE->>DB: UPDATE ClinicalDocument Status=Completed
    HANGFIRE->>AUDIT: Log DOCUMENT_PROCESSED event
    HANGFIRE->>STAFF_UI: Notify "360° view updated"
    STAFF_UI->>DB: GET /api/v1/patients/{id}/360view
    DB-->>STAFF_UI: Aggregated data points + conflict flags
    STAFF_UI-->>STAFF_UI: Render 360° patient view\nwith conflict alerts highlighted
```

---

### UC-012: Medical Code Extraction & Trust-First Verification

**Source**: [spec.md – UC-012](.propel/context/docs/spec.md#UC-012-Medical-Code-Extraction--Trust-First-Verification)

```mermaid
sequenceDiagram
    participant NLP_API as FastAPI NLP Sidecar
    participant BERT as Clinical BERT Classifier
    participant DB as PostgreSQL
    participant S as Staff
    participant SPA as React SPA (Staff UI)
    participant API as ASP.NET Core API
    participant AUDIT as AuditLog

    Note over NLP_API,AUDIT: UC-012 – Medical Code Extraction & Trust-First Verification

    Note over NLP_API,BERT: Phase 1: AI Code Generation (triggered from UC-011)

    NLP_API->>BERT: Classify aggregated clinical text\n→ ICD-10 diagnosis codes
    BERT-->>NLP_API: ICD-10 suggestions\n{code, description, confidence, textSnippet}

    NLP_API->>BERT: Classify clinical text\n→ CPT procedure codes
    BERT-->>NLP_API: CPT suggestions\n{code, description, confidence, textSnippet}

    loop For each suggestion
        alt Confidence ≥ 0.70
            NLP_API->>DB: INSERT MedicalCodeSuggestion\n(StaffAction=Pending)
        else Confidence < 0.70
            NLP_API->>DB: INSERT MedicalCodeSuggestion\n(StaffAction=Pending, LowConfidence=true)
        end
    end

    Note over S,AUDIT: Phase 2: Trust-First Staff Verification (AIR-S02)

    S->>SPA: Open patient coding workspace
    SPA->>API: GET /api/v1/patients/{id}/code-suggestions
    API->>DB: SELECT MedicalCodeSuggestion WHERE StaffAction=Pending
    DB-->>API: Suggestions with source citations + text snippets
    API-->>SPA: Code suggestion panel
    SPA-->>S: Display each code with:\n- Code + Description\n- Confidence indicator\n- Source document reference\n- Extracted text snippet\n- Low confidence warning (if applicable)

    loop For each code suggestion
        alt Staff accepts code
            S->>SPA: Click "Accept"
            SPA->>API: PATCH /api/v1/code-suggestions/{id}\n{action: "Accepted"}
            API->>DB: UPDATE StaffAction=Accepted\nReviewedBy=StaffId\nReviewedAt=NOW()
            API->>AUDIT: Log CODE_ACCEPTED event
        else Staff rejects code
            S->>SPA: Click "Reject" + optional reason
            SPA->>API: PATCH /api/v1/code-suggestions/{id}\n{action: "Rejected", reason: "..."}
            API->>DB: UPDATE StaffAction=Rejected
            API->>AUDIT: Log CODE_REJECTED event
        else Staff substitutes code
            S->>SPA: Enter substitute code
            SPA->>API: PATCH /api/v1/code-suggestions/{id}\n{action: "Substituted", substituteCode: "..."}
            API->>DB: UPDATE StaffAction=Substituted\nStaffSubstituteCode=substituteCode
            API->>AUDIT: Log CODE_SUBSTITUTED event
        end
    end

    API->>API: Calculate AI-Human Agreement Rate\n= Accepted / Total × 100
    API->>DB: Store agreement rate for session reporting
    SPA-->>S: "Coding session complete –\nAgreement Rate: XX%"
```
