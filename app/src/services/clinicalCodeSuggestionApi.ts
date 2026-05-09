import { apiRequest } from './httpClient'
import type {
  ClinicalCodeSuggestionApiResult,
  CodeSuggestionReviewPanelResponse,
  ReviewActionApiResult,
  CodeSuggestionReviewResult,
  AgreementRateDashboardApiResult,
  AgreementRateDashboardResponse,
} from '../types/clinicalCodeSuggestion'

interface RawCitationBlock {
  sourceDocumentId?: string | null
  sourceReference?: string
  isSourceAvailable?: boolean
  snippetPreview?: string
  snippetHasMore?: boolean
  fullSnippetLength?: number
  fullSnippetEndpoint?: string | null
}

interface RawReviewActionState {
  staffAction?: string
  isPending?: boolean
  staffSubstituteCode?: string | null
  reviewedBy?: string | null
  reviewedAt?: string | null
}

interface RawCard {
  suggestionId?: string
  patientId?: string
  codeType?: string
  codeValue?: string
  codeDescription?: string
  confidenceScore?: number
  isLowConfidence?: boolean
  citation?: RawCitationBlock
  reviewAction?: RawReviewActionState
  suggestionsLoadingInProgress?: boolean
  suggestedAt?: string
  processingRunId?: string | null
}

interface RawPanelResponse {
  patientId?: string
  totalCount?: number
  pendingCount?: number
  lowConfidenceCount?: number
  manualCodingRequired?: boolean
  suggestionsLoadingInProgress?: boolean
  elapsedMs?: number
  cards?: RawCard[]
}

function normalizeStaffAction(
  raw: string | undefined,
): 'Pending' | 'Accepted' | 'Rejected' | 'Substituted' {
  switch (raw) {
    case 'Accepted':
      return 'Accepted'
    case 'Rejected':
      return 'Rejected'
    case 'Substituted':
      return 'Substituted'
    default:
      return 'Pending'
  }
}

function normalizeCodeType(raw: string | undefined): 'ICD10' | 'CPT' {
  return raw === 'CPT' ? 'CPT' : 'ICD10'
}

function mapCard(raw: RawCard): CodeSuggestionReviewPanelResponse['cards'][number] {
  const citation = raw.citation ?? {}
  const action = raw.reviewAction ?? {}

  return {
    suggestionId: raw.suggestionId ?? '',
    patientId: raw.patientId ?? '',
    codeType: normalizeCodeType(raw.codeType),
    codeValue: raw.codeValue ?? '',
    codeDescription: raw.codeDescription ?? '',
    confidenceScore: raw.confidenceScore ?? 0,
    isLowConfidence: raw.isLowConfidence ?? false,
    citation: {
      sourceDocumentId: citation.sourceDocumentId ?? null,
      sourceReference: citation.sourceReference ?? 'Source document no longer available',
      isSourceAvailable: citation.isSourceAvailable ?? false,
      snippetPreview: citation.snippetPreview ?? '',
      snippetHasMore: citation.snippetHasMore ?? false,
      fullSnippetLength: citation.fullSnippetLength ?? 0,
      fullSnippetEndpoint: citation.fullSnippetEndpoint ?? null,
    },
    reviewAction: {
      staffAction: normalizeStaffAction(action.staffAction),
      isPending: action.isPending ?? true,
      staffSubstituteCode: action.staffSubstituteCode ?? null,
      reviewedBy: action.reviewedBy ?? null,
      reviewedAt: action.reviewedAt ?? null,
    },
    suggestionsLoadingInProgress: raw.suggestionsLoadingInProgress ?? false,
    suggestedAt: raw.suggestedAt ?? '',
    processingRunId: raw.processingRunId ?? null,
  }
}

function mapResponse(raw: RawPanelResponse): CodeSuggestionReviewPanelResponse {
  return {
    patientId: raw.patientId ?? '',
    totalCount: raw.totalCount ?? 0,
    pendingCount: raw.pendingCount ?? 0,
    lowConfidenceCount: raw.lowConfidenceCount ?? 0,
    manualCodingRequired: raw.manualCodingRequired ?? true,
    suggestionsLoadingInProgress: raw.suggestionsLoadingInProgress ?? false,
    elapsedMs: raw.elapsedMs ?? 0,
    cards: (raw.cards ?? []).map(mapCard),
  }
}

/**
 * Fetch SCR-018 trust-first review cards for a patient.
 * Citation block always precedes action controls in each card.
 */
export async function getCodeSuggestionReviewCards(
  accessToken: string,
  patientId: string,
): Promise<ClinicalCodeSuggestionApiResult> {
  try {
    const raw = await apiRequest<RawPanelResponse>(
      `/api/v1/patients/${encodeURIComponent(patientId)}/code-suggestions/review-cards`,
      { accessToken },
    )

    return { ok: true, data: mapResponse(raw ?? {}) }
  } catch (err) {
    if (err instanceof Error && 'status' in err) {
      const e = err as Error & { status: number; code?: string | null }
      return {
        ok: false,
        error: {
          status: e.status,
          code: e.code ?? null,
          message: e.message,
        },
      }
    }

    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error fetching code suggestions.',
      },
    }
  }
}

/**
 * Fetch the full, non-truncated extracted text snippet for a single suggestion.
 * Called when SnippetHasMore = true and staff taps "Show more".
 */
export async function getCodeSuggestionFullSnippet(
  accessToken: string,
  patientId: string,
  suggestionId: string,
): Promise<{ ok: true; fullSnippet: string } | { ok: false; error: string }> {
  try {
    const raw = await apiRequest<{ suggestionId: string; fullSnippet: string }>(
      `/api/v1/patients/${encodeURIComponent(patientId)}/code-suggestions/${encodeURIComponent(suggestionId)}/snippet`,
      { accessToken },
    )

    return { ok: true, fullSnippet: raw?.fullSnippet ?? '' }
  } catch {
    return { ok: false, error: 'Unable to load full snippet.' }
  }
}

/**
 * Apply a review action (Accept / Reject / Substitute) to a single code suggestion (us_044).
 * Maps PATCH /api/v1/patients/{patientId}/code-suggestions/{suggestionId}/review.
 * Re-accept on an already-accepted suggestion is treated as a no-op by the backend.
 */
export async function reviewCodeSuggestion(
  accessToken: string,
  patientId: string,
  suggestionId: string,
  action: 'Accepted' | 'Rejected' | 'Substituted',
  substituteCode?: string,
  rejectReason?: string,
): Promise<ReviewActionApiResult> {
  try {
    const raw = await apiRequest<CodeSuggestionReviewResult>(
      `/api/v1/patients/${encodeURIComponent(patientId)}/code-suggestions/${encodeURIComponent(suggestionId)}/review`,
      {
        method: 'PATCH',
        accessToken,
        body: {
          action,
          substituteCode: substituteCode ?? null,
          rejectReason: rejectReason ?? null,
        },
      },
    )

    return {
      ok: true,
      data: {
        isNoOp: raw?.isNoOp ?? false,
        suggestionId: raw?.suggestionId ?? suggestionId,
        finalAction: raw?.finalAction ?? action,
        agreementRatePercent: raw?.agreementRatePercent ?? null,
      },
    }
  } catch (err) {
    if (err instanceof Error && 'status' in err) {
      const e = err as Error & { status: number; code?: string | null }
      const errorResult: ReviewActionApiResult = {
        ok: false,
        error: {
          status: e.status,
          code: e.code ?? null,
          message: e.message,
        },
      }

      return errorResult
    }

    const errorResult: ReviewActionApiResult = {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error submitting review action.',
      },
    }

    return errorResult
  }
}

// ─── Raw API shape for dashboard (camelCase from JSON) ────────────────────────

interface RawDashboard {
  overallAgreementRatePercent?: number | null
  thresholdStatus?: string
  thresholdLabel?: string
  actionBreakdown?: {
    acceptedCount?: number
    rejectedCount?: number
    substitutedCount?: number
    pendingCount?: number
    totalSuggestions?: number
  }
  byProvider?: Array<{
    staffUserId?: string
    acceptedCount?: number
    rejectedCount?: number
    substitutedCount?: number
    totalReviewed?: number
    agreementRatePercent?: number | null
  }>
  sessions?: Array<{
    patientId?: string
    totalSuggestions?: number
    acceptedCount?: number
    rejectedCount?: number
    substitutedCount?: number
    pendingCount?: number
    isComplete?: boolean
    finalAgreementRatePercent?: number | null
    lastReviewedAt?: string | null
  }>
  recentlyRejected?: Array<{
    suggestionId?: string
    patientId?: string
    codeType?: string
    codeValue?: string
    codeDescription?: string
    confidenceScore?: number
    rejectReason?: string | null
    rejectedBy?: string | null
    rejectedAt?: string | null
  }>
  totalSessionCount?: number
  computedAtUtc?: string
}

