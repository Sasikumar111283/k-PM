import type {
  ProfileApiError,
  ProfileUpdateRequest,
  ProfileUpdateResponse,
  ProfileView,
} from '../types/profile'

interface ErrorPayload {
  message?: string
  error?: string
  code?: string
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

function toApiError(status: number, payload: ErrorPayload | null, fallback: string): ProfileApiError {
  return {
    status,
    code: payload?.code ?? null,
    message: payload?.message ?? payload?.error ?? fallback,
  }
}

export type ProfileReadResult =
  | {
      ok: true
      data: ProfileView
    }
  | {
      ok: false
      error: ProfileApiError
    }

export type ProfileUpdateResult =
  | {
      kind: 'success'
      data: ProfileUpdateResponse
    }
  | {
      kind: 'validation'
      data: ProfileUpdateResponse
    }
  | {
      kind: 'error'
      error: ProfileApiError
    }

export async function getProfile(accessToken: string): Promise<ProfileReadResult> {
  try {
    const response = await fetch(getApiUrl('/api/v1/profile'), {
      method: 'GET',
      headers: {
        Authorization: `Bearer ${accessToken}`,
      },
    })

    if (!response.ok) {
      const payload = await readJsonBody<ErrorPayload>(response)
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to load your profile right now.'),
      }
    }

    const payload = await readJsonBody<ProfileView>(response)

    if (!payload) {
      return {
        ok: false,
        error: {
          status: response.status,
          code: 'EMPTY_RESPONSE',
          message: 'Profile response was empty.',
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
        message: 'Network error while loading profile. Please try again.',
      },
    }
  }
}

export async function updateProfile(
  accessToken: string,
  request: ProfileUpdateRequest,
): Promise<ProfileUpdateResult> {
  try {
    const response = await fetch(getApiUrl('/api/v1/profile'), {
      method: 'PUT',
      headers: {
        Authorization: `Bearer ${accessToken}`,
        'Content-Type': 'application/json',
      },
      body: JSON.stringify(request),
    })

    const payload = await readJsonBody<ProfileUpdateResponse & ErrorPayload>(response)

    if (response.status === 422) {
      return {
        kind: 'validation',
        data: {
          success: false,
          message: payload?.message ?? 'Validation failed.',
          errors: payload?.errors ?? {},
        },
      }
    }

    if (!response.ok) {
      return {
        kind: 'error',
        error: toApiError(response.status, payload, 'Unable to save your profile right now.'),
      }
    }

    return {
      kind: 'success',
      data: {
        success: payload?.success ?? true,
        message: payload?.message ?? 'Profile updated successfully.',
        profile: payload?.profile,
        errors: payload?.errors,
      },
    }
  } catch {
    return {
      kind: 'error',
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error while saving profile. Please try again.',
      },
    }
  }
}
