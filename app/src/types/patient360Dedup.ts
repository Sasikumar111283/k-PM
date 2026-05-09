export type Patient360Category = 'Vitals' | 'Medications' | 'Diagnoses' | 'Allergies'

export type AiBadgeVariant =
  | 'ai-suggested'
  | 'confirmed'
  | 'pending-review'
  | 'dedup-pending'
  | 'canonical'

export interface Patient360SourceReference {
  canonicalDataPointId: string
  sourceDocumentIds: string[]
}

export interface Patient360PendingDedupItem {
  dataPointId: string
  category: Patient360Category
  fieldName: string
  reason: string
}

export interface Patient360DataPoint {
  dataPointId: string
  category: Patient360Category
  fieldName: string
  fieldValue: string
  observedAtUtc: string | null
  isCanonical: boolean
  isDuplicateDerived: boolean
  mergedIntoDataPointId: string | null
  isDedupPending: boolean
  sourceDocumentIds: string[]
  badgeVariant: AiBadgeVariant
}

export interface Patient360Profile {
  patientId: string
  refreshedAtUtc: string
  totalDataPointCount: number
  duplicateLinksApplied: number
  pendingDedupCount: number
  maxDedupChainDepth: number
  source: 'api' | 'fallback'
  sourceMessage: string | null
  dataPoints: Patient360DataPoint[]
}

export interface Patient360DedupApiError {
  status: number
  code: string | null
  message: string
}

export type Patient360DedupApiResult =
  | {
      ok: true
      data: Patient360Profile
    }
  | {
      ok: false
      error: Patient360DedupApiError
    }
