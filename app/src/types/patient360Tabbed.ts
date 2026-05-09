export const patient360TabOrder = ['Vitals', 'Medications', 'Diagnoses', 'Allergies'] as const

export type Patient360Category = (typeof patient360TabOrder)[number]

export type Patient360ReviewStatus = 'ai-unconfirmed' | 'confirmed' | 'unreviewed'

export type AiBadgeVariant =
  | 'ai-unconfirmed'
  | 'confirmed'
  | 'unreviewed'
  | 'ai-suggested'
  | 'pending-review'
  | 'dedup-pending'
  | 'canonical'

export interface Patient360Citation {
  sourceDocumentId: string
  sourceDocumentName: string
  extractedTextSnippet: string
  relatedSourceDocumentIds: string[]
}

export interface Patient360TabItem {
  dataPointId: string
  category: Patient360Category
  fieldName: string
  fieldValue: string
  extractedAtUtc: string
  reviewStatus: Patient360ReviewStatus
  reviewStatusLabel: string
  citation: Patient360Citation
}

export interface Patient360CategoryTab {
  category: Patient360Category
  totalCount: number
  items: Patient360TabItem[]
  emptyStateMessage: string
}

export interface Patient360CategorySummary {
  category: Patient360Category
  totalCount: number
  duplicateCount: number
}

export interface Patient360TabbedProfile {
  patientId: string
  refreshedAtUtc: string
  totalDataPointCount: number
  duplicateLinksApplied: number
  pendingDedupCount: number
  maxDedupChainDepth: number
  processingInProgress: boolean
  categories: Patient360CategorySummary[]
  tabs: Record<Patient360Category, Patient360CategoryTab>
  dataPoints: Patient360TabItem[]
  source: 'api' | 'fallback'
  sourceMessage: string | null
}

export interface Patient360TabbedApiError {
  status: number
  code: string | null
  message: string
}

export type Patient360TabbedApiResult =
  | {
      ok: true
      data: Patient360TabbedProfile
    }
  | {
      ok: false
      error: Patient360TabbedApiError
    }