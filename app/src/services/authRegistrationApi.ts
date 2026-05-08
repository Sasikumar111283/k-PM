import type {
  RegisterPatientApiResult,
  RegisterPatientRequest,
  RegisterPatientResponse,
  ResendVerificationRequest,
  ResendVerificationResponse,
  ValidationErrors,
  VerifyEmailResponse,
} from '../types/authRegistration'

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

function normalizeValidationErrors(payload: unknown): ValidationErrors {
  if (!payload || typeof payload !== 'object') {
    return {}
  }

  const maybeErrors = (payload as { errors?: unknown }).errors

  if (!maybeErrors || typeof maybeErrors !== 'object') {
    return {}
  }

  const result: ValidationErrors = {}

  Object.entries(maybeErrors as Record<string, unknown>).forEach(([field, value]) => {
    if (Array.isArray(value)) {
      result[field.toLowerCase()] = value
        .filter((item): item is string => typeof item === 'string')
        .slice(0, 3)
    }
  })

  return result
}

export async function registerPatient(
  request: RegisterPatientRequest,
): Promise<RegisterPatientApiResult> {
  try {
    const response = await fetch(getApiUrl('/api/v1/auth/register'), {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
      },
      body: JSON.stringify(request),
    })

    if (response.status === 201 || response.status === 200) {
      const payload = await readJsonBody<RegisterPatientResponse>(response)

      if (!payload) {
        return { kind: 'error', message: 'Registration completed with an empty response.' }
      }

      return { kind: 'pending', data: payload }
    }

    if (response.status === 409) {
      const payload = await readJsonBody<{ error?: string; code?: string; passwordResetUrl?: string }>(
        response,
      )

      return {
        kind: 'duplicate',
        data: {
          error: payload?.error ?? 'Email already in use.',
          code: payload?.code ?? 'EMAIL_ALREADY_IN_USE',
          passwordResetUrl: payload?.passwordResetUrl ?? '/login?mode=reset',
        },
      }
    }

    if (response.status === 422) {
      const payload = await readJsonBody<unknown>(response)
      return { kind: 'validation', errors: normalizeValidationErrors(payload) }
    }

    return {
      kind: 'error',
      message: 'We could not complete registration. Please try again.',
    }
  } catch {
    return {
      kind: 'error',
      message: 'Network error while registering. Check your connection and retry.',
    }
  }
}

export async function verifyEmail(
  userId: string,
  token: string,
): Promise<VerifyEmailResponse | null> {
  try {
    const query = new URLSearchParams({ userId, token })
    const response = await fetch(getApiUrl(`/api/v1/auth/verify-email?${query.toString()}`), {
      method: 'GET',
    })

    if (!response.ok) {
      return null
    }

    return await readJsonBody<VerifyEmailResponse>(response)
  } catch {
    return null
  }
}

export async function resendVerification(
  request: ResendVerificationRequest,
): Promise<ResendVerificationResponse | null> {
  try {
    const response = await fetch(getApiUrl('/api/v1/auth/resend-verification'), {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
      },
      body: JSON.stringify(request),
    })

    if (!response.ok) {
      return null
    }

    return await readJsonBody<ResendVerificationResponse>(response)
  } catch {
    return null
  }
}
