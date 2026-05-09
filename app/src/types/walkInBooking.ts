export type WalkInAppointmentTypeCode = 0 | 1

export type WalkInLinkMode = 'create-new' | 'link-existing'

export interface WalkInAccountCreateRequest {
  email: string
  password: string
  firstName?: string
  lastName?: string
  dateOfBirth?: string
}

export interface CreateWalkInBookingRequest {
  fullName: string
  phoneNumber: string
  slotId?: string
  queueOnly: boolean
  appointmentType: WalkInAppointmentTypeCode
  linkMode: 0 | 1
  existingPatientId?: string
  createPatientAccount: boolean
  account?: WalkInAccountCreateRequest
}

export interface CreateWalkInBookingResponse {
  success: boolean
  code: string
  message: string
  appointmentId: string | null
  queueEntryId: string | null
  queuePosition: number | null
  assignedSlotId: string | null
  appointmentStatus: string | null
  patientId: string | null
  accountCreated: boolean
  accountFailureCode: string | null
  accountFailureMessage: string | null
}

export interface WalkInPatientMatchResponse {
  patientId: string
  fullName: string
  phoneNumber: string | null
  email: string | null
  isActive: boolean
  createdAtUtc: string
}

export interface WalkInBookingApiError {
  status: number
  code: string | null
  message: string
  errors?: Record<string, string[]>
}

export type CreateWalkInBookingApiResult =
  | { ok: true; data: CreateWalkInBookingResponse }
  | { ok: false; error: WalkInBookingApiError }

export type WalkInPatientMatchApiResult =
  | { ok: true; data: WalkInPatientMatchResponse[] }
  | { ok: false; error: WalkInBookingApiError }

export function toApiLinkMode(mode: WalkInLinkMode): 0 | 1 {
  return mode === 'link-existing' ? 1 : 0
}
