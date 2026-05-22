import { useEffect } from 'react'
import { NavLink, useLocation } from 'react-router-dom'
import { useAuthSession } from '../../context/AuthSessionContext'
import { useNotificationContext } from '../../context/NotificationContext'
import type { UserRole } from '../../types/authSession'
import './primary-nav.css'

interface NavItem {
  id: string
  label: string
  path: string
  roles: UserRole[]
  icon?: string
}

const staffPatientContextStorageKey = 'propeliq.staff.last-patient-id.v1'
const staffPatient360FallbackPath = '/staff/patient-360'
const staffCodeVerificationFallbackPath = '/staff/code-verification'

const navItems: NavItem[] = [
  {
    id: 'patient-dashboard',
    label: 'Dashboard',
    path: '/patient/dashboard',
    roles: ['Patient'],
  },
  {
    id: 'patient-book-appointment',
    label: 'Book Appointment',
    path: '/patient/appointments/slots',
    roles: ['Patient'],
    icon: '📅',
  },
  {
    id: 'patient-my-appointments',
    label: 'My Appointments',
    path: '/patient/appointments',
    roles: ['Patient'],
    icon: '🗂',
  },
  {
    id: 'patient-health-intake',
    label: 'Health Intake',
    path: '/patient/intake',
    roles: ['Patient'],
    icon: '💬',
  },
  {
    id: 'patient-profile',
    label: 'My Profile',
    path: '/patient/profile',
    roles: ['Patient'],
    icon: '👤',
  },
  {
    id: 'staff-dashboard',
    label: 'Dashboard',
    path: '/staff/dashboard',
    roles: ['Staff'],
    icon: '⊞',
  },
  {
    id: 'staff-walkin-booking',
    label: 'Walk-in Booking',
    path: '/staff/walkin-booking',
    roles: ['Staff'],
    icon: '➕',
  },
  {
    id: 'staff-same-day-queue',
    label: "Today's Queue",
    path: '/staff/queue',
    roles: ['Staff'],
    icon: '📋',
  },
  {
    id: 'staff-patient-360',
    label: 'Patient 360°',
    path: '/staff/dashboard',
    roles: ['Staff'],
    icon: '🔬',
  },
  {
    id: 'staff-code-verification',
    label: 'Code Verification',
    path: '/staff/dashboard',
    roles: ['Staff'],
    icon: '✓',
  },
  {
    id: 'documents-upload',
    label: 'Documents',
    path: '/documents/upload',
    roles: ['Patient'],
    icon: '📎',
  },
  {
    id: 'admin-dashboard',
    label: 'User Management',
    path: '/admin/dashboard',
    roles: ['Admin'],
  },
  {
    id: 'admin-reminder-configurations',
    label: 'Reminder Configuration',
    path: '/admin/reminder-configurations',
    roles: ['Admin'],
  },
  {
    id: 'admin-audit-log',
    label: 'Audit Log',
    path: '/admin/audit-log',
    roles: ['Admin'],
  },
  {
    id: 'admin-ai-report',
    label: 'AI Report',
    path: '/admin/ai-report',
    roles: ['Admin'],
  },
]

function getStaffPatientIdFromPath(pathname: string): string | null {
  const match = pathname.match(/^\/staff\/patients\/([^/]+)\/(360|code-verification)$/)

  if (!match) {
    return null
  }

  const rawPatientId = decodeURIComponent(match[1] ?? '').trim()
  return rawPatientId.length > 0 ? rawPatientId : null
}

function getStoredStaffPatientId(): string | null {
  if (typeof window === 'undefined') {
    return null
  }

  const rawStoredValue = window.sessionStorage.getItem(staffPatientContextStorageKey)
  const storedPatientId = rawStoredValue?.trim() ?? ''
  return storedPatientId.length > 0 ? storedPatientId : null
}

export default function PrimaryNav({ role }: { role: UserRole }) {
  const location = useLocation()
  const visibleItems = navItems.filter((item) => item.roles.includes(role))

  const staffPatientIdFromPath = role === 'Staff'
    ? getStaffPatientIdFromPath(location.pathname)
    : null

  useEffect(() => {
    if (role !== 'Staff' || !staffPatientIdFromPath || typeof window === 'undefined') {
      return
    }

    window.sessionStorage.setItem(staffPatientContextStorageKey, staffPatientIdFromPath)
  }, [role, staffPatientIdFromPath])

  const staffPatientId = staffPatientIdFromPath ?? (role === 'Staff' ? getStoredStaffPatientId() : null)

  const staffPatient360Path = staffPatientId
    ? `/staff/patients/${encodeURIComponent(staffPatientId)}/360`
    : staffPatient360FallbackPath
  const staffCodeVerificationPath = staffPatientId
    ? `/staff/patients/${encodeURIComponent(staffPatientId)}/code-verification`
    : staffCodeVerificationFallbackPath

  const resolvedItems = visibleItems.map((item) => {
    if (item.id === 'staff-patient-360') {
      return {
        ...item,
        path: staffPatient360Path,
      }
    }

    if (item.id === 'staff-code-verification') {
      return {
        ...item,
        path: staffCodeVerificationPath,
      }
    }

    return item
  })

  const { unreadCount } = useNotificationContext()
  const { signOut } = useAuthSession()

  return (
    <nav className="primary-nav" aria-label="Primary navigation">
      <div className="primary-nav-logo">
        {role === 'Patient' && (
          <>
            Patient<span>Access</span>
          </>
        )}
        {role === 'Staff' && (
          <>
            Staff<span>Portal</span>
          </>
        )}
        {role === 'Admin' && (
          <>
            Patient<span>Access</span>
          </>
        )}
      </div>

      <ul className="primary-nav-list">
        {resolvedItems.map((item) => (
          <li key={item.id}>
            <NavLink
              to={item.path}
              className={({ isActive }) =>
                isActive ? 'primary-nav-link primary-nav-link-active' : 'primary-nav-link'
              }
            >
              {(role === 'Patient' || role === 'Staff') && item.icon ? <span aria-hidden="true" className="primary-nav-link-icon">{item.icon}</span> : null}
              <span className="primary-nav-link-label">{item.label}</span>
              {role === 'Patient' && item.id === 'patient-my-appointments' && unreadCount > 0 && (
                <span className="primary-nav-notification-badge" aria-label={`${unreadCount} unread updates`}>
                  {unreadCount}
                </span>
              )}
            </NavLink>
          </li>
        ))}
      </ul>

      <div className="primary-nav-footer">
        <button
          type="button"
          className="primary-nav-logout-btn"
          onClick={() => signOut('manual')}
        >
          Sign out
        </button>
      </div>
    </nav>
  )
}
