/** Role values must match the role claim returned by POST /api/v1/auth/login */
export type UserRole = 'Patient' | 'Staff' | 'Admin';

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  accessToken: string;
  role: UserRole;
  /** Lifetime of the access token in seconds (15 min = 900) */
  expiresIn: number;
}

/** Typed error propagated from the API client — never exposes raw HTTP details to UI */
export interface ApiError {
  /** User-safe message (never stack traces or raw API text, UXR-601) */
  message: string;
  status: number;
}

export function isApiError(err: unknown): err is ApiError {
  return (
    typeof err === 'object' &&
    err !== null &&
    'message' in err &&
    'status' in err
  );
}
