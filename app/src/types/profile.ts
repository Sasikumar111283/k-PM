export interface ProfileView {
  email: string
  firstName: string
  lastName: string
  dateOfBirth: string | null
  phoneNumber: string | null
  biologicalSex: string | null
  address: string | null
  insuranceProviderName: string | null
  insuranceMemberId: string | null
}

export interface ProfileUpdateRequest {
  email: string
  firstName: string
  lastName: string
  dateOfBirth: string | null
  phoneNumber: string | null
  biologicalSex: string | null
  address: string | null
  insuranceProviderName: string | null
  insuranceMemberId: string | null
}

export interface ProfileUpdateResponse {
  success: boolean
  message: string
  profile?: ProfileView
  errors?: Record<string, string[]>
}

export interface ProfileApiError {
  status: number
  code: string | null
  message: string
}

export type ProfileFieldName =
  | 'email'
  | 'firstName'
  | 'lastName'
  | 'dateOfBirth'
  | 'phoneNumber'
  | 'biologicalSex'
  | 'address'
  | 'insuranceProviderName'
  | 'insuranceMemberId'

export type ProfileFormValues = Record<ProfileFieldName, string>

export type ProfileFieldErrors = Partial<Record<ProfileFieldName | 'general' | 'insurance', string[]>>

export interface ProfileSessionSnapshot {
  email: string
  firstName: string
  lastName: string
}
