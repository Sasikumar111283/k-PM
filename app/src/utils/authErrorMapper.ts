import type { AuthApiError } from '../services/authApi'
import type { LoginUiError } from '../types/authSession'

export function mapAuthErrorToUi(error: AuthApiError): LoginUiError {
  const code = (error.code ?? '').toUpperCase()

  if (code === 'INVALID_CREDENTIALS') {
    return {
      type: 'invalid-credentials',
      message: 'Invalid email or password.',
    }
  }

  if (code === 'ACCOUNT_LOCKED') {
    return {
      type: 'locked-account',
      message: 'Account locked. Too many failed attempts. Try again in 15 minutes.',
    }
  }

  if (code === 'UNKNOWN_ROLE') {
    return {
      type: 'unknown-role',
      message: 'Your account role is not recognized. Please sign in again or contact support.',
    }
  }

  if (code === 'SESSION_EXPIRED') {
    return {
      type: 'session-expired',
      message: 'Session expired. Please sign in again.',
    }
  }

  if (error.status === 0 || code === 'NETWORK_ERROR') {
    return {
      type: 'network-error',
      message: 'Unable to reach the service. Check your connection and retry.',
    }
  }

  return {
    type: 'generic-error',
    message: 'Unable to sign in right now. Please try again.',
  }
}
