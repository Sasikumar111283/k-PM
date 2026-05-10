import { useCallback, useEffect, useMemo, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import InlineAlert from '../../components/common/InlineAlert'
import DocumentUploadZone from '../../components/documents/DocumentUploadZone'
import UploadQueueList from '../../components/documents/UploadQueueList'
import { useAuthSession } from '../../context/AuthSessionContext'
import { uploadClinicalDocuments } from '../../services/clinicalDocumentUploadApi'
import {
  MAX_DOCUMENT_FILES,
  MAX_DOCUMENT_FILE_SIZE_BYTES,
  type ClinicalDocumentUploadFileResult,
  type UploadItem,
} from '../../types/clinicalDocumentUpload'
import '../../styles/accessibility.css'
import '../../components/booking/slot-search.css'
import './document-upload.css'

const aiUnavailableCodes = new Set([
  'AI_PIPELINE_UNAVAILABLE',
  'AI_UNAVAILABLE',
  'CIRCUIT_BREAKER_OPEN',
])

function createUploadItemId(): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID()
  }

  return `${Date.now()}-${Math.random().toString(16).slice(2)}`
}

function decodeJwtSubject(accessToken: string): string | null {
  const parts = accessToken.split('.')
  if (parts.length < 2) {
    return null
  }

  try {
    const base64Payload = parts[1].replace(/-/g, '+').replace(/_/g, '/')
    const padded = base64Payload.padEnd(base64Payload.length + ((4 - (base64Payload.length % 4)) % 4), '=')
    const json = atob(padded)
    const payload = JSON.parse(json) as { sub?: string; nameid?: string; nameidentifier?: string }
    return payload.sub ?? payload.nameid ?? payload.nameidentifier ?? null
  } catch {
    return null
  }
}

function isPdfByExtension(fileName: string): boolean {
  return fileName.trim().toLowerCase().endsWith('.pdf')
}

function isPdfByMimeType(mimeType: string): boolean {
  if (!mimeType) {
    return true
  }

  return mimeType.toLowerCase() === 'application/pdf'
}

function getManualCodingHref(role: 'Patient' | 'Staff' | 'Admin' | null): string {
  if (role === 'Staff') {
    return '/staff/dashboard'
  }

  if (role === 'Admin') {
    return '/admin/dashboard'
  }

  return '/patient/dashboard'
}

function toUploadItem(file: File, status: UploadItem['status'], code: string | null, message: string | null): UploadItem {
  return {
    id: createUploadItemId(),
    file,
    fileName: file.name,
    fileSizeBytes: file.size,
    progressPercent: status === 'pending' ? 0 : 1,
    status,
    code,
    message,
    documentId: null,
    canRetry: false,
  }
}

function takeFirstMatchingResult(
  fileResults: ClinicalDocumentUploadFileResult[],
  fileName: string,
): ClinicalDocumentUploadFileResult | null {
  const index = fileResults.findIndex((entry) => entry.fileName === fileName)
  if (index < 0) {
    return null
  }

  const [match] = fileResults.splice(index, 1)
  return match
}

export default function DocumentUploadPage() {
  const { session } = useAuthSession()
  const [searchParams] = useSearchParams()
  const [uploadItems, setUploadItems] = useState<UploadItem[]>([])
  const [queueNotice, setQueueNotice] = useState<string | null>(null)
  const [pageError, setPageError] = useState<string | null>(null)
  const [showAiUnavailableBanner, setShowAiUnavailableBanner] = useState(false)

  const patientIdFromToken = useMemo(() => {
    if (!session?.accessToken) {
      return null
    }

    return decodeJwtSubject(session.accessToken)
  }, [session?.accessToken])

  const selectedPatientId = useMemo(() => {
    if (!session) {
      return null
    }

    if (session.role === 'Patient') {
      return patientIdFromToken
    }

    const patientId = searchParams.get('patientId')
    return patientId && patientId.trim() ? patientId.trim() : null
  }, [patientIdFromToken, searchParams, session])

  useEffect(() => {
    document.title = 'Clinical Document Upload | PatientAccess'
  }, [])

  const isUploading = uploadItems.some((item) => item.status === 'uploading')

  const processUploadBatch = useCallback(
    async (batchItems: UploadItem[]) => {
      if (!session?.accessToken || !selectedPatientId || batchItems.length === 0) {
        return
      }

      const sizeOffsets = batchItems.reduce<number[]>((offsets, _item, index) => {
        if (index === 0) {
          offsets.push(0)
          return offsets
        }

        offsets.push(offsets[index - 1] + batchItems[index - 1].fileSizeBytes)
        return offsets
      }, [])

      const totalBatchBytes = batchItems.reduce((sum, item) => sum + item.fileSizeBytes, 0)
      const batchIds = new Set(batchItems.map((item) => item.id))

      setUploadItems((previous) =>
        previous.map((item) =>
          batchIds.has(item.id)
            ? {
                ...item,
                status: 'uploading',
                progressPercent: 1,
                code: null,
                message: 'Uploading document...',
                canRetry: false,
              }
            : item,
        ),
      )

      const result = await uploadClinicalDocuments({
        accessToken: session.accessToken,
        patientId: selectedPatientId,
        files: batchItems.map((item) => item.file),
        onProgress: (loadedBytes) => {
          if (totalBatchBytes <= 0) {
            return
          }

          setUploadItems((previous) =>
            previous.map((item) => {
              const batchIndex = batchItems.findIndex((entry) => entry.id === item.id)
              if (batchIndex < 0) {
                return item
              }

              const rangeStart = sizeOffsets[batchIndex]
              const fileLoaded = Math.min(
                Math.max(loadedBytes - rangeStart, 0),
                batchItems[batchIndex].fileSizeBytes,
              )
              const progressPercent = Math.min(
                99,
                Math.max(1, Math.round((fileLoaded / Math.max(batchItems[batchIndex].fileSizeBytes, 1)) * 100)),
              )

              return {
                ...item,
                status: 'uploading',
                progressPercent,
              }
            }),
          )
        },
      })

      if (!result.ok) {
        setPageError(result.error.message)
        setUploadItems((previous) =>
          previous.map((item) =>
            batchIds.has(item.id)
              ? {
                  ...item,
                  status: 'failed',
                  progressPercent: 0,
                  code: result.error.code,
                  message: 'Upload interrupted. Retry only this file.',
                  canRetry: true,
                }
              : item,
          ),
        )

        if (result.error.code && aiUnavailableCodes.has(result.error.code.toUpperCase())) {
          setShowAiUnavailableBanner(true)
        }
        return
      }

      setPageError(null)
      setQueueNotice(result.data.estimatedProcessingNotice ?? null)

      const fileResults = [...result.data.files]
      const aiUnavailableDetected = fileResults.some(
        (item) => item.code && aiUnavailableCodes.has(item.code.toUpperCase()),
      )
      setShowAiUnavailableBanner(aiUnavailableDetected)

      setUploadItems((previous) =>
        previous.map((item) => {
          if (!batchIds.has(item.id)) {
            return item
          }

          const fileResult = takeFirstMatchingResult(fileResults, item.fileName)

          if (!fileResult) {
            return {
              ...item,
              status: 'failed',
              progressPercent: 0,
              code: 'UPLOAD_RESULT_MISSING',
              message: 'Upload response was incomplete. Retry this file.',
              canRetry: true,
            }
          }

          if (!fileResult.isSuccess) {
            return {
              ...item,
              status: 'failed',
              progressPercent: 0,
              code: fileResult.code,
              message: fileResult.message ?? 'Upload failed for this file.',
              canRetry: true,
            }
          }

          return {
            ...item,
            status: 'queued',
            progressPercent: 100,
            code: fileResult.code,
            message: fileResult.message ?? 'Queued for processing.',
            documentId: fileResult.documentId,
            canRetry: false,
          }
        }),
      )
    },
    [selectedPatientId, session?.accessToken],
  )

  const handleFilesSelected = useCallback(
    (files: File[]) => {
      setPageError(null)

      const nextItems: UploadItem[] = []

      files.forEach((file, index) => {
        if (index >= MAX_DOCUMENT_FILES) {
          nextItems.push(
            toUploadItem(
              file,
              'invalid',
              'BATCH_LIMIT_EXCEEDED',
              `Only ${MAX_DOCUMENT_FILES} files are accepted per upload batch.`,
            ),
          )
          return
        }

        if (!isPdfByExtension(file.name) || !isPdfByMimeType(file.type)) {
          nextItems.push(
            toUploadItem(file, 'invalid', 'INVALID_FILE_TYPE', 'Only PDF files are accepted.'),
          )
          return
        }

        if (file.size > MAX_DOCUMENT_FILE_SIZE_BYTES) {
          nextItems.push(
            toUploadItem(file, 'invalid', 'FILE_TOO_LARGE', 'PDF file exceeds 20 MB size limit.'),
          )
          return
        }

        nextItems.push(toUploadItem(file, 'pending', null, 'Ready to upload.'))
      })

      setUploadItems((previous) => [...nextItems, ...previous])

      const accepted = nextItems.filter((item) => item.status === 'pending')
      if (accepted.length > 0) {
        void processUploadBatch(accepted)
      }
    },
    [processUploadBatch],
  )

  const handleRetry = useCallback(
    (itemId: string) => {
      const item = uploadItems.find((entry) => entry.id === itemId)
      if (!item || !item.canRetry || item.status === 'uploading') {
        return
      }

      void processUploadBatch([
        {
          ...item,
          status: 'pending',
          progressPercent: 0,
          code: null,
          message: 'Retrying upload...',
          canRetry: false,
        },
      ])
    },
    [processUploadBatch, uploadItems],
  )

  if (!session) {
    return (
      <section className="document-upload-page" aria-labelledby="document-upload-page-title">
        <h1 id="document-upload-page-title">Clinical Document Upload</h1>
        <InlineAlert tone="critical" message="You must be signed in to upload clinical documents." />
      </section>
    )
  }

  if (!selectedPatientId) {
    return (
      <section className="document-upload-page" aria-labelledby="document-upload-page-title">
        <h1 id="document-upload-page-title">Clinical Document Upload</h1>
        <InlineAlert
          tone="warning"
          title="Patient context required"
          message={
            session.role === 'Staff'
              ? 'Open this screen with a patientId query parameter to upload into a specific patient profile.'
              : 'Unable to resolve your patient profile from the current session.'
          }
        />
      </section>
    )
  }

  return (
    <section className="document-upload-page" aria-labelledby="document-upload-page-title">
      <header className="document-upload-header">
        <div>
          <h1 id="document-upload-page-title">Clinical Document Upload</h1>
          <p>Upload PDF documents only. Accepted files are queued immediately for processing.</p>
        </div>
        <Link className="slot-button-secondary" to={getManualCodingHref(session.role)}>
          Manual Coding
        </Link>
      </header>

      {showAiUnavailableBanner && (
        <InlineAlert
          tone="warning"
          title="AI processing is temporarily unavailable"
          message="Your upload has been accepted. You can continue through Manual Coding while automated processing recovers."
          ctaLabel="Manual Coding"
          ctaHref={getManualCodingHref(session.role)}
        />
      )}

      {pageError && <InlineAlert tone="critical" message={pageError} />}

      {queueNotice && <InlineAlert tone="info" message={queueNotice} />}

      <DocumentUploadZone isDisabled={isUploading} onFilesSelected={handleFilesSelected} />

      <UploadQueueList items={uploadItems} onRetry={handleRetry} />
    </section>
  )
}
