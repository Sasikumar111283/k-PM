import type { UserRole } from '../types/authSession'

export const roleDashboardRoutes: Record<UserRole, string> = {
  Patient: '/patient/dashboard',
  Staff: '/staff/dashboard',
  Admin: '/admin/dashboard',
}

export function getDashboardRouteForRole(role: string | null | undefined): string | null {
  if (!role) {
    return null
  }

  const normalized = role.trim().toLowerCase()

  if (normalized === 'patient') {
    return roleDashboardRoutes.Patient
  }

  if (normalized === 'staff') {
    return roleDashboardRoutes.Staff
  }

  if (normalized === 'admin') {
    return roleDashboardRoutes.Admin
  }

  return null
}

export function isKnownRole(role: string | null | undefined): role is UserRole {
  return getDashboardRouteForRole(role) !== null
}
