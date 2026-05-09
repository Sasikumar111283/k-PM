import { HttpClientError, apiRequest } from './httpClient'
import type {
  Patient360Category,
  Patient360DataPoint,
  Patient360DedupApiResult,
  Patient360PendingDedupItem,
  Patient360Profile,
  Patient360SourceReference,
} from '../types/patient360Dedup'

interface RawAggregatedCategorySummary {
  category?: string
  totalCount?: number
}

interface RawCanonicalSourceReference {
  canonicalDataPointId?: string
  sourceDocumentIds?: unknown[]
}

interface RawPendingItem {
  dataPointId?: string
  category?: string
  fieldName?: string
  reason?: string
}

interface RawPatient360Payload {
  patientId?: string
  refreshedAtUtc?: string
  totalDataPointCount?: number
  duplicateLinksApplied?: number
  pendingDedupCount?: number
  maxDedupChainDepth?: number
  categories?: RawAggregatedCategorySummary[]
  canonicalSourceReferences?: RawCanonicalSourceReference[]
  pendingDedupItems?: RawPendingItem[]
  dataPoints?: unknown[]
}

const defaultFallbackMessage =
  'SCR-017 endpoint not available yet. Showing dedup-aware fallback preview from aggregation metadata.'

function normalizeCategory(value: string | undefined): Patient360Category {
  const normalized = (value ?? '').trim().toLowerCase()

  if (normalized.startsWith('vital')) {
    return 'Vitals'
  }

  if (normalized.startsWith('med')) {
    return 'Medications'
  }

  if (normalized.startsWith('diag')) {
    return 'Diagnoses'
  }

  return 'Allergies'
}

function normalizeGuid(value: unknown): string {
  if (typeof value !== 'string' || !value.trim()) {
    return ''
  }

  return value.trim()
}

function toCanonicalSourceReferences(payload: RawPatient360Payload): Patient360SourceReference[] {
  return (payload.canonicalSourceReferences ?? [])
    .map((entry) => {
      const canonicalDataPointId = normalizeGuid(entry.canonicalDataPointId)
      const sourceDocumentIds = (entry.sourceDocumentIds ?? [])
        .map((documentId) => normalizeGuid(documentId))
        .filter(Boolean)

      return {
        canonicalDataPointId,
        sourceDocumentIds,
      }
    })
    .filter((entry) => entry.canonicalDataPointId)
}

function toPendingItems(payload: RawPatient360Payload): Patient360PendingDedupItem[] {
  return (payload.pendingDedupItems ?? [])
    .map((entry) => ({
      dataPointId: normalizeGuid(entry.dataPointId),
      category: normalizeCategory(entry.category),
      fieldName: entry.fieldName?.trim() || 'Clinical field',
      reason: entry.reason?.trim() || 'Deduplication pending - embedding unavailable',
    }))
    .filter((entry) => entry.dataPointId)
}

function buildFallbackDataPoints(
  categories: RawAggregatedCategorySummary[],
  sourceReferences: Patient360SourceReference[],
  pendingItems: Patient360PendingDedupItem[],
): Patient360DataPoint[] {
  const dataPoints: Patient360DataPoint[] = []

  sourceReferences.forEach((reference, index) => {
    const categoryHint = categories[index % Math.max(categories.length, 1)]
    const category = normalizeCategory(categoryHint?.category)

    dataPoints.push({
      dataPointId: reference.canonicalDataPointId,
      category,
      fieldName: `${category} summary ${index + 1}`,
      fieldValue: 'Canonical consolidated clinical entry',
      observedAtUtc: null,
      isCanonical: true,
      isDuplicateDerived: false,
      mergedIntoDataPointId: null,
      isDedupPending: false,
      sourceDocumentIds: reference.sourceDocumentIds,
      badgeVariant: 'canonical',
    })
  })

  pendingItems.forEach((item) => {
    dataPoints.push({
      dataPointId: item.dataPointId,
      category: item.category,
      fieldName: item.fieldName,
      fieldValue: 'Awaiting embedding before deduplication can complete.',
      observedAtUtc: null,
      isCanonical: false,
      isDuplicateDerived: false,
      mergedIntoDataPointId: null,
      isDedupPending: true,
      sourceDocumentIds: [],
      badgeVariant: 'dedup-pending',
    })
  })

  return dataPoints
}

