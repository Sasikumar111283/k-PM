import type {
  CreateWalkInBookingApiResult,
  CreateWalkInBookingRequest,
  CreateWalkInBookingResponse,
  WalkInBookingApiError,
  WalkInPatientMatchApiResult,
  WalkInPatientMatchResponse,
} from '../types/walkInBooking'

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
): WalkInBookingApiError {
  return {
    status,
    code: payload?.code ?? null,
    message: payload?.message ?? payload?.error ?? fallback,
    errors: payload?.errors,
  }
}

export async function createWalkInBooking(
  accessToken: string,
  request: CreateWalkInBookingRequest,
): Promise<CreateWalkInBookingApiResult> {
  try {
    const response = await fetch(getApiUrl('/api/v1/appointments/walkin'), {
      method: 'POST',
      headers: {
        Authorization: `Bearer ${accessToken}`,
        'Content-Type': 'application/json',
      },
      body: JSON.stringify(request),
    })

    const payload = await readJsonBody<CreateWalkInBookingResponse & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to create walk-in booking right now.'),
      }
    }

    if (!payload?.code || typeof payload.success !== 'boolean') {
      return {
        ok: false,
        error: {
          status: response.status,
          code: 'EMPTY_RESPONSE',
          message: 'Walk-in booking response was incomplete.',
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
        message: 'Network error while creating the walk-in booking. Please try again.',
      },
    }
  }
}

export async function searchWalkInPatientMatches(
  accessToken: string,
  params: {
    name?: string
    phone?: string
  },
): Promise<WalkInPatientMatchApiResult> {
  try {
    const search = new URLSearchParams()

    if (params.name) {
      search.set('name', params.name)
    }

    if (params.phone) {
      search.set('phone', params.phone)
    }

    const query = search.toString()
    const path = query
      ? `/api/v1/appointments/walkin/patient-matches?${query}`
      : '/api/v1/appointments/walkin/patient-matches'

    const response = await fetch(getApiUrl(path), {
      method: 'GET',
      headers: {
        Authorization: `Bearer ${accessToken}`,
      },
    })

    const payload = await readJsonBody<WalkInPatientMatchResponse[] & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to search patient matches right now.'),
      }
    }

    if (!Array.isArray(payload)) {
      return {
        ok: false,
        error: {
          status: response.status,
          code: 'EMPTY_RESPONSE',
          message: 'Patient matches response was incomplete.',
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
        message: 'Network error while searching patient matches. Please try again.',
      },
    }
  }
}
