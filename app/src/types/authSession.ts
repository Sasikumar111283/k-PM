export type UserRole = 'Patient' | 'Staff' | 'Admin'

export interface AuthSession {
  accessToken: string
  refreshToken: string
  role: UserRole
  expiresIn: number
  accessTokenExpiresAtUtc: string
}

export interface LoginFormPayload {
  email: string
  password: string
}

export type LoginUiErrorType =
  | 'invalid-credentials'
  | 'locked-account'
  | 'unknown-role'
  | 'session-expired'
  | 'network-error'
  | 'generic-error'

export interface LoginUiError {
  type: LoginUiErrorType
  message: string
}

export type SignInResult =
  | {
      ok: true
      redirectTo: string
    }
  | {
      ok: false
      error: LoginUiError
    }
