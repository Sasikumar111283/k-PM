import type { AppointmentTypeCode } from './slotSearch'

export interface PatientAppointmentItem {
  appointmentId: string
  appointmentType: AppointmentTypeCode
  appointmentTypeLabel: string
  slotStartDateTimeUtc: string
  slotEndDateTimeUtc: string
  status: string
  bookedAtUtc: string
  cancellationReason?: string | null
}

export interface CancelAppointmentRequest {
  confirmCancellation: boolean
  cancellationReason?: string
}

export interface CancelAppointmentResponse {
  success: boolean
  code: string
  message: string
  appointmentId: string
  appointmentStatus: string | null
  releasedSlotId: string | null
}

export interface RescheduleContextResponse {
  appointmentId: string
  appointmentType: string
  currentSlotId: string
  currentSlotStartDateTimeUtc: string
  currentSlotEndDateTimeUtc: string
  slotSearchPath: string
}

export interface RescheduleAppointmentRequest {
  newSlotId: string
  preferredSlotId: string | null
  confirmReschedule: boolean
}

export interface RescheduleAppointmentResponse {
  success: boolean
  code: string
  message: string
  originalAppointmentId: string
  newAppointmentId: string | null
  newSlotId: string | null
  appointmentStatus: string | null
}

export interface PatientAppointmentsApiError {
  status: number
  code: string | null
  message: string
  errors?: Record<string, string[]>
}

export type CancelAppointmentApiResult =
  | {
      ok: true
      data: CancelAppointmentResponse
    }
  | {
      ok: false
      error: PatientAppointmentsApiError
    }

export type RescheduleContextApiResult =
  | {
      ok: true
      data: RescheduleContextResponse
    }
  | {
      ok: false
      error: PatientAppointmentsApiError
    }

export type RescheduleAppointmentApiResult =
  | {
      ok: true
      data: RescheduleAppointmentResponse
    }
  | {
      ok: false
      error: PatientAppointmentsApiError
    }

export interface RescheduleIntent {
  sourceAppointmentId: string
  slotSearchPath: string
  appointmentType: AppointmentTypeCode
  currentSlotStartDateTimeUtc: string
  currentSlotEndDateTimeUtc: string
  createdAtUtc: string
}

export function toAppointmentTypeCode(value: string): AppointmentTypeCode {
  const normalized = value.trim().toLowerCase()
  if (normalized === 'telehealth' || normalized === '1') {
    return 1
  }

  return 0
}

export function appointmentTypeLabelFromCode(value: AppointmentTypeCode): string {
  if (value === 1) {
    return 'Telehealth'
  }

  return 'In-person'
}
