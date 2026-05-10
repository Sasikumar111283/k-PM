import { apiRequest, HttpClientError } from './httpClient'
import type {
  MarkAppointmentArrivedApiResult,
  MarkAppointmentArrivedRequest,
  MarkAppointmentArrivedResponse,
  StaffAppointmentDetailApiResult,
  StaffAppointmentDetailResponse,
} from '../types/staffAppointments'

export async function getStaffAppointmentDetail(
  accessToken: string,
  appointmentId: string,
): Promise<StaffAppointmentDetailApiResult> {
  try {
    const data = await apiRequest<StaffAppointmentDetailResponse>(`/api/v1/appointments/${appointmentId}`, {
      method: 'GET',
      accessToken,
    })

    return {
      ok: true,
      data,
    }
  } catch (error) {
    if (error instanceof HttpClientError) {
      return {
        ok: false,
        error: {
          status: error.status,
          code: error.code,
          message: error.message,
        },
      }
    }

    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Unable to load appointment detail right now. Please try again.',
      },
    }
  }
}

export async function markStaffAppointmentArrived(
  accessToken: string,
  appointmentId: string,
  request: MarkAppointmentArrivedRequest,
): Promise<MarkAppointmentArrivedApiResult> {
  try {
    const data = await apiRequest<MarkAppointmentArrivedResponse>(
      `/api/v1/appointments/${appointmentId}/arrive`,
      {
        method: 'PATCH',
        accessToken,
        body: request,
      },
    )

    if (!data.code || typeof data.success !== 'boolean') {
      return {
        ok: false,
        error: {
          status: 200,
          code: 'EMPTY_RESPONSE',
          message: 'Arrival response was incomplete.',
        },
      }
    }

    return {
      ok: true,
      data,
    }
  } catch (error) {
    if (error instanceof HttpClientError) {
      return {
        ok: false,
        error: {
          status: error.status,
          code: error.code,
          message: error.message,
        },
      }
    }

    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Unable to mark this appointment as arrived right now. Please try again.',
      },
    }
  }
}