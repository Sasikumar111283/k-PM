import type {
  ClinicalDocumentUploadApiError,
  ClinicalDocumentUploadResponse,
  ClinicalDocumentUploadResult,
} from '../types/clinicalDocumentUpload'

interface ErrorPayload {
  code?: string
  message?: string
  error?: string
}

interface UploadDocumentsArgs {
  accessToken: string
  patientId: string
  files: readonly File[]
  onProgress?: (loadedBytes: number, totalBytes: number) => void
}

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')

function getApiUrl(path: string): string {
  if (!apiBaseUrl) {
    return path
  }

  return `${apiBaseUrl}${path}`
}

function toApiError(status: number, payload: ErrorPayload | null, fallback: string): ClinicalDocumentUploadApiError {
  return {
    status,
    code: payload?.code ?? null,
    message: payload?.message ?? payload?.error ?? fallback,
  }
}

function parseJsonBody<T>(text: string): T | null {
  if (!text) {
    return null
  }

  return JSON.parse(text) as T
}

export function uploadClinicalDocuments({
  accessToken,
  patientId,
  files,
  onProgress,
}: UploadDocumentsArgs): Promise<ClinicalDocumentUploadResult> {
  return new Promise((resolve) => {
    const xhr = new XMLHttpRequest()
    const endpoint = getApiUrl(`/api/v1/patients/${encodeURIComponent(patientId)}/documents/upload`)
    const formData = new FormData()

    files.forEach((file) => {
      formData.append('Files', file)
    })

    xhr.open('POST', endpoint, true)
    xhr.setRequestHeader('Authorization', `Bearer ${accessToken}`)

    xhr.upload.onprogress = (event: ProgressEvent<EventTarget>) => {
      if (!event.lengthComputable) {
        return
      }

      onProgress?.(event.loaded, event.total)
    }

    xhr.onerror = () => {
      resolve({
        ok: false,
        error: {
          status: 0,
          code: 'NETWORK_ERROR',
          message: 'Network error while uploading documents. Please retry.',
        },
      })
    }

    xhr.onabort = () => {
      resolve({
        ok: false,
        error: {
          status: 0,
          code: 'UPLOAD_INTERRUPTED',
          message: 'Upload was interrupted before completion. Retry affected files.',
        },
      })
    }

    xhr.onload = () => {
      const payload = parseJsonBody<ClinicalDocumentUploadResponse & ErrorPayload>(xhr.responseText)

      if (xhr.status < 200 || xhr.status >= 300) {
        resolve({
          ok: false,
          error: toApiError(xhr.status, payload, 'Upload request failed.'),
        })
        return
      }

      resolve({
        ok: true,
        data: payload as ClinicalDocumentUploadResponse,
      })
    }

    xhr.send(formData)
  })
}
