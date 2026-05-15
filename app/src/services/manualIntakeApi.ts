import type {
  ManualIntakeApiResult,
  ManualIntakeAvailability,
  ManualIntakeFormData,
  ManualIntakeLoadResponse,
  ManualIntakeSubmitResponse,
  ManualIntakeValidationError,
} from '../types/manualIntake'

interface ErrorPayload {
  code?: string
  message?: string
  error?: string
  errors?: ManualIntakeValidationError[] | Record<string, string[]>
  title?: string
}

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')

function getApiUrl(path: string): string {
  return apiBaseUrl ? `${apiBaseUrl}${path}` : path
}

function manualIntakeUrl(appointmentId: string, path = ''): string {
  return getApiUrl(`/api/v1/manual-intake/${appointmentId}${path}`)
}

async function readJsonBody<T>(response: Response): Promise<T | null> {
  const text = await response.text()
  if (!text) return null

  try {
    return JSON.parse(text) as T
  } catch {
    return null
  }
}

function normalizeFieldName(field: string): string {
  if (!field) {
    return 'general'
  }

  return field[0].toLowerCase() + field.slice(1)
}

function normalizeValidationErrors(
  errors: ErrorPayload['errors'],
): ManualIntakeValidationError[] | undefined {
  if (!errors) {
    return undefined
  }

  if (Array.isArray(errors)) {
    return errors
  }

  const normalized = Object.entries(errors).flatMap(([field, messages]) => {
    return messages.map((message) => ({
      code: 'VALIDATION_ERROR',
      field: normalizeFieldName(field),
      message,
    }))
  })

  return normalized.length > 0 ? normalized : undefined
}

function toApiError(status: number, payload: ErrorPayload | null, fallback: string) {
  const validationErrors = normalizeValidationErrors(payload?.errors)
  const message = payload?.message ?? payload?.error ?? payload?.title ?? fallback

  return {
    status,
    code: payload?.code ?? null,
    message,
    validationErrors,
  }
}

export async function loadManualIntake(
  accessToken: string,
  appointmentId: string,
): Promise<ManualIntakeApiResult<ManualIntakeLoadResponse>> {
  try {
    const response = await fetch(manualIntakeUrl(appointmentId), {
      headers: { Authorization: `Bearer ${accessToken}` },
    })

    const payload = await readJsonBody<ManualIntakeLoadResponse & ErrorPayload>(response)
    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Could not load manual intake.'),
      }
    }

    return { ok: true, data: payload as ManualIntakeLoadResponse }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Unable to reach server.',
      },
    }
  }
}

export async function submitManualIntake(
  accessToken: string,
  appointmentId: string,
  request: ManualIntakeFormData,
): Promise<ManualIntakeApiResult<ManualIntakeSubmitResponse>> {
  try {
    const response = await fetch(manualIntakeUrl(appointmentId, '/submit'), {
      method: 'POST',
      headers: {
        Authorization: `Bearer ${accessToken}`,
        'Content-Type': 'application/json',
      },
      body: JSON.stringify({
        medicalHistory: request.medicalHistory,
        medications: request.medications,
        allergies: request.allergies,
        symptoms: request.symptoms,
        vitals: request.vitals.trim() || null,
      }),
    })

    const payload = await readJsonBody<ManualIntakeSubmitResponse & ErrorPayload>(response)
    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Could not submit manual intake.'),
      }
    }

    return { ok: true, data: payload as ManualIntakeSubmitResponse }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Unable to reach server.',
      },
    }
  }
}

export async function getManualIntakeAvailability(
  accessToken: string,
  appointmentId: string,
): Promise<ManualIntakeApiResult<ManualIntakeAvailability>> {
  try {
    const response = await fetch(manualIntakeUrl(appointmentId, '/availability'), {
      headers: { Authorization: `Bearer ${accessToken}` },
    })

    const payload = await readJsonBody<ManualIntakeAvailability & ErrorPayload>(response)
    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Could not check AI availability.'),
      }
    }

    return { ok: true, data: payload as ManualIntakeAvailability }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Unable to reach server.',
      },
    }
  }
}
