import type {
  WaitlistApiError,
  WaitlistEnrollApiResult,
  WaitlistEnrollRequest,
  WaitlistEntry,
  WaitlistListApiResult,
  WaitlistRemoveApiResult,
  WaitlistRemovalResponse,
} from '../types/waitlist'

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

function toApiError(status: number, payload: ErrorPayload | null, fallback: string): WaitlistApiError {
  return {
    status,
    code: payload?.code ?? null,
    message: payload?.message ?? payload?.error ?? fallback,
    errors: payload?.errors,
  }
}

export async function enrollWaitlist(
  accessToken: string,
  request: WaitlistEnrollRequest,
): Promise<WaitlistEnrollApiResult> {
  try {
    const response = await fetch(getApiUrl('/api/v1/waitlist'), {
      method: 'POST',
      headers: {
        Authorization: `Bearer ${accessToken}`,
        'Content-Type': 'application/json',
      },
      body: JSON.stringify(request),
    })

    const payload = await readJsonBody<WaitlistEntry & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to join the waitlist right now.'),
      }
    }

    if (!payload?.waitlistEntryId || typeof payload.position !== 'number') {
      return {
        ok: false,
        error: {
          status: response.status,
          code: 'EMPTY_RESPONSE',
          message: 'Waitlist enrollment response was incomplete.',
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
        message: 'Network error while joining the waitlist. Please try again.',
      },
    }
  }
}

export async function listWaitlistEntries(accessToken: string): Promise<WaitlistListApiResult> {
  try {
    const response = await fetch(getApiUrl('/api/v1/waitlist'), {
      method: 'GET',
      headers: {
        Authorization: `Bearer ${accessToken}`,
      },
    })

    const payload = await readJsonBody<WaitlistEntry[] & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to load your waitlist right now.'),
      }
    }

    if (!Array.isArray(payload)) {
      return {
        ok: false,
        error: {
          status: response.status,
          code: 'EMPTY_RESPONSE',
          message: 'Waitlist response was incomplete.',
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
        message: 'Network error while loading the waitlist. Please try again.',
      },
    }
  }
}

export async function removeWaitlistEntry(
  accessToken: string,
  waitlistEntryId: string,
): Promise<WaitlistRemoveApiResult> {
  try {
    const response = await fetch(getApiUrl(`/api/v1/waitlist/${waitlistEntryId}`), {
      method: 'DELETE',
      headers: {
        Authorization: `Bearer ${accessToken}`,
      },
    })

    const payload = await readJsonBody<WaitlistRemovalResponse & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to remove this waitlist entry right now.'),
      }
    }

    if (!payload?.code || typeof payload.success !== 'boolean') {
      return {
        ok: false,
        error: {
          status: response.status,
          code: 'EMPTY_RESPONSE',
          message: 'Waitlist removal response was incomplete.',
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
        message: 'Network error while removing the waitlist entry. Please try again.',
      },
    }
  }
}