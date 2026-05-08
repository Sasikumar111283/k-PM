import { apiRequest, HttpClientError } from './httpClient'
import type {
  InsurancePreCheckRequest,
  InsurancePreCheckResult,
  InsurancePreCheckStatus,
  StaffAppointmentDetailResponse,
} from '../types/insurancePreCheck'

const SOFT_CHECK_DISCLAIMER =
  'This is a soft check only and does not constitute real-time eligibility verification.'

export function toInsurancePreCheckRequest(
  providerName: string,
  memberId: string,
): InsurancePreCheckRequest {
  return {
    providerName: providerName.trim(),
    memberId: memberId.trim(),
  }
}

export function getInsuranceValidationErrors(request: InsurancePreCheckRequest): {
  providerName?: string
  memberId?: string
} {
  const errors: {
    providerName?: string
    memberId?: string
  } = {}

  if (request.providerName && !request.memberId) {
    errors.memberId = 'Member ID is required when provider is entered.'
  }

  if (request.memberId && !request.providerName) {
    errors.providerName = 'Provider name is required when member ID is entered.'
  }

  return errors
}

export function toInsurancePreCheckResult(
  status: string | null | undefined,
  disclaimer: string | null | undefined,
): InsurancePreCheckResult {
  const normalizedStatus = normalizeInsuranceStatus(status)

  return {
    status: normalizedStatus,
    disclaimer: disclaimer?.trim() || SOFT_CHECK_DISCLAIMER,
    isSoftCheckOnly: true,
    lookupTimedOut: normalizedStatus === 'Check Unavailable',
  }
}

export function normalizeInsuranceStatus(status: string | null | undefined): InsurancePreCheckStatus {
  const value = (status ?? '').trim().toLowerCase()

  if (value === 'verified') {
    return 'Verified'
  }

  if (value === 'unverified') {
    return 'Unverified'
  }

  if (value === 'not found' || value === 'notfound') {
    return 'Not Found'
  }

  if (value === 'check unavailable' || value === 'checkunavailable') {
    return 'Check Unavailable'
  }

  return 'Not Provided'
}

export async function getStaffAppointmentDetail(
  accessToken: string,
  appointmentId: string,
): Promise<
  | {
      ok: true
      data: StaffAppointmentDetailResponse
    }
  | {
      ok: false
      error: {
        status: number
        code: string | null
        message: string
      }
    }
> {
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
