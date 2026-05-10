import { useEffect, useId, useState } from 'react'
import styles from './LateArrivalNoteModal.module.css'

interface LateArrivalNoteModalProps {
  open: boolean
  appointmentLabel: string
  scheduledAtLabel: string
  isLateArrival: boolean
  isSubmitting: boolean
  onConfirm: (lateArrivalNote?: string) => Promise<boolean>
  onDismiss: () => void
}

export default function LateArrivalNoteModal({
  open,
  appointmentLabel,
  scheduledAtLabel,
  isLateArrival,
  isSubmitting,
  onConfirm,
  onDismiss,
}: LateArrivalNoteModalProps) {
  const [lateArrivalNote, setLateArrivalNote] = useState('')
  const descriptionId = useId()

  useEffect(() => {
    if (!open) {
      return
    }

    setLateArrivalNote('')
  }, [open])

  useEffect(() => {
    if (!open) {
      return
    }

    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape' && !isSubmitting) {
        onDismiss()
      }
    }

    window.addEventListener('keydown', handleKeyDown)

    return () => {
      window.removeEventListener('keydown', handleKeyDown)
    }
  }, [isSubmitting, onDismiss, open])

  if (!open) {
    return null
  }

  async function handleConfirm(): Promise<void> {
    const didSucceed = await onConfirm(lateArrivalNote.trim() || undefined)
    if (didSucceed) {
      onDismiss()
    }
  }

  return (
    <div className={styles.overlay} role="presentation" onClick={isSubmitting ? undefined : onDismiss}>
      <div
        className={styles.dialog}
        role="dialog"
        aria-modal="true"
        aria-labelledby="late-arrival-modal-title"
        aria-describedby={descriptionId}
        onClick={(event) => event.stopPropagation()}
      >
        <div className={styles.header}>
          <h2 id="late-arrival-modal-title" className={styles.title}>
            Confirm check-in
          </h2>
          <p className={styles.summary}>{appointmentLabel}</p>
          <p id={descriptionId} className={styles.description}>
            Scheduled {scheduledAtLabel}. Marking this patient as arrived records an audit event for the front desk action.
          </p>
        </div>

        {isLateArrival && (
          <div className={styles.lateNotice} role="status" aria-live="polite">
            This patient is checking in after the scheduled start time. Add an optional late-arrival note for staff handoff.
          </div>
        )}

        <div className={styles.field}>
          <label htmlFor="late-arrival-note" className={styles.label}>
            Late-arrival note (optional)
          </label>
          <textarea
            id="late-arrival-note"
            className={styles.textarea}
            value={lateArrivalNote}
            onChange={(event) => setLateArrivalNote(event.target.value)}
            placeholder="Add any front-desk context for the provider or queue handoff."
            maxLength={512}
            disabled={isSubmitting}
          />
          <p className={styles.fieldHint}>Visible only in staff-facing appointment context.</p>
        </div>

        <div className={styles.actions}>
          <button type="button" className="slot-button-secondary" onClick={onDismiss} disabled={isSubmitting}>
            Cancel
          </button>
          <button type="button" className="slot-button-primary" onClick={() => void handleConfirm()} disabled={isSubmitting}>
            {isSubmitting ? 'Saving...' : 'Confirm check-in'}
          </button>
        </div>
      </div>
    </div>
  )
}