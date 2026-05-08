import { appointmentTypeLabel, isWaitlistFulfilled, type WaitlistEntry } from '../../types/waitlist'

interface WaitlistEntryCardProps {
  entry: WaitlistEntry
  isRemoving: boolean
  onRemove: (entry: WaitlistEntry) => void
}

function formatDate(value: string): string {
  return new Date(`${value}T00:00:00Z`).toLocaleDateString([], {
    dateStyle: 'medium',
  })
}

function formatDateTime(value: string | null): string {
  if (!value) {
    return 'Not notified yet'
  }

  return new Date(value).toLocaleString([], {
    dateStyle: 'medium',
    timeStyle: 'short',
  })
}

export default function WaitlistEntryCard({ entry, isRemoving, onRemove }: WaitlistEntryCardProps) {
  const fulfilled = isWaitlistFulfilled(entry)

  return (
    <article className={`waitlist-entry-card ${fulfilled ? 'waitlist-entry-card-fulfilled' : ''}`}>
      <div className="waitlist-entry-header">
        <div>
          <h3>{appointmentTypeLabel(entry.appointmentType)}</h3>
          <p>
            Requested window: {formatDate(entry.fromDate)} to {formatDate(entry.toDate)}
          </p>
        </div>

        {fulfilled ? (
          <span className="waitlist-status-pill waitlist-status-pill-success">Fulfilled</span>
        ) : (
          <div className="waitlist-position-badge" aria-label={`Position ${entry.position} in queue`}>
            <strong>#{entry.position}</strong>
            <span>in queue</span>
          </div>
        )}
      </div>

      <dl className="waitlist-entry-details">
        <dt>Joined</dt>
        <dd>{new Date(entry.createdAtUtc).toLocaleString([], { dateStyle: 'medium', timeStyle: 'short' })}</dd>
        <dt>Status</dt>
        <dd>{fulfilled ? 'Availability alert sent' : entry.status}</dd>
        <dt>Last alert</dt>
        <dd>{formatDateTime(entry.lastNotificationAttemptAtUtc)}</dd>
      </dl>

      <div className="waitlist-entry-note" role="note">
        {fulfilled
          ? 'A matching slot was found and a booking alert was sent. Booking remains first-come-first-served.'
          : 'You will receive an availability alert when a matching slot opens. Booking remains first-come-first-served.'}
      </div>

      <div className="waitlist-entry-actions">
        <span className={`waitlist-status-pill ${fulfilled ? 'waitlist-status-pill-info' : 'waitlist-status-pill-default'}`}>
          {fulfilled ? 'Notification sent' : 'Active'}
        </span>
        <button
          type="button"
          className="slot-button-ghost waitlist-remove-button"
          onClick={() => onRemove(entry)}
          disabled={isRemoving}
        >
          {isRemoving ? 'Removing...' : 'Remove from waitlist'}
        </button>
      </div>
    </article>
  )
}