import { useRef } from 'react'
import FocusScope from '../accessibility/FocusScope'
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
  const cancelButtonRef = useRef<HTMLButtonElement>(null)

  if (!entry) {
    return null
  }

  return (
    <div className="waitlist-modal-backdrop" role="presentation" onClick={onCancel}>
      <FocusScope
        initialFocus={cancelButtonRef}
        onEscape={onCancel}
      >
        <section
          className="waitlist-modal waitlist-modal-compact modal-focus-trap"
          role="dialog"
          aria-modal="true"
          aria-labelledby="remove-waitlist-title"
          onClick={(e) => e.stopPropagation()}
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
            <button
              ref={cancelButtonRef}
              type="button"
              className="slot-button-secondary"
              onClick={onCancel}
              disabled={isSubmitting}
            >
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
      </FocusScope>
    </div>
  )
}