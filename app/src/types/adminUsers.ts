export type AdminUserRole = 'Patient' | 'Staff' | 'Admin'
export type AdminCreateUserRole = 'Patient' | 'Staff'

export interface AdminUserListItem {
  userId: string
  name: string
  email: string
  role: AdminUserRole
  isActive: boolean
}

export interface AdminCreateUserRequest {
  email: string
  firstName: string
  lastName: string
  role: AdminCreateUserRole
  password?: string
}

export interface AdminUpdateUserRoleRequest {
  role: AdminUserRole
}

export interface AdminCreateUserResponse {
  code: string
  message: string
  userId: string
  invitationDispatched: boolean
}

export interface AdminLifecycleResponse {
  code: string
  message: string
}

export interface AdminResendVerificationResponse {
  message: string
  verificationDispatched: boolean
}

export interface AdminApiError {
  status: number
  code: string | null
  message: string
  errors?: Record<string, string[]>
}

export type AdminApiResult<T> =
  | {
      ok: true
      data: T
    }
  | {
      ok: false
      error: AdminApiError
    }
