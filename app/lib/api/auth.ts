import { ApiError, LoginRequest, LoginResponse } from '@/types/auth';

const API_BASE = process.env.NEXT_PUBLIC_API_URL ?? '/api/v1';

/**
 * Generic POST helper.
 * Maps HTTP error codes to user-safe ApiError objects — raw server errors
 * must never reach the UI (UXR-601, OWASP A05).
 */
async function post<T>(path: string, body?: unknown): Promise<T> {
  let response: Response;

  try {
    response = await fetch(`${API_BASE}${path}`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      // Sends the HttpOnly refresh-token cookie on refresh calls (AC-3)
      credentials: 'include',
      body: body !== undefined ? JSON.stringify(body) : undefined,
    });
  } catch {
    // Network-level failure (DNS, TLS, offline) — do not surface details
    const err: ApiError = {
      message: 'Unable to connect. Please try again.',
      status: 0,
    };
    throw err;
  }

  if (!response.ok) {
    // Generic auth message — never disclose which field failed (AC-2, OWASP A07)
    const message =
      response.status === 401
        ? 'Invalid email or password'
        : 'An unexpected error occurred. Please try again.';

    const err: ApiError = { message, status: response.status };
    throw err;
  }

  return response.json() as Promise<T>;
}

export async function loginUser(req: LoginRequest): Promise<LoginResponse> {
  return post<LoginResponse>('/auth/login', req);
}

/** Uses the HttpOnly refresh-token cookie — no token in body needed */
export async function refreshToken(): Promise<LoginResponse> {
  return post<LoginResponse>('/auth/refresh');
}
