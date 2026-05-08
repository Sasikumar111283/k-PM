import type {
  CalendarAuthorizationStartResponse,
  CalendarConnectionState,
  CalendarProvider,
  CalendarSyncApiError,
  CalendarSyncApiResult,
} from '../types/calendarSync'

interface ErrorPayload {
  code?: string
  message?: string
  error?: string
}

interface CalendarConnectionDto {
  provider: string
  isAuthorized: boolean
  isRevoked: boolean
  lastAuthorizedAtUtc: string | null
  accessTokenExpiresAtUtc: string | null
  lastFailureAtUtc: string | null
  lastFailureCode: string | null
}

interface CalendarAuthorizationStartDto {
  provider: string
  authorizationUrl: string
  stateExpiresAtUtc: string
}

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')

function getApiUrl(path: string): string {
  if (!apiBaseUrl) {
    return path
  }

  return `${apiBaseUrl}${path}`
}

function parseProvider(raw: string): CalendarProvider {
  const normalized = raw.trim().toLowerCase()
  return normalized === 'microsoft' || normalized === 'outlook' ? 'Microsoft' : 'Google'
}

async function readJsonBody<T>(response: Response): Promise<T | null> {
  const text = await response.text()

  if (!text) {
    return null
  }

  return JSON.parse(text) as T
}

function toApiError(status: number, payload: ErrorPayload | null, fallback: string): CalendarSyncApiError {
  return {
    status,
    code: payload?.code ?? null,
    message: payload?.message ?? payload?.error ?? fallback,
  }
}

export async function getCalendarConnections(
  accessToken: string,
): Promise<CalendarSyncApiResult<CalendarConnectionState[]>> {
  try {
    const response = await fetch(getApiUrl('/api/v1/calendar/auth/connections'), {
      method: 'GET',
      headers: {
        Authorization: `Bearer ${accessToken}`,
      },
    })

    const payload = await readJsonBody<CalendarConnectionDto[] & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to load calendar connection status.'),
      }
    }

    return {
      ok: true,
      data: Array.isArray(payload)
        ? payload.map((item) => ({
            provider: parseProvider(item.provider),
            isAuthorized: item.isAuthorized,
            isRevoked: item.isRevoked,
            lastAuthorizedAtUtc: item.lastAuthorizedAtUtc,
            accessTokenExpiresAtUtc: item.accessTokenExpiresAtUtc,
            lastFailureAtUtc: item.lastFailureAtUtc,
            lastFailureCode: item.lastFailureCode,
          }))
        : [],
    }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error while loading calendar status. Please try again.',
      },
    }
  }
}

export async function startCalendarAuthorization(
  accessToken: string,
  provider: CalendarProvider,
  returnUrl: string,
): Promise<CalendarSyncApiResult<CalendarAuthorizationStartResponse>> {
  try {
    const providerSegment = provider.toLowerCase()
    const response = await fetch(
      getApiUrl(`/api/v1/calendar/auth/${providerSegment}/start?returnUrl=${encodeURIComponent(returnUrl)}`),
      {
        method: 'GET',
        headers: {
          Authorization: `Bearer ${accessToken}`,
        },
      },
    )

    const payload = await readJsonBody<CalendarAuthorizationStartDto & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to initiate calendar authorization.'),
      }
    }

    return {
      ok: true,
      data: {
        provider: parseProvider(payload?.provider ?? provider),
        authorizationUrl: payload?.authorizationUrl ?? '',
        stateExpiresAtUtc: payload?.stateExpiresAtUtc ?? new Date().toISOString(),
      },
    }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error while starting calendar authorization. Please try again.',
      },
    }
  }
}
