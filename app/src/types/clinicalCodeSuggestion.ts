// ─── Citation block (trust-first evidence, returned before action controls) ──

export interface CodeSuggestionCitationBlock {
  sourceDocumentId: string | null
  sourceReference: string // "Source document no longer available" when deleted
  isSourceAvailable: boolean
  snippetPreview: string
  snippetHasMore: boolean
  fullSnippetLength: number
  fullSnippetEndpoint: string | null
}

// ─── Review action state ──────────────────────────────────────────────────────

export interface CodeSuggestionReviewActionState {
  staffAction: 'Pending' | 'Accepted' | 'Rejected' | 'Substituted'
  isPending: boolean
  staffSubstituteCode: string | null
  reviewedBy: string | null
  reviewedAt: string | null // ISO UTC
}

// ─── Per-card DTO (mirrors backend CodeSuggestionReviewCardDto) ───────────────

export interface CodeSuggestionReviewCard {
  suggestionId: string
  patientId: string
  codeType: 'ICD10' | 'CPT'
  codeValue: string
  codeDescription: string
  confidenceScore: number // [0,1]
  isLowConfidence: boolean
  citation: CodeSuggestionCitationBlock
  reviewAction: CodeSuggestionReviewActionState
  suggestionsLoadingInProgress: boolean
  suggestedAt: string // ISO UTC
  processingRunId: string | null
}

// ─── Response wrapper ─────────────────────────────────────────────────────────

export interface CodeSuggestionReviewPanelResponse {
  patientId: string
  patientName?: string // Patient display name for header
  totalCount: number
  pendingCount: number
  lowConfidenceCount: number
  manualCodingRequired: boolean
  suggestionsLoadingInProgress: boolean
  elapsedMs: number
  processingRunTimestamp?: string // ISO UTC timestamp of AI processing run
  sourceDocumentCount?: number // Number of source documents processed
  cards: CodeSuggestionReviewCard[]
}

// ─── API result type ──────────────────────────────────────────────────────────

export type ClinicalCodeSuggestionApiResult =
  | { ok: true; data: CodeSuggestionReviewPanelResponse }
  | { ok: false; error: { status: number; code: string | null; message: string } }

// ─── Review action mutation result (us_044) ───────────────────────────────────

export interface CodeSuggestionReviewResult {
  /** True when the suggestion was already in the requested state and no DB write occurred. */
  isNoOp: boolean
  suggestionId: string
  /** Final StaffAction value after the operation. */
  finalAction: string
  /**
   * Updated AI-Human agreement rate for the patient session [0–100].
   * Null when no reviewed suggestions exist yet.
   */
  agreementRatePercent: number | null
}

export type ReviewActionApiResult =
  | { ok: true; data: CodeSuggestionReviewResult }
  | { ok: false; error: { status: number; code: string | null; message: string } }

// ─── Agreement Rate Dashboard types (SCR-023 / us_045) ───────────────────────

export type AgreementRateThreshold =
  | 'MeetsTarget'
  | 'BelowTargetAmber'
  | 'BelowTargetRed'
  | 'Unavailable'

export interface ActionBreakdown {
  acceptedCount: number
  rejectedCount: number
  substitutedCount: number
  pendingCount: number
  totalSuggestions: number
}

  export interface ProviderAgreementRate {
    staffUserId: string
    acceptedCount: number
    rejectedCount: number
    substitutedCount: number
    totalReviewed: number
    agreementRatePercent: number | null
  }

  export interface PatientSessionSummary {
    patientId: string
    totalSuggestions: number
    acceptedCount: number
    rejectedCount: number
    substitutedCount: number
    pendingCount: number
    isComplete: boolean
    finalAgreementRatePercent: number | null
    lastReviewedAt: string | null // ISO UTC
  }

  export interface RecentlyRejectedCode {
    suggestionId: string
    patientId: string
    codeType: string
    codeValue: string
    codeDescription: string
    confidenceScore: number // [0–1]
    rejectReason: string | null
    rejectedBy: string | null
    rejectedAt: string | null // ISO UTC
  }

  export interface AgreementRateDashboardResponse {
    overallAgreementRatePercent: number | null
    thresholdStatus: AgreementRateThreshold
    thresholdLabel: string
    actionBreakdown: ActionBreakdown
    byProvider: ProviderAgreementRate[]
    sessions: PatientSessionSummary[]
    recentlyRejected: RecentlyRejectedCode[]
    totalSessionCount: number
    computedAtUtc: string // ISO UTC
  }

  export type AgreementRateDashboardApiResult =
    | { ok: true; data: AgreementRateDashboardResponse }
    | { ok: false; error: { status: number; code: string | null; message: string } }
  | { ok: false; error: { status: number; code: string | null; message: string } }
