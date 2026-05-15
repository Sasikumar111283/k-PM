import { NavLink } from 'react-router-dom'
import { useAuthSession } from '../../context/AuthSessionContext'
import { useNotificationContext } from '../../context/NotificationContext'
import type { UserRole } from '../../types/authSession'
import './primary-nav.css'

interface NavItem {
  id: string
  label: string
  path: string
  roles: UserRole[]
}

const navItems: NavItem[] = [
  {
    id: 'patient-dashboard',
    label: 'Patient Dashboard',
    path: '/patient/dashboard',
    roles: ['Patient'],
  },
  {
    id: 'patient-book-appointment',
    label: 'Book Appointment',
    path: '/patient/appointments/slots',
    roles: ['Patient'],
  },
  {
    id: 'patient-my-appointments',
    label: 'My Appointments',
    path: '/patient/appointments',
    roles: ['Patient'],
  },
  {
    id: 'patient-health-intake',
    label: 'Health Intake',
    path: '/patient/intake',
    roles: ['Patient'],
  },
  {
    id: 'documents-upload',
    label: 'Documents',
    path: '/documents/upload',
    roles: ['Patient', 'Staff'],
  },
  {
    id: 'patient-profile',
    label: 'My Profile',
    path: '/patient/profile',
    roles: ['Patient'],
  },
  {
    id: 'staff-dashboard',
    label: 'Staff Dashboard',
    path: '/staff/dashboard',
    roles: ['Staff'],
  },
  {
    id: 'staff-walkin-booking',
    label: 'Walk-in Booking',
    path: '/staff/walkin-booking',
    roles: ['Staff'],
  },
  {
    id: 'staff-same-day-queue',
    label: 'Same-Day Queue',
    path: '/staff/queue',
    roles: ['Staff'],
  },
  {
    id: 'staff-reminder-configurations',
    label: 'Reminder Configuration',
    path: '/staff/reminder-configurations',
    roles: ['Staff'],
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

export default function PrimaryNav({ role }: { role: UserRole }) {
  const visibleItems = navItems.filter((item) => item.roles.includes(role))
  const { unreadCount } = useNotificationContext()
  const { signOut } = useAuthSession()

  return (
    <nav className="primary-nav" aria-label="Primary navigation">
      <div className="primary-nav-logo">
        Patient<span>Access</span>
      </div>

      <div className="primary-nav-role-badge">{role}</div>

      <ul className="primary-nav-list">
        {visibleItems.map((item) => (
          <li key={item.id}>
            <NavLink
              to={item.path}
              className={({ isActive }) =>
                isActive ? 'primary-nav-link primary-nav-link-active' : 'primary-nav-link'
              }
            >
              <span>{item.label}</span>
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
