interface BookingConflictBannerProps {
  message: string
  onRefresh: () => void
  onDismiss: () => void
}

export default function BookingConflictBanner({
  message,
  onRefresh,
  onDismiss,
}: BookingConflictBannerProps) {
  return (
    <div className="slot-banner slot-banner-warning slot-banner-action" role="status" aria-live="polite">
      <p>{message}</p>
      <div className="slot-banner-actions">
        <button type="button" className="slot-button-secondary" onClick={onRefresh}>
          Refresh slots
        </button>
        <button type="button" className="slot-button-ghost" onClick={onDismiss} aria-label="Dismiss message">
          Dismiss
        </button>
      </div>
    </div>
  )
}
