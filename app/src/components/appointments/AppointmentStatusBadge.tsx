import styles from './AppointmentStatusBadge.module.css'
import { toFriendlyAppointmentStatus } from '../../types/staffAppointments'

interface StatusPresentation {
  className: string
  icon: string
  label: string
}

interface AppointmentStatusBadgeProps {
  status: string | null | undefined
}

function toStatusPresentation(status: string | null | undefined): StatusPresentation {
  const friendlyStatus = toFriendlyAppointmentStatus(status)

  if (friendlyStatus === 'Arrived') {
    return {
      className: styles.arrived,
      icon: '✓',
      label: 'Arrived',
    }
  }

  if (friendlyStatus === 'Confirmed') {
    return {
      className: styles.confirmed,
      icon: '●',
      label: 'Confirmed',
    }
  }

  if (friendlyStatus === 'Completed') {
    return {
      className: styles.completed,
      icon: '✓',
      label: 'Completed',
    }
  }

  if (friendlyStatus === 'Cancelled') {
    return {
      className: styles.cancelled,
      icon: '✕',
      label: 'Cancelled',
    }
  }

  if (friendlyStatus === 'Draft') {
    return {
      className: styles.draft,
      icon: '○',
      label: 'Draft',
    }
  }

  return {
    className: styles.unknown,
    icon: '○',
    label: friendlyStatus,
  }
}

export default function AppointmentStatusBadge({ status }: AppointmentStatusBadgeProps) {
  const presentation = toStatusPresentation(status)

  return (
    <span
      className={`${styles.badge} ${presentation.className}`}
      role="status"
      aria-label={`Appointment status: ${presentation.label}`}
    >
      <span className={styles.icon} aria-hidden="true">
        {presentation.icon}
      </span>
      <span>{presentation.label}</span>
    </span>
  )
}