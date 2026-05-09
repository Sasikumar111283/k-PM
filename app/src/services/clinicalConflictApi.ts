import { HttpClientError, apiRequest } from './httpClient'
import type {
  ClinicalConflictApiError,
  ClinicalConflictApiResult,
  ClinicalConflictCollection,
  ClinicalConflictRecord,
  ClinicalConflictSeverity,
  ClinicalConflictType,
} from '../types/clinicalConflict'
import type { Patient360Citation, Patient360Category } from '../types/patient360Tabbed'

interface RawConflictCitation {
  sourceDocumentId?: string
  sourceDocumentName?: string
  extractedTextSnippet?: string
  relatedSourceDocumentIds?: unknown[]
}

interface RawConflictPoint {
  dataPointId?: string
  category?: string
  fieldName?: string
  fieldValue?: string
  sourceDocumentId?: string
  sourceDocumentName?: string
  extractedAtUtc?: string
}

interface RawConflictRecord {
  conflictId?: string
  patientId?: string
  conflictType?: string
  severity?: string
  detectedAtUtc?: string
  detectedAt?: string
  isAcknowledged?: boolean
  acknowledgedBy?: string | null
  summary?: string
  dataPointA?: RawConflictPoint
  dataPointB?: RawConflictPoint
  dataPointId_A?: string
  dataPointId_B?: string
}

interface RawConflictCollection {
  conflicts?: RawConflictRecord[]
  datasetUnavailable?: boolean
  warningMessage?: string | null
}

const datasetUnavailableMessage =
  'Conflict alerts are temporarily unavailable while the interaction dataset loads. Profile details remain available.'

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
  return typeof value === 'string' ? value.trim() : ''
}

function normalizeConflictType(value: string | undefined): ClinicalConflictType {
  return value === 'DiagnosisContradiction' ? 'DiagnosisContradiction' : 'MedicationInteraction'
}

function normalizeSeverity(value: string | undefined): ClinicalConflictSeverity {
  return value === 'High' ? 'High' : 'Critical'
}

function mapCitation(point: RawConflictPoint): Patient360Citation {
  const sourceDocumentId = normalizeGuid(point.sourceDocumentId)
  const sourceDocumentName = point.sourceDocumentName?.trim() || 'Source document'
  const extractedTextSnippet = point.fieldValue?.trim() || point.fieldName?.trim() || 'Clinical note snippet unavailable'

  return {
    sourceDocumentId,
    sourceDocumentName,
    extractedTextSnippet,
    relatedSourceDocumentIds: sourceDocumentId ? [sourceDocumentId] : [],
  }
}

function mapPoint(point: RawConflictPoint | undefined, fallbackDataPointId: string | null): ClinicalConflictRecord['dataPointA'] {
  const safePoint = point ?? {}
  const dataPointId = normalizeGuid(safePoint.dataPointId) || fallbackDataPointId || ''

  return {
    dataPointId,
    category: normalizeCategory(safePoint.category),
    fieldName: safePoint.fieldName?.trim() || 'Clinical field',
    fieldValue: safePoint.fieldValue?.trim() || '',
    sourceDocumentId: normalizeGuid(safePoint.sourceDocumentId),
    sourceDocumentName: safePoint.sourceDocumentName?.trim() || 'Source document',
    extractedAtUtc: safePoint.extractedAtUtc?.trim() || new Date().toISOString(),
    citation: mapCitation(safePoint),
  }
}

function mapConflict(record: RawConflictRecord): ClinicalConflictRecord | null {
  const conflictId = normalizeGuid(record.conflictId)
  const patientId = normalizeGuid(record.patientId)
  if (!conflictId || !patientId) {
    return null
  }

  const dataPointA = mapPoint(record.dataPointA, normalizeGuid(record.dataPointId_A))
  const dataPointB = mapPoint(record.dataPointB, normalizeGuid(record.dataPointId_B))

  if (!dataPointA.dataPointId || !dataPointB.dataPointId) {
    return null
  }

  return {
    conflictId,
    patientId,
    conflictType: normalizeConflictType(record.conflictType),
    severity: normalizeSeverity(record.severity),
    detectedAtUtc: record.detectedAtUtc?.trim() || record.detectedAt?.trim() || new Date().toISOString(),
    isAcknowledged: Boolean(record.isAcknowledged),
    acknowledgedBy: record.acknowledgedBy?.trim() || null,
    summary:
      record.summary?.trim() ||
      (normalizeConflictType(record.conflictType) === 'DiagnosisContradiction'
        ? 'Diagnosis contradiction detected.'
        : 'Medication interaction detected.'),
    dataPointA,
    dataPointB,
  }
}

function mapApiError(error: unknown, fallbackMessage: string): ClinicalConflictApiError {
  if (error instanceof HttpClientError) {
    return {
      status: error.status,
      code: error.code,
      message: error.message,
    }
  }

  return {
    status: 0,
    code: 'NETWORK_ERROR',
    message: error instanceof Error ? error.message : fallbackMessage,
  }
}

function isDatasetUnavailable(error: unknown): boolean {
  if (!(error instanceof HttpClientError)) {
    return false
  }

  return error.status === 503 || error.status === 502 || error.status === 504 || error.code === 'CONFLICT_DATASET_UNAVAILABLE'
}

export async function getClinicalConflicts(
  accessToken: string,
  patientId: string,
): Promise<ClinicalConflictApiResult<ClinicalConflictCollection>> {
  try {
    const payload = await apiRequest<RawConflictRecord[] | RawConflictCollection>(
      `/api/v1/staff/patients/${encodeURIComponent(patientId)}/conflicts`,
      {
        method: 'GET',
        accessToken,
      },
    )

    const rawConflicts = Array.isArray(payload) ? payload : payload.conflicts ?? []
    const conflicts = rawConflicts.map(mapConflict).filter((item): item is ClinicalConflictRecord => item !== null)

    return {
      ok: true,
      data: {
        patientId,
        refreshedAtUtc: new Date().toISOString(),
        conflicts,
        datasetUnavailable: Boolean(!Array.isArray(payload) && payload.datasetUnavailable),
        warningMessage: !Array.isArray(payload) && payload.warningMessage ? payload.warningMessage : null,
      },
    }
  } catch (error) {
    if (isDatasetUnavailable(error)) {
      return {
        ok: true,
        data: {
          patientId,
          refreshedAtUtc: new Date().toISOString(),
          conflicts: [],
          datasetUnavailable: true,
          warningMessage: datasetUnavailableMessage,
        },
      }
    }

    return {
      ok: false,
      error: mapApiError(error, 'Unable to load clinical conflicts.'),
    }
  }
}

export async function acknowledgeClinicalConflict(
  accessToken: string,
  conflictId: string,
): Promise<ClinicalConflictApiResult<ClinicalConflictRecord>> {
  try {
    const payload = await apiRequest<RawConflictRecord>(
      `/api/v1/staff/conflicts/${encodeURIComponent(conflictId)}/acknowledge`,
      {
        method: 'POST',
        accessToken,
      },
    )

    const conflict = mapConflict(payload)
    if (!conflict) {
      throw new Error('Ack response was missing conflict details.')
    }

    return {
      ok: true,
      data: conflict,
    }
  } catch (error) {
    return {
      ok: false,
      error: mapApiError(error, 'Unable to acknowledge the clinical conflict.'),
    }
  }
}
