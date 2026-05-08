import type {
  CancelAppointmentApiResult,
  CancelAppointmentRequest,
  CancelAppointmentResponse,
  PatientAppointmentsApiError,
  RescheduleAppointmentApiResult,
  RescheduleAppointmentRequest,
  RescheduleAppointmentResponse,
  RescheduleContextApiResult,
  RescheduleContextResponse,
} from '../types/patientAppointments'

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
): PatientAppointmentsApiError {
  return {
    status,
    code: payload?.code ?? null,
    message: payload?.message ?? payload?.error ?? fallback,
    errors: payload?.errors,
  }
}

export async function cancelPatientAppointment(
  accessToken: string,
  appointmentId: string,
  request: CancelAppointmentRequest,
): Promise<CancelAppointmentApiResult> {
  try {
    const response = await fetch(getApiUrl(`/api/v1/patient/appointments/${appointmentId}/cancel`), {
      method: 'POST',
      headers: {
        Authorization: `Bearer ${accessToken}`,
        'Content-Type': 'application/json',
      },
      body: JSON.stringify(request),
    })

    const payload = await readJsonBody<CancelAppointmentResponse & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to cancel this appointment right now.'),
      }
    }

    if (!payload?.code || typeof payload.success !== 'boolean') {
      return {
        ok: false,
        error: {
          status: response.status,
          code: 'EMPTY_RESPONSE',
          message: 'Cancel response was incomplete.',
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
        message: 'Network error while cancelling appointment. Please try again.',
      },
    }
  }
}

export async function getRescheduleContext(
  accessToken: string,
  appointmentId: string,
): Promise<RescheduleContextApiResult> {
  try {
    const response = await fetch(
      getApiUrl(`/api/v1/patient/appointments/${appointmentId}/reschedule-context`),
      {
        method: 'GET',
        headers: {
          Authorization: `Bearer ${accessToken}`,
        },
      },
    )

    const payload = await readJsonBody<RescheduleContextResponse & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to load reschedule details right now.'),
      }
    }

    if (!payload?.appointmentId || !payload.slotSearchPath) {
      return {
        ok: false,
        error: {
          status: response.status,
          code: 'EMPTY_RESPONSE',
          message: 'Reschedule context response was incomplete.',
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
        message: 'Network error while loading reschedule details. Please try again.',
      },
    }
  }
}

export async function reschedulePatientAppointment(
  accessToken: string,
  appointmentId: string,
  request: RescheduleAppointmentRequest,
): Promise<RescheduleAppointmentApiResult> {
  try {
    const response = await fetch(getApiUrl(`/api/v1/patient/appointments/${appointmentId}/reschedule`), {
      method: 'POST',
      headers: {
        Authorization: `Bearer ${accessToken}`,
        'Content-Type': 'application/json',
      },
      body: JSON.stringify(request),
    })

    const payload = await readJsonBody<RescheduleAppointmentResponse & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to reschedule this appointment right now.'),
      }
    }

    if (!payload?.code || typeof payload.success !== 'boolean') {
      return {
        ok: false,
        error: {
          status: response.status,
          code: 'EMPTY_RESPONSE',
          message: 'Reschedule response was incomplete.',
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
        message: 'Network error while rescheduling appointment. Please try again.',
      },
    }
  }
}
