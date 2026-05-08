export type CalendarProvider = 'Google' | 'Microsoft'

export interface CalendarConnectionState {
  provider: CalendarProvider
  isAuthorized: boolean
  isRevoked: boolean
  lastAuthorizedAtUtc: string | null
  accessTokenExpiresAtUtc: string | null
  lastFailureAtUtc: string | null
  lastFailureCode: string | null
}

export interface CalendarAuthorizationStartResponse {
  provider: CalendarProvider
  authorizationUrl: string
  stateExpiresAtUtc: string
}

export interface CalendarAuthorizationCallbackState {
  provider: CalendarProvider | null
  code: string | null
  message: string | null
}

export interface CalendarSyncApiError {
  status: number
  code: string | null
  message: string
}

export type CalendarSyncApiResult<T> =
  | {
      ok: true
      data: T
    }
  | {
      ok: false
      error: CalendarSyncApiError
    }
