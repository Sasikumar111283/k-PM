// ─── Session & item types ───────────────────────────────────────────────────

export type IntakeSessionStatus = 'staging' | 'confirming' | 'submitted' | 'manual_fallback'

export type AiExtractionStatus =
  | 'ok'
  | 'needs_rephrase'
  | 'manual_fallback'
  | 'ai_unavailable'
  | 'timeout'

export interface ConfirmedIntakeItem {
  itemKey: string
  originalValue: string
  correctedValue: string | null
  isAccepted: boolean
  confidence: number
  sourceExcerpt: string | null
}

export interface ConversationalIntakeSession {
  sessionId: string
  appointmentId: string
  status: IntakeSessionStatus
  symptoms: ConfirmedIntakeItem[]
  medications: ConfirmedIntakeItem[]
  allergies: ConfirmedIntakeItem[]
  history: ConfirmedIntakeItem[]
  createdAt: string
  expiresAt: string
}

// ─── Chat message types ──────────────────────────────────────────────────────

export type ChatMessageRole = 'ai' | 'patient' | 'system'

export interface ChatMessage {
  id: string
  role: ChatMessageRole
  text: string
  timestamp: Date
}

// ─── Extraction request / response ──────────────────────────────────────────

export interface ExtractConversationRequest {
  patientMessages: string[]
  conversationId?: string
}

export interface ExtractConversationResponse {
  status: AiExtractionStatus
  message: string
  showManualFormCta: boolean
  session: ConversationalIntakeSession | null
}

// ─── Item decision types (for confirmation and correction) ───────────────────

export type IntakeItemCategory = 'symptoms' | 'medications' | 'allergies' | 'history'

export interface ItemDecision {
  itemKey: string
  category: IntakeItemCategory
  isAccepted: boolean
  correctedValue: string | null
}

export interface ConfirmItemsRequest {
  decisions: ItemDecision[]
}

// ─── Submit result ──────────────────────────────────────────────────────────

export interface IntakeSubmitResult {
  intakeId: string
  wasAlreadyConfirmed: boolean
}

// ─── API result wrappers ─────────────────────────────────────────────────────

export interface IntakeApiError {
  status: number
  code: string | null
  message: string
}

export type IntakeApiResult<T> =
  | { ok: true; data: T }
  | { ok: false; error: IntakeApiError }
