import type { AppointmentTypeCode, SlotSearchItem } from './slotSearch'
import type { InsurancePreCheckRequest, InsurancePreCheckResult } from './insurancePreCheck'

export interface BookingConfirmRequest {
  slotId: string
  preferredSlotId: string | null
  appointmentType: AppointmentTypeCode
  insurance: InsurancePreCheckRequest
}

export interface BookingConfirmResponse {
  success: boolean
  code: string
  message: string
  appointmentId: string | null
  slotId: string
  preferredSlotId: string | null
  appointmentStatus: string | null
  preserveFormState: boolean
  reloadAvailability: boolean
  insurancePreCheckStatus: string | null
  insurancePreCheckDisclaimer: string | null
}

export interface BookingConfirmApiError {
  status: number
  code: string | null
  message: string
  errors?: Record<string, string[]>
  insurancePreCheckStatus?: string | null
  insurancePreCheckDisclaimer?: string | null
}

export type BookingConfirmApiResult =
  | {
      ok: true
      data: BookingConfirmResponse
    }
  | {
      ok: false
      error: BookingConfirmApiError
    }

export interface InsuranceDraft {
  patientName: string
  providerName: string
  memberId: string
}

export interface InsuranceResultSnapshot {
  status: InsurancePreCheckResult['status']
  disclaimer: string
  isSoftCheckOnly: boolean
  lookupTimedOut: boolean
}

export interface BookingConfirmationState {
  appointmentId: string
  slotId: string
  preferredSlotId: string | null
  status: string
  confirmationMessage: string
  insuranceSummary: string
  insuranceResult: InsuranceResultSnapshot
  submittedAtUtc: string
}

export interface BookingDraftState {
  selectedSlot: SlotSearchItem | null
  preferredSlotId: string | null
  insurance: InsuranceDraft
  insuranceResult: InsuranceResultSnapshot | null
  latestSlotOptions: SlotSearchItem[]
  latestConflictMessage: string | null
  latestConfirmation: BookingConfirmationState | null
}
