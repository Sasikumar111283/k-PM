import type {
  BookingConfirmApiError,
  BookingConfirmApiResult,
  BookingConfirmRequest,
  BookingConfirmResponse,
} from '../types/bookingConfirm'
import { notifyUnauthorized } from './httpClient'

interface ErrorPayload {
  code?: string
  message?: string
  error?: string
  errors?: Record<string, string[]>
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

function toApiError(
  status: number,
  payload: ErrorPayload | null,
  fallback: string,
): BookingConfirmApiError {
  const insurancePayload = payload as
    | {
        insurancePreCheckStatus?: string
        insurancePreCheckDisclaimer?: string
      }
    | null

  return {
    status,
    code: payload?.code ?? null,
    message: payload?.message ?? payload?.error ?? fallback,
    errors: payload?.errors,
    insurancePreCheckStatus: insurancePayload?.insurancePreCheckStatus ?? null,
    insurancePreCheckDisclaimer: insurancePayload?.insurancePreCheckDisclaimer ?? null,
  }
}

export async function confirmBooking(
  accessToken: string,
  request: BookingConfirmRequest,
): Promise<BookingConfirmApiResult> {
  try {
    const response = await fetch(getApiUrl('/api/v1/bookings/confirm'), {
      method: 'POST',
      headers: {
        Authorization: `Bearer ${accessToken}`,
        'Content-Type': 'application/json',
      },
      body: JSON.stringify(request),
    })

    const payload = await readJsonBody<BookingConfirmResponse & ErrorPayload>(response)

    if (!response.ok) {
      if (response.status === 401) {
        notifyUnauthorized()
      }

      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to confirm booking right now.'),
      }
    }

    if (!payload?.code || typeof payload.success !== 'boolean') {
      return {
        ok: false,
        error: {
          status: response.status,
          code: 'EMPTY_RESPONSE',
          message: 'Booking response was incomplete.',
        },
      }
    }

    return {
      ok: true,
      data: payload,
    }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error while confirming booking. Please try again.',
      },
    }
  }
}
