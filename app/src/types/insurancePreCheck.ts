export type InsurancePreCheckStatus =
  | 'Verified'
  | 'Unverified'
  | 'Not Found'
  | 'Not Provided'
  | 'Check Unavailable'

export interface InsurancePreCheckRequest {
  providerName: string
  memberId: string
}

export interface InsurancePreCheckResult {
  status: InsurancePreCheckStatus
  disclaimer: string
  isSoftCheckOnly: boolean
  lookupTimedOut: boolean
}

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
}
