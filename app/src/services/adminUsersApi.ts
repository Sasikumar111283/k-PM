import type {
  AdminApiError,
  AdminApiResult,
  AdminCreateUserRequest,
  AdminCreateUserResponse,
  AdminLifecycleResponse,
  AdminResendVerificationResponse,
  AdminUpdateUserRoleRequest,
  AdminUserListItem,
} from '../types/adminUsers'

interface ErrorPayload {
  code?: string
  message?: string
  error?: string
  errors?: Record<string, string[]>
}

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')

function getApiUrl(path: string): string {
  if (!apiBaseUrl) {
    return path
  }

  return `${apiBaseUrl}${path}`
}

async function readJsonBody<T>(response: Response): Promise<T | null> {
  const text = await response.text()

  if (!text) {
    return null
  }

  return JSON.parse(text) as T
}

function toApiError(status: number, payload: ErrorPayload | null, fallback: string): AdminApiError {
  return {
    status,
    code: payload?.code ?? null,
    message: payload?.message ?? payload?.error ?? fallback,
    errors: payload?.errors,
  }
}

function createHeaders(accessToken: string, includeJson: boolean): HeadersInit {
  const headers: Record<string, string> = {
    Authorization: `Bearer ${accessToken}`,
  }

  if (includeJson) {
    headers['Content-Type'] = 'application/json'
  }

  return headers
}

export async function searchAdminUsers(
  accessToken: string,
  query: string,
): Promise<AdminApiResult<AdminUserListItem[]>> {
  try {
    const searchTerm = query.trim()
    const endpoint = searchTerm
      ? `/api/v1/admin/users?query=${encodeURIComponent(searchTerm)}`
      : '/api/v1/admin/users'

    const response = await fetch(getApiUrl(endpoint), {
      method: 'GET',
      headers: createHeaders(accessToken, false),
    })

    const payload = await readJsonBody<AdminUserListItem[] & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to load users right now.'),
      }
    }

    return {
      ok: true,
      data: Array.isArray(payload) ? payload : [],
    }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error while loading users. Please try again.',
      },
    }
  }
}

export async function createAdminUser(
  accessToken: string,
  request: AdminCreateUserRequest,
): Promise<AdminApiResult<AdminCreateUserResponse>> {
  try {
    const response = await fetch(getApiUrl('/api/v1/admin/users'), {
      method: 'POST',
      headers: createHeaders(accessToken, true),
      body: JSON.stringify(request),
    })

    const payload = await readJsonBody<AdminCreateUserResponse & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to create user account.'),
      }
    }

    if (!payload?.userId) {
      return {
        ok: false,
        error: {
          status: response.status,
          code: 'EMPTY_RESPONSE',
          message: 'Create user response was incomplete.',
        },
      }
    }

    return {
      ok: true,
      data: payload,
    }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error while creating user. Please try again.',
      },
    }
  }
}

export async function updateAdminUserRole(
  accessToken: string,
  userId: string,
  request: AdminUpdateUserRoleRequest,
): Promise<AdminApiResult<AdminLifecycleResponse>> {
  try {
    const response = await fetch(getApiUrl(`/api/v1/admin/users/${encodeURIComponent(userId)}/role`), {
      method: 'PUT',
      headers: createHeaders(accessToken, true),
      body: JSON.stringify(request),
    })

    const payload = await readJsonBody<AdminLifecycleResponse & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to update user role.'),
      }
    }

    return {
      ok: true,
      data: {
        code: payload?.code ?? 'ROLE_UPDATED',
        message: payload?.message ?? 'User role updated successfully.',
      },
    }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error while updating user role. Please try again.',
      },
    }
  }
}

export async function deactivateAdminUser(
  accessToken: string,
  userId: string,
): Promise<AdminApiResult<AdminLifecycleResponse>> {
  try {
    const response = await fetch(
      getApiUrl(`/api/v1/admin/users/${encodeURIComponent(userId)}/deactivate`),
      {
        method: 'PATCH',
        headers: createHeaders(accessToken, false),
      },
    )

    const payload = await readJsonBody<AdminLifecycleResponse & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to deactivate user account.'),
      }
    }

    return {
      ok: true,
      data: {
        code: payload?.code ?? 'USER_DEACTIVATED',
        message: payload?.message ?? 'User account deactivated successfully.',
      },
    }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error while deactivating user. Please try again.',
      },
    }
  }
}

export async function resendVerificationEmail(
  accessToken: string,
  email: string,
): Promise<AdminApiResult<AdminResendVerificationResponse>> {
  try {
    const response = await fetch(getApiUrl('/api/v1/auth/resend-verification'), {
      method: 'POST',
      headers: createHeaders(accessToken, true),
      body: JSON.stringify({ email }),
    })

    const payload = await readJsonBody<AdminResendVerificationResponse & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to resend verification email.'),
      }
    }

    return {
      ok: true,
      data: {
        message:
          payload?.message ?? 'If your account is pending verification, a new verification email has been sent.',
        verificationDispatched: payload?.verificationDispatched ?? true,
      },
    }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error while resending verification. Please try again.',
      },
    }
  }
}
