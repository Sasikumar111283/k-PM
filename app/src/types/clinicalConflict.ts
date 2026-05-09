import type { Patient360Category, Patient360Citation } from './patient360Tabbed'

export type ClinicalConflictSeverity = 'Critical' | 'High'

export type ClinicalConflictType = 'MedicationInteraction' | 'DiagnosisContradiction'

export interface ClinicalConflictDataPoint {
  dataPointId: string
  category: Patient360Category
  fieldName: string
  fieldValue: string
  sourceDocumentId: string
  sourceDocumentName: string
  extractedAtUtc: string
  citation: Patient360Citation
}

export interface ClinicalConflictRecord {
  conflictId: string
  patientId: string
  conflictType: ClinicalConflictType
  severity: ClinicalConflictSeverity
  detectedAtUtc: string
  isAcknowledged: boolean
  acknowledgedBy: string | null
  summary: string
  dataPointA: ClinicalConflictDataPoint
  dataPointB: ClinicalConflictDataPoint
}

export interface ClinicalConflictCollection {
  patientId: string
  refreshedAtUtc: string
  conflicts: ClinicalConflictRecord[]
  datasetUnavailable: boolean
  warningMessage: string | null
}

export interface ClinicalConflictApiError {
  status: number
  code: string | null
  message: string
}

export type ClinicalConflictApiResult<T> =
  | {
      ok: true
      data: T
    }
  | {
      ok: false
      error: ClinicalConflictApiError
    }

export function formatConflictTypeLabel(conflictType: ClinicalConflictType): string {
  switch (conflictType) {
    case 'MedicationInteraction':
      return 'Medication interaction'
    case 'DiagnosisContradiction':
      return 'Diagnosis contradiction'
    default:
      return conflictType
  }
}

export function formatConflictSeverityLabel(severity: ClinicalConflictSeverity): string {
  return severity
}

export function getConflictSeverityTone(severity: ClinicalConflictSeverity): 'critical' | 'warning' {
  return severity === 'Critical' ? 'critical' : 'warning'
}

export function isAcknowledgedConflict(conflict: ClinicalConflictRecord): boolean {
  return conflict.isAcknowledged
}
