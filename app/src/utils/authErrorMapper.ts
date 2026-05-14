import type { AuthApiError } from '../services/authApi'
import type { LoginUiError } from '../types/authSession'

export function mapAuthErrorToUi(error: AuthApiError): LoginUiError {
  const code = (error.code ?? '').toUpperCase()
  const normalizedMessage = (error.message ?? '').toLowerCase()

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

  // 502/503/504 are gateway/proxy errors — the API backend is unreachable, not degraded.
  if (error.status === 502 || error.status === 503 || error.status === 504) {
    return {
      type: 'network-error',
      message: 'Unable to reach the authentication service. Ensure the API is running and retry.',
    }
  }

  if (error.status === 401) {
    return {
      type: 'invalid-credentials',
      message: 'Invalid email or password.',
    }
  }

  if (error.status === 403) {
    if (normalizedMessage.includes('antiforgery') || normalizedMessage.includes('csrf')) {
      return {
        type: 'generic-error',
        message: 'Sign-in request was rejected by server security policy. Ensure the API is running on HTTPS and retry.',
      }
    }

    return {
      type: 'generic-error',
      message: 'Sign-in request was denied. Please retry in a moment.',
    }
  }

  if (error.status >= 500) {
    return {
      type: 'generic-error',
      message: 'Authentication service is temporarily unavailable. Please try again.',
    }
  }

  return {
    type: 'generic-error',
    message: error.message && error.message !== 'Request failed.'
      ? error.message
      : 'Unable to sign in right now. Please try again.',
  }
}
