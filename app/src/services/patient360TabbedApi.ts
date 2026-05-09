import { HttpClientError, apiRequest } from './httpClient'
import type {
  Patient360Category,
  Patient360CategorySummary,
  Patient360CategoryTab,
  Patient360TabItem,
  Patient360TabbedApiResult,
  Patient360TabbedProfile,
} from '../types/patient360Tabbed'

interface RawCitation {
  sourceDocumentId?: string
  sourceDocumentName?: string
  extractedTextSnippet?: string
  relatedSourceDocumentIds?: unknown[]
}

interface RawTabItem {
  dataPointId?: string
  category?: string
  fieldName?: string
  fieldValue?: string
  extractedAtUtc?: string
  reviewStatus?: string
  reviewStatusLabel?: string
  citation?: RawCitation
}

interface RawCategorySummary {
  category?: string
  totalCount?: number
  duplicateCount?: number
}

interface RawCategoryTab {
  category?: string
  totalCount?: number
  items?: RawTabItem[]
  emptyStateMessage?: string
}

interface RawPatient360TabbedPayload {
  patientId?: string
  refreshedAtUtc?: string
  totalDataPointCount?: number
  duplicateLinksApplied?: number
  pendingDedupCount?: number
  maxDedupChainDepth?: number
  processingInProgress?: boolean
  categories?: RawCategorySummary[]
  vitals?: RawCategoryTab
  medications?: RawCategoryTab
  diagnoses?: RawCategoryTab
  allergies?: RawCategoryTab
  dataPoints?: RawTabItem[]
  source?: 'api' | 'fallback'
  sourceMessage?: string | null
}

const categoryOrder: Patient360Category[] = ['Vitals', 'Medications', 'Diagnoses', 'Allergies']
const fallbackMessage = 'SCR-017 projection endpoint is not yet reachable. Showing local fallback view.'

function normalizeCategory(value: string | undefined): Patient360Category {
  const normalized = (value ?? '').trim().toLowerCase()

  if (normalized.startsWith('vital')) return 'Vitals'
  if (normalized.startsWith('med')) return 'Medications'
  if (normalized.startsWith('diag')) return 'Diagnoses'
  return 'Allergies'
}

function normalizeGuid(value: unknown): string {
  return typeof value === 'string' ? value.trim() : ''
}

function toReviewStatus(value: string | undefined): Patient360TabItem['reviewStatus'] {
  const normalized = (value ?? '').trim().toLowerCase()

  if (normalized === 'confirmed') {
    return 'confirmed'
  }

  if (normalized === 'unreviewed') {
    return 'unreviewed'
  }

  return 'ai-unconfirmed'
}

function buildTabs(payload: RawPatient360TabbedPayload): Patient360TabbedProfile['tabs'] {
  const tabs = categoryOrder.reduce((accumulator, category) => {
    accumulator[category] = {
      category,
      totalCount: 0,
      items: [],
      emptyStateMessage:
        'No clinical data extracted yet — upload PDF documents to populate this view',
    }
    return accumulator
  }, {} as Record<Patient360Category, Patient360CategoryTab>)

  const tabPayloads = [
    payload.vitals,
    payload.medications,
    payload.diagnoses,
    payload.allergies,
  ]

  categoryOrder.forEach((category, index) => {
    const tabPayload = tabPayloads[index]
    const items = (tabPayload?.items ?? []).map((item) => normalizeItem(item, category))

    tabs[category] = {
      category,
      totalCount: tabPayload?.totalCount ?? items.length,
      items,
      emptyStateMessage:
        tabPayload?.emptyStateMessage?.trim() ||
        'No clinical data extracted yet — upload PDF documents to populate this view',
    }
  })

  return tabs
}

function normalizeItem(raw: RawTabItem, category: Patient360Category): Patient360TabItem {
  const citation = raw.citation ?? {}
  return {
    dataPointId: normalizeGuid(raw.dataPointId),
    category: normalizeCategory(raw.category ?? category),
    fieldName: raw.fieldName?.trim() || 'Clinical field',
    fieldValue: raw.fieldValue?.trim() || '',
    extractedAtUtc: raw.extractedAtUtc?.trim() || new Date().toISOString(),
    reviewStatus: toReviewStatus(raw.reviewStatus),
    reviewStatusLabel: raw.reviewStatusLabel?.trim() || 'Unreviewed',
    citation: {
      sourceDocumentId: normalizeGuid(citation.sourceDocumentId),
      sourceDocumentName: citation.sourceDocumentName?.trim() || 'Source document',
      extractedTextSnippet: citation.extractedTextSnippet?.trim() || raw.fieldValue?.trim() || '',
      relatedSourceDocumentIds: (citation.relatedSourceDocumentIds ?? [])
        .map((value) => normalizeGuid(value))
        .filter(Boolean),
    },
  }
}

