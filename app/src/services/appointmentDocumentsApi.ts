import type {
  AppointmentConfirmationPdfDownloadResult,
  AppointmentDocumentsApiError,
} from '../types/appointmentDocuments'
import { notifyUnauthorized } from './httpClient'

interface ErrorPayload {
  code?: string
  message?: string
  error?: string
}

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')

function getApiUrl(path: string): string {
  if (!apiBaseUrl) {
    return path
  }

  return `${apiBaseUrl}${path}`
}

async function readJsonBody<T>(response: Response): Promise<T | null> {
  const text = await response.text()

  if (!text) {
    return null
  }

  return JSON.parse(text) as T
}

function parseFileName(contentDisposition: string | null, fallback: string): string {
  if (!contentDisposition) {
    return fallback
  }

  const utf8Match = contentDisposition.match(/filename\*=UTF-8''([^;]+)/i)
  if (utf8Match?.[1]) {
    return decodeURIComponent(utf8Match[1])
  }

  const asciiMatch = contentDisposition.match(/filename="?([^";]+)"?/i)
  if (asciiMatch?.[1]) {
    return asciiMatch[1]
  }

  return fallback
}

function toApiError(
  status: number,
  payload: ErrorPayload | null,
  fallback: string,
): AppointmentDocumentsApiError {
  return {
    status,
    code: payload?.code ?? null,
    message: payload?.message ?? payload?.error ?? fallback,
  }
}

export async function downloadAppointmentConfirmationPdf(
  accessToken: string,
  appointmentId: string,
  explicitPath: string | null,
): Promise<AppointmentConfirmationPdfDownloadResult> {
  try {
    const endpointPath = explicitPath ?? `/api/v1/patient/appointments/${appointmentId}/documents/confirmation-pdf`

    const response = await fetch(getApiUrl(endpointPath), {
      method: 'GET',
      headers: {
        Authorization: `Bearer ${accessToken}`,
      },
    })

    if (!response.ok) {
      if (response.status === 401) {
        notifyUnauthorized()
      }

      const payload = await readJsonBody<ErrorPayload>(response)
      return {
        ok: false,
        error: toApiError(
          response.status,
          payload,
          'Unable to download confirmation right now. Please try again.',
        ),
      }
    }

    const contentType = response.headers.get('content-type') ?? 'application/pdf'
    const fallbackFileName = `appointment-confirmation-${appointmentId}.pdf`
    const fileName = parseFileName(
      response.headers.get('content-disposition'),
      fallbackFileName,
    )

    const blob = await response.blob()

    return {
      ok: true,
      data: {
        blob,
        fileName,
        contentType,
      },
    }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error while downloading confirmation. Please try again.',
      },
    }
  }
}