function normalizeDataPoints(payload: RawPatient360Payload): Patient360DataPoint[] {
  if (!Array.isArray(payload.dataPoints) || payload.dataPoints.length === 0) {
    return buildFallbackDataPoints(
      payload.categories ?? [],
      toCanonicalSourceReferences(payload),
      toPendingItems(payload),
    )
  }

  const sourceMap = new Map<string, string[]>()
  toCanonicalSourceReferences(payload).forEach((item) => {
    sourceMap.set(item.canonicalDataPointId, item.sourceDocumentIds)
  })

  const pendingSet = new Set(toPendingItems(payload).map((item) => item.dataPointId))

  return payload.dataPoints
    .map((raw): Patient360DataPoint | null => {
      if (!raw || typeof raw !== 'object') {
        return null
      }

      const entry = raw as Record<string, unknown>
      const dataPointId = normalizeGuid(entry.dataPointId)
      const mergedIntoDataPointId = normalizeGuid(entry.mergedIntoDataPointId) || null
      const isDuplicateDerived = Boolean(entry.isDuplicate) || Boolean(mergedIntoDataPointId)
      const isCanonical = !isDuplicateDerived || Boolean(entry.isCanonical)
      const isDedupPending = Boolean(entry.isDedupPending) || pendingSet.has(dataPointId)

      const sourceDocumentIds =
        sourceMap.get(dataPointId) ??
        (Array.isArray(entry.sourceDocumentIds)
          ? entry.sourceDocumentIds.map((id) => normalizeGuid(id)).filter(Boolean)
          : [])

      return {
        dataPointId,
        category: normalizeCategory(String(entry.category ?? '')),
        fieldName: String(entry.fieldName ?? 'Clinical field'),
        fieldValue: String(entry.fieldValue ?? ''),
        observedAtUtc: typeof entry.extractedAtUtc === 'string' ? entry.extractedAtUtc : null,
        isCanonical,
        isDuplicateDerived,
        mergedIntoDataPointId,
        isDedupPending,
        sourceDocumentIds,
        badgeVariant: isDedupPending ? 'dedup-pending' : isCanonical ? 'canonical' : 'ai-suggested',
      }
    })
    .filter((item): item is Patient360DataPoint => item !== null && Boolean(item.dataPointId))
}

function toProfile(payload: RawPatient360Payload, source: 'api' | 'fallback', message: string | null): Patient360Profile {
  return {
    patientId: payload.patientId?.trim() || '',
    refreshedAtUtc: payload.refreshedAtUtc?.trim() || new Date().toISOString(),
    totalDataPointCount: payload.totalDataPointCount ?? 0,
    duplicateLinksApplied: payload.duplicateLinksApplied ?? 0,
    pendingDedupCount: payload.pendingDedupCount ?? 0,
    maxDedupChainDepth: payload.maxDedupChainDepth ?? 0,
    source,
    sourceMessage: message,
    dataPoints: normalizeDataPoints(payload),
  }
}

function createFallbackProfile(patientId: string, message: string): Patient360Profile {
  const fallbackPayload: RawPatient360Payload = {
    patientId,
    refreshedAtUtc: new Date().toISOString(),
    totalDataPointCount: 3,
    duplicateLinksApplied: 1,
    pendingDedupCount: 1,
    maxDedupChainDepth: 1,
    categories: [
      { category: 'Vital', totalCount: 1 },
      { category: 'Medication', totalCount: 1 },
      { category: 'Diagnosis', totalCount: 1 },
    ],
    canonicalSourceReferences: [
      {
        canonicalDataPointId: '7ce715f4-3f37-4d66-9549-2b9564dd5a2d',
        sourceDocumentIds: [
          'cfd2aac9-0f6e-4dbf-87f3-2ad58b4044a2',
          'd1f6f7d8-2e77-4d2f-96d9-4f0f97bb6ce0',
        ],
      },
      {
        canonicalDataPointId: 'f726d5c2-9af6-49b6-ad95-cdcd497c3f62',
        sourceDocumentIds: ['5349da75-c6e1-4f7c-8445-1ad35c1ea5f3'],
      },
    ],
    pendingDedupItems: [
      {
        dataPointId: 'cf440f30-3897-430f-aea8-f46e4ae45f78',
        category: 'Allergy',
        fieldName: 'Allergy',
        reason: 'Deduplication pending - embedding unavailable',
      },
    ],
  }

  return toProfile(fallbackPayload, 'fallback', message)
}

export async function getPatient360DedupProfile(
  accessToken: string,
  patientId: string,
): Promise<Patient360DedupApiResult> {
  try {
    const payload = await apiRequest<RawPatient360Payload>(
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
        data: createFallbackProfile(patientId, defaultFallbackMessage),
      }
    }

    return {
      ok: false,
      error: {
        status: error instanceof HttpClientError ? error.status : 0,
        code: error instanceof HttpClientError ? error.code : 'NETWORK_ERROR',
        message:
          error instanceof Error
            ? error.message
            : 'Unable to load SCR-017 profile details right now.',
      },
    }
  }
}