function buildCategorySummaries(payload: RawPatient360TabbedPayload): Patient360CategorySummary[] {
  const summaries = payload.categories ?? []

  return categoryOrder.map((category) => {
    const summary = summaries.find((item) => normalizeCategory(item.category) === category)
    return {
      category,
      totalCount: summary?.totalCount ?? 0,
      duplicateCount: summary?.duplicateCount ?? 0,
    }
  })
}

function toProfile(payload: RawPatient360TabbedPayload, source: 'api' | 'fallback', sourceMessage: string | null): Patient360TabbedProfile {
  const tabs = buildTabs(payload)
  const dataPoints = categoryOrder.flatMap((category) => tabs[category].items)

  return {
    patientId: payload.patientId?.trim() || '',
    refreshedAtUtc: payload.refreshedAtUtc?.trim() || new Date().toISOString(),
    totalDataPointCount: payload.totalDataPointCount ?? dataPoints.length,
    duplicateLinksApplied: payload.duplicateLinksApplied ?? 0,
    pendingDedupCount: payload.pendingDedupCount ?? 0,
    maxDedupChainDepth: payload.maxDedupChainDepth ?? 0,
    processingInProgress: payload.processingInProgress ?? false,
    categories: buildCategorySummaries(payload),
    tabs,
    dataPoints,
    source,
    sourceMessage,
  }
}

function buildFallbackProfile(patientId: string, message: string): Patient360TabbedProfile {
  const base: RawPatient360TabbedPayload = {
    patientId,
    refreshedAtUtc: new Date().toISOString(),
    totalDataPointCount: 4,
    duplicateLinksApplied: 1,
    pendingDedupCount: 1,
    maxDedupChainDepth: 1,
    processingInProgress: false,
    categories: [
      { category: 'Vitals', totalCount: 1, duplicateCount: 0 },
      { category: 'Medications', totalCount: 1, duplicateCount: 0 },
      { category: 'Diagnoses', totalCount: 1, duplicateCount: 0 },
      { category: 'Allergies', totalCount: 1, duplicateCount: 0 },
    ],
    vitals: {
      category: 'Vitals',
      totalCount: 1,
      items: [
        {
          dataPointId: '11111111-1111-1111-1111-111111111111',
          category: 'Vitals',
          fieldName: 'Blood Pressure',
          fieldValue: '118/76',
          extractedAtUtc: new Date().toISOString(),
          reviewStatus: 'confirmed',
          reviewStatusLabel: '✓ Confirmed',
          citation: {
            sourceDocumentId: 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
            sourceDocumentName: 'Fallback PDF',
            extractedTextSnippet: 'Blood pressure: 118/76',
            relatedSourceDocumentIds: ['aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'],
          },
        },
      ],
    },
    medications: { category: 'Medications', totalCount: 1, items: [], emptyStateMessage: '' },
    diagnoses: { category: 'Diagnoses', totalCount: 1, items: [], emptyStateMessage: '' },
    allergies: { category: 'Allergies', totalCount: 1, items: [], emptyStateMessage: '' },
  }

  return toProfile(base, 'fallback', message)
}

export async function getPatient360TabbedProfile(
  accessToken: string,
  patientId: string,
): Promise<Patient360TabbedApiResult> {
  try {
    const payload = await apiRequest<RawPatient360TabbedPayload>(
      `/api/v1/staff/patients/${encodeURIComponent(patientId)}/clinical-profile`,
      {
        method: 'GET',
        accessToken,
      },
    )

    return {
      ok: true,
      data: toProfile(payload, 'api', null),
    }
  } catch (error) {
    if (error instanceof HttpClientError && error.status === 404) {
      return {
        ok: true,
        data: buildFallbackProfile(patientId, fallbackMessage),
      }
    }

    return {
      ok: false,
      error: {
        status: error instanceof HttpClientError ? error.status : 0,
        code: error instanceof HttpClientError ? error.code : 'NETWORK_ERROR',
        message: error instanceof Error ? error.message : 'Unable to load SCR-017 profile details right now.',
      },
    }
  }
}