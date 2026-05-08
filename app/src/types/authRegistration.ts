export interface RegisterPatientRequest {
  email: string
  password: string
  firstName: string
  lastName: string
  dateOfBirth: string
  phoneNumber?: string
}

export interface RegisterPatientResponse {
  userId: string
  email: string
  message: string
  verificationExpiry: string
}

export interface DuplicateEmailResponse {
  error: string
  code: string
  passwordResetUrl: string
}

export interface VerifyEmailResponse {
  status: string
  code: string
  message: string
  redirectUrl: string | null
  canResendVerification: boolean
}

export interface ResendVerificationRequest {
  email: string
}

export interface ResendVerificationResponse {
  message: string
  verificationDispatched: boolean
}

export interface ValidationErrors {
  [field: string]: string[]
}

export type RegisterPatientApiResult =
  | { kind: 'pending'; data: RegisterPatientResponse }
  | { kind: 'duplicate'; data: DuplicateEmailResponse }
  | { kind: 'validation'; errors: ValidationErrors }
  | { kind: 'error'; message: string }

export const verifyEmailStatuses = {
  activated: 'Activated',
  alreadyVerified: 'AlreadyVerified',
  linkExpired: 'LinkExpired',
} as const

export type VerifyEmailStatus =
  (typeof verifyEmailStatuses)[keyof typeof verifyEmailStatuses]
