import type { UserRole } from './authSession'
import type { RiskDetail } from './staffDashboard'

export interface AppointmentInsuranceDetail {
  status: string
  disclaimer: string
  isSoftCheckOnly: boolean
}

export interface StaffAppointmentDetailResponse {
  appointmentId: string
  patientId: string
  slotId: string
  slotStartDateTimeUtc: string
  slotEndDateTimeUtc: string
  appointmentType: string
  status: string
  insurance: AppointmentInsuranceDetail
  risk: RiskDetail
  arrivedAtUtc?: string | null
  lateArrivalNote?: string | null
}

export interface MarkAppointmentArrivedRequest {
  lateArrivalNote?: string
}

export interface MarkAppointmentArrivedResponse {
  success: boolean
  code: string
  message: string
  appointmentId: string
  appointmentStatus: string | null
  arrivedAtUtc: string | null
  lateArrivalNote: string | null
  idempotent: boolean
}

export interface StaffAppointmentApiError {
  status: number
  code: string | null
  message: string
  errors?: Record<string, string[]>
}

export type StaffAppointmentDetailApiResult =
  | {
      ok: true
      data: StaffAppointmentDetailResponse
    }
  | {
      ok: false
      error: StaffAppointmentApiError
    }

export type MarkAppointmentArrivedApiResult =
  | {
      ok: true
      data: MarkAppointmentArrivedResponse
    }
  | {
      ok: false
      error: StaffAppointmentApiError
    }

export function toFriendlyAppointmentStatus(status: string | null | undefined): string {
  const normalized = status?.trim().toLowerCase() ?? ''

  if (normalized === 'arrived') {
    return 'Arrived'
  }

  if (normalized === 'confirmed' || normalized === 'booked' || normalized === 'walkinconfirmed') {
    return 'Confirmed'
  }

  if (normalized === 'completed') {
    return 'Completed'
  }

  if (normalized === 'cancelled') {
    return 'Cancelled'
  }

  if (normalized === 'draft') {
    return 'Draft'
  }

  return status?.trim() || 'Unknown'
}

export function isArrivedStatus(status: string | null | undefined): boolean {
  return toFriendlyAppointmentStatus(status) === 'Arrived'
}

export function canCurrentUserMarkArrived(role: UserRole | null | undefined): boolean {
  return role === 'Staff'
}