import type { WaitlistEntry } from '../../types/waitlist'

interface RemoveWaitlistConfirmModalProps {
  entry: WaitlistEntry | null
  isSubmitting: boolean
  onCancel: () => void
  onConfirm: (entry: WaitlistEntry) => Promise<void>
}

export default function RemoveWaitlistConfirmModal({
  entry,
  isSubmitting,
  onCancel,
  onConfirm,
}: RemoveWaitlistConfirmModalProps) {
  if (!entry) {
    return null
  }

  return (
    <div className="waitlist-modal-backdrop" role="presentation">
      <section
        className="waitlist-modal waitlist-modal-compact"
        role="dialog"
        aria-modal="true"
        aria-labelledby="remove-waitlist-title"
      >
        <header className="waitlist-modal-header">
          <div>
            <h2 id="remove-waitlist-title">Remove from waitlist</h2>
            <p>Your requested window and position will be cleared immediately.</p>
          </div>
        </header>

        <div className="waitlist-modal-note" role="note">
          This confirmation is required because waitlist entries are not removed automatically if you book a different slot.
        </div>

        <div className="waitlist-modal-actions">
          <button type="button" className="slot-button-secondary" onClick={onCancel} disabled={isSubmitting}>
            Keep entry
          </button>
          <button
            type="button"
            className="slot-button-primary waitlist-danger-button"
            onClick={() => {
              void onConfirm(entry)
            }}
            disabled={isSubmitting}
          >
            {isSubmitting ? 'Removing...' : 'Confirm removal'}
          </button>
        </div>
      </section>
    </div>
  )
}