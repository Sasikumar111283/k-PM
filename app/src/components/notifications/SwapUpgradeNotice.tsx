import { Link } from 'react-router-dom'
import type { SwapNotificationItem } from '../../types/swapNotification'
import './swap-upgrade-notice.css'

interface SwapUpgradeNoticeProps {
  notification: SwapNotificationItem
  onDismiss: (notificationId: string) => void
}

function formatSlotDate(value: string): string {
  return new Date(value).toLocaleString([], {
    dateStyle: 'medium',
    timeStyle: 'short',
  })
}

export default function SwapUpgradeNotice({ notification, onDismiss }: SwapUpgradeNoticeProps) {
  const newSlot = `${formatSlotDate(notification.newSlotStartDateTimeUtc)} to ${formatSlotDate(
    notification.newSlotEndDateTimeUtc,
  )}`

  return (
    <aside className="swap-upgrade-notice" role="status" aria-live="polite">
      <div className="swap-upgrade-notice-content">
        <p className="swap-upgrade-notice-title">Appointment upgraded to your preferred slot</p>
        <p className="swap-upgrade-notice-message">
          {notification.message} <strong>{newSlot}</strong>
          {notification.originalSlotReleased ? ' Your original slot has been released.' : ''}
        </p>
      </div>
      <div className="swap-upgrade-notice-actions">
        <Link to="/patient/appointments" className="swap-upgrade-action-link">
          View details
        </Link>
        <button
          type="button"
          className="swap-upgrade-action-button"
          onClick={() => {
            onDismiss(notification.notificationId)
          }}
        >
          Got it
        </button>
      </div>
    </aside>
  )
}
