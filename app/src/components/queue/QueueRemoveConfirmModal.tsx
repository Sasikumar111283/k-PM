import { useRef } from 'react'
import FocusScope from '../accessibility/FocusScope'
import type { SameDayQueueItem } from '../../types/staffQueue'
import './queue-manager.css'

interface QueueRemoveConfirmModalProps {
  open: boolean
  item: SameDayQueueItem | null
  busy?: boolean
  onCancel: () => void
  onConfirm: (item: SameDayQueueItem) => Promise<void>
}

export function QueueRemoveConfirmModal({
  open,
  item,
  busy = false,
  onCancel,
  onConfirm,
}: QueueRemoveConfirmModalProps) {
  const cancelButtonRef = useRef<HTMLButtonElement>(null)

  if (!open || !item) {
    return null
  }

  return (
    <div className="queue-modal-overlay" role="presentation" onClick={onCancel}>
      <FocusScope
        initialFocus={cancelButtonRef}
        onEscape={onCancel}
      >
        <div
          role="dialog"
          aria-modal="true"
          aria-labelledby="queue-remove-modal-title"
          aria-describedby="queue-remove-modal-description"
          className="queue-modal modal-focus-trap"
          onClick={(event) => event.stopPropagation()}
        >
          <h2 id="queue-remove-modal-title">Confirm queue removal</h2>
          <p id="queue-remove-modal-description">
            Remove {item.patientName} from position {item.queuePosition}? This action requires explicit confirmation.
          </p>

          <div className="queue-modal-actions">
            <button
              ref={cancelButtonRef}
              type="button"
              className="queue-modal-cancel"
              onClick={onCancel}
              disabled={busy}
            >
              Cancel
            </button>
            <button
              type="button"
              className="queue-modal-confirm"
              onClick={() => void onConfirm(item)}
              disabled={busy}
            >
              Confirm remove
            </button>
          </div>
        </div>
      </FocusScope>
    </div>
  )
}