function normalizeThreshold(
  raw: string | undefined,
): AgreementRateDashboardResponse['thresholdStatus'] {
  switch (raw) {
    case 'MeetsTarget':
      return 'MeetsTarget'
    case 'BelowTargetAmber':
      return 'BelowTargetAmber'
    case 'BelowTargetRed':
      return 'BelowTargetRed'
    default:
      return 'Unavailable'
  }
}

function mapDashboard(raw: RawDashboard): AgreementRateDashboardResponse {
  const bd = raw.actionBreakdown ?? {}

  return {
    overallAgreementRatePercent: raw.overallAgreementRatePercent ?? null,
    thresholdStatus: normalizeThreshold(raw.thresholdStatus),
    thresholdLabel: raw.thresholdLabel ?? '',
    actionBreakdown: {
      acceptedCount: bd.acceptedCount ?? 0,
      rejectedCount: bd.rejectedCount ?? 0,
      substitutedCount: bd.substitutedCount ?? 0,
      pendingCount: bd.pendingCount ?? 0,
      totalSuggestions: bd.totalSuggestions ?? 0,
    },
    byProvider: (raw.byProvider ?? []).map((p) => ({
      staffUserId: p.staffUserId ?? '',
      acceptedCount: p.acceptedCount ?? 0,
      rejectedCount: p.rejectedCount ?? 0,
      substitutedCount: p.substitutedCount ?? 0,
      totalReviewed: p.totalReviewed ?? 0,
      agreementRatePercent: p.agreementRatePercent ?? null,
    })),
    sessions: (raw.sessions ?? []).map((s) => ({
      patientId: s.patientId ?? '',
      totalSuggestions: s.totalSuggestions ?? 0,
      acceptedCount: s.acceptedCount ?? 0,
      rejectedCount: s.rejectedCount ?? 0,
      substitutedCount: s.substitutedCount ?? 0,
      pendingCount: s.pendingCount ?? 0,
      isComplete: s.isComplete ?? false,
      finalAgreementRatePercent: s.finalAgreementRatePercent ?? null,
      lastReviewedAt: s.lastReviewedAt ?? null,
    })),
    recentlyRejected: (raw.recentlyRejected ?? []).map((r) => ({
      suggestionId: r.suggestionId ?? '',
      patientId: r.patientId ?? '',
      codeType: r.codeType ?? 'ICD10',
      codeValue: r.codeValue ?? '',
      codeDescription: r.codeDescription ?? '',
      confidenceScore: r.confidenceScore ?? 0,
      rejectReason: r.rejectReason ?? null,
      rejectedBy: r.rejectedBy ?? null,
      rejectedAt: r.rejectedAt ?? null,
    })),
    totalSessionCount: raw.totalSessionCount ?? 0,
    computedAtUtc: raw.computedAtUtc ?? new Date().toISOString(),
  }
}

export interface AgreementDashboardParams {
  recentRejectionLimit?: number
  sessionLimit?: number
  staffUserId?: string
  fromUtc?: string
  toUtc?: string
}

/**
 * Fetch SCR-023 agreement-rate admin dashboard.
 * GET /api/v1/admin/agreement-rate/dashboard
 * Admin-role only — passes optional query params for filtering.
 */
export async function getAgreementRateDashboard(
  accessToken: string,
  params: AgreementDashboardParams = {},
): Promise<AgreementRateDashboardApiResult> {
  try {
    const queryParams = new URLSearchParams()

    if (params.recentRejectionLimit !== undefined) {
      queryParams.set('recentRejectionLimit', String(params.recentRejectionLimit))
    }

    if (params.sessionLimit !== undefined) {
      queryParams.set('sessionLimit', String(params.sessionLimit))
    }

    if (params.staffUserId) {
      queryParams.set('staffUserId', params.staffUserId)
    }

    if (params.fromUtc) {
      queryParams.set('fromUtc', params.fromUtc)
    }

    if (params.toUtc) {
      queryParams.set('toUtc', params.toUtc)
    }

    const qs = queryParams.toString()
    const url = `/api/v1/admin/agreement-rate/dashboard${qs ? `?${qs}` : ''}`

    const raw = await apiRequest<RawDashboard>(url, { accessToken })
    return { ok: true, data: mapDashboard(raw ?? {}) }
  } catch (err) {
    if (err instanceof Error && 'status' in err) {
      const e = err as Error & { status: number; code?: string | null }

      return {
        ok: false,
        error: {
          status: e.status,
          code: e.code ?? null,
          message: e.message,
        },
      }
    }

    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error fetching agreement rate dashboard.',
      },
    }
  }
}
