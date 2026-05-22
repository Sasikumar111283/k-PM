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
  emailRemindersEnabled: boolean
  smsRemindersEnabled: boolean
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
  emailRemindersEnabled: boolean
  smsRemindersEnabled: boolean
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
  | 'emailRemindersEnabled'
  | 'smsRemindersEnabled'

export interface ProfileFormValues {
  email: string
  firstName: string
  lastName: string
  dateOfBirth: string
  phoneNumber: string
  biologicalSex: string
  address: string
  insuranceProviderName: string
  insuranceMemberId: string
  emailRemindersEnabled: boolean
  smsRemindersEnabled: boolean
}

export type ProfileFieldErrors = Partial<Record<ProfileFieldName | 'general' | 'insurance', string[]>>

export interface ProfileSessionSnapshot {
  email: string
  firstName: string
  lastName: string
}
