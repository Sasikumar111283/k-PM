import type {
  SlotSearchApiError,
  SlotSearchApiResult,
  SlotSearchRequest,
  SlotSearchResponse,
} from '../types/slotSearch'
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

  try {
    return JSON.parse(text) as T
  } catch {
    return null
  }
}

async function executeSearchRequest(
  url: string,
  accessToken: string,
  request: SlotSearchRequest,
): Promise<SlotSearchApiResult> {
  try {
    const response = await fetch(url, {
      method: 'POST',
      headers: {
        Authorization: `Bearer ${accessToken}`,
        'Content-Type': 'application/json',
      },
      body: JSON.stringify(request),
    })

    const payload = await readJsonBody<SlotSearchResponse & ErrorPayload>(response)

    if (!response.ok) {
      if (response.status === 401) {
        notifyUnauthorized()
      }

      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to search slots right now.'),
      }
    }

    if (!payload?.meta || !Array.isArray(payload.slots)) {
      return {
        ok: false,
        error: {
          status: response.status,
          code: 'EMPTY_RESPONSE',
          message: 'Slot search response was incomplete.',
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
        message: 'Network error while searching slots. Please try again.',
      },
    }
  }
}

function toApiError(status: number, payload: ErrorPayload | null, fallback: string): SlotSearchApiError {
  return {
    status,
    code: payload?.code ?? null,
    message: payload?.message ?? payload?.error ?? fallback,
    errors: payload?.errors,
  }
}

export async function searchSlots(
  accessToken: string,
  request: SlotSearchRequest,
): Promise<SlotSearchApiResult> {
  const primaryUrl = getApiUrl('/api/v1/slots/search')
  const primaryResult = await executeSearchRequest(primaryUrl, accessToken, request)

  if (primaryResult.ok || !apiBaseUrl || primaryUrl === '/api/v1/slots/search') {
    return primaryResult
  }

  if (primaryResult.error.status === 0 || primaryResult.error.status >= 500) {
    return executeSearchRequest('/api/v1/slots/search', accessToken, request)
  }

  return primaryResult
}
