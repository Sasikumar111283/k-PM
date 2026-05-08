import { apiRequest, HttpClientError } from './httpClient'

export interface LoginRequest {
  email: string
  password: string
}

export interface LoginResponse {
  accessToken: string
  refreshToken: string
  expiresIn: number
  accessTokenExpiresAtUtc: string
  role: string
}

export interface RefreshRequest {
  refreshToken: string
}

export interface SessionStateResponse {
  status: string
  code: string
  message: string
  timestampUtc: string
}

export interface AuthApiError {
  status: number
  code: string | null
  message: string
}

export type ApiResult<T> =
  | {
      ok: true
      data: T
    }
  | {
      ok: false
      error: AuthApiError
    }

function toApiError(error: unknown): AuthApiError {
  if (error instanceof HttpClientError) {
    return {
      status: error.status,
      code: error.code,
      message: error.message,
    }
  }

  return {
    status: 0,
    code: 'NETWORK_ERROR',
    message: 'Unable to reach the service. Please try again.',
  }
}

export async function login(request: LoginRequest): Promise<ApiResult<LoginResponse>> {
  try {
    const data = await apiRequest<LoginResponse>('/api/v1/auth/login', {
      method: 'POST',
      body: request,
      skipSessionExpiredHandling: true,
    })

    return {
      ok: true,
      data,
    }
  } catch (error) {
    return {
      ok: false,
      error: toApiError(error),
    }
  }
}

export async function refresh(request: RefreshRequest): Promise<ApiResult<LoginResponse>> {
  try {
    const data = await apiRequest<LoginResponse>('/api/v1/auth/refresh', {
      method: 'POST',
      body: request,
      skipSessionExpiredHandling: true,
    })

    return {
      ok: true,
      data,
    }
  } catch (error) {
    return {
      ok: false,
      error: toApiError(error),
    }
  }
}

export async function keepAlive(
  request: RefreshRequest,
  accessToken: string,
): Promise<ApiResult<LoginResponse>> {
  try {
    const data = await apiRequest<LoginResponse>('/api/v1/auth/session/keep-alive', {
      method: 'POST',
      body: request,
      accessToken,
      skipSessionExpiredHandling: true,
    })

    return {
      ok: true,
      data,
    }
  } catch (error) {
    return {
      ok: false,
      error: toApiError(error),
    }
  }
}

export async function signOutSession(
  request: RefreshRequest,
  accessToken: string,
): Promise<ApiResult<SessionStateResponse>> {
  try {
    const data = await apiRequest<SessionStateResponse>('/api/v1/auth/session/sign-out', {
      method: 'POST',
      body: request,
      accessToken,
      skipSessionExpiredHandling: true,
    })

    return {
      ok: true,
      data,
    }
  } catch (error) {
    return {
      ok: false,
      error: toApiError(error),
    }
  }
}
