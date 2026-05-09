export const MAX_DOCUMENT_FILES = 10
export const MAX_DOCUMENT_FILE_SIZE_BYTES = 20 * 1024 * 1024

export type UploadItemStatus =
  | 'pending'
  | 'invalid'
  | 'uploading'
  | 'queued'
  | 'failed'

export interface UploadItem {
  id: string
  file: File
  fileName: string
  fileSizeBytes: number
  progressPercent: number
  status: UploadItemStatus
  code: string | null
  message: string | null
  documentId: string | null
  canRetry: boolean
}

export interface ClinicalDocumentUploadFileResult {
  fileName: string
  isSuccess: boolean
  processingStatus: string
  documentId: string | null
  code: string | null
  message: string | null
}

export interface ClinicalDocumentUploadResponse {
  code: string
  message: string
  acceptedCount: number
  rejectedCount: number
  queueBacklogDetected: boolean
  estimatedProcessingMinutes: number | null
  estimatedProcessingNotice: string | null
  files: ClinicalDocumentUploadFileResult[]
}

export interface ClinicalDocumentUploadApiError {
  status: number
  code: string | null
  message: string
}

export type ClinicalDocumentUploadResult =
  | { ok: true; data: ClinicalDocumentUploadResponse }
  | { ok: false; error: ClinicalDocumentUploadApiError }
