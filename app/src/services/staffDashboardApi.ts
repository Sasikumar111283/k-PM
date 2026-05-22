/**
 * Staff Dashboard API client
 * Fetches staff appointments with embedded risk indicators and refresh contracts
 * Supports pagination, filtering, and auto-refresh via refresh marker tracking
 */

import type {
  StaffAppointmentItem,
  StaffDashboardApiError,
  StaffDashboardApiResult,
  StaffDashboardResponse,
  SlotRefreshContract,
} from '../types/staffDashboard'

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
): StaffDashboardApiError {
  return {
    status,
    code: payload?.code ?? null,
    message: payload?.message ?? payload?.error ?? fallback,
    errors: payload?.errors,
  }
}

/**
 * Maps raw backend appointment response to typed StaffAppointmentItem
 * Extracts embedded risk detail from response
 */
function mapAppointmentResponse(raw: any): StaffAppointmentItem {
  const intakeStatus = typeof raw.intakeStatus === 'string'
    ? raw.intakeStatus
    : raw.intakeCompleted === true
      ? 'Done'
      : 'Pending'

  return {
    appointmentId: raw.appointmentId ?? '',
    patientId: raw.patientId ?? '',
    patientName: raw.patientName ?? 'Unknown Patient',
    patientReference: raw.patientReference ?? raw.patientCode ?? raw.patientId ?? '',
    appointmentType: raw.appointmentType ?? '',
    providerName: raw.providerName ?? raw.provider ?? 'Unassigned',
    slotStartDateTimeUtc: raw.slotStartDateTimeUtc ?? '',
    slotEndDateTimeUtc: raw.slotEndDateTimeUtc ?? '',
    status: raw.status ?? 'Unknown',
    intakeStatus,
    risk: raw.risk ? {
      level: raw.risk.level ?? null,
      label: raw.risk.label ?? 'Pending',
      icon: raw.risk.icon ?? '',
      tone: raw.risk.tone ?? 'neutral',
    } : null,
    isNewPatient: raw.isNewPatient ?? false,
    noShowRiskScore: raw.noShowRiskScore ?? null,
  }
}

/**
 * Maps refresh contract from backend metadata
 */
function mapRefreshContract(raw: any): SlotRefreshContract {
  return {
    refreshMarker: raw.refreshMarker ?? null,
    lastInvalidatedAtUtc: raw.lastInvalidatedAtUtc ? new Date(raw.lastInvalidatedAtUtc) : null,
  }
}

/**
 * Fetch staff appointments with embedded risk data and refresh contract
 * Supports optional filtering by risk level
 *
 * @param accessToken JWT bearer token
 * @param filter Optional filter: 'all' | 'high-risk' | 'pending'
 * @returns Typed API result with appointments and refresh contract
 */
export async function getStaffAppointments(
  accessToken: string,
  filter?: 'all' | 'high-risk' | 'pending',
): Promise<StaffDashboardApiResult> {
  try {
    const url = new URL(getApiUrl('/api/v1/staff/appointments'))
    if (filter && filter !== 'all') {
      url.searchParams.append('filter', filter)
    }

    const response = await fetch(url.toString(), {
      method: 'GET',
      headers: {
        Authorization: `Bearer ${accessToken}`,
        'Content-Type': 'application/json',
      },
    })

    const payload = await readJsonBody<any>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(
          response.status,
          payload,
          'Unable to load staff appointments right now.',
        ),
      }
    }

    if (!payload || typeof payload !== 'object') {
      return {
        ok: false,
        error: {
          status: 500,
          code: 'INVALID_RESPONSE',
          message: 'Staff appointments response was invalid.',
        },
      }
    }

    // Map appointments
    const appointments = (payload.appointments ?? []).map(mapAppointmentResponse)

    // Map refresh contract with fallback
    const refreshContract = mapRefreshContract(payload.metadata?.refreshContract ?? {})

    const data: StaffDashboardResponse = {
      appointments,
      metadata: {
        totalCount: payload.metadata?.totalCount ?? appointments.length,
        filteredCount: payload.metadata?.filteredCount ?? appointments.length,
        refreshContract,
      },
    }

    return {
      ok: true,
      data,
    }
  } catch (error) {
    const message = error instanceof Error ? error.message : 'Unknown error'
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: `Failed to fetch staff appointments: ${message}`,
      },
    }
  }
}

/**
 * Fetch a single appointment detail for staff with embedded risk data
 *
 * @param accessToken JWT bearer token
 * @param appointmentId Appointment to retrieve
 * @returns Typed API result with appointment detail
 */
export async function getStaffAppointmentDetail(
  accessToken: string,
  appointmentId: string,
): Promise<
  | {
      ok: true
      data: StaffAppointmentItem
    }
  | {
      ok: false
      error: StaffDashboardApiError
    }
> {
  try {
    const response = await fetch(
      getApiUrl(`/api/v1/staff/appointments/${appointmentId}`),
      {
        method: 'GET',
        headers: {
          Authorization: `Bearer ${accessToken}`,
          'Content-Type': 'application/json',
        },
      },
    )

    const payload = await readJsonBody<any>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to load appointment detail.'),
      }
    }

    if (!payload || typeof payload !== 'object') {
      return {
        ok: false,
        error: {
          status: 500,
          code: 'INVALID_RESPONSE',
          message: 'Appointment detail response was invalid.',
        },
      }
    }

    const data = mapAppointmentResponse(payload)

    return {
      ok: true,
      data,
    }
  } catch (error) {
    const message = error instanceof Error ? error.message : 'Unknown error'
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: `Failed to fetch appointment detail: ${message}`,
      },
    }
  }
}
