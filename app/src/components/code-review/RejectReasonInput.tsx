import styles from './RejectReasonInput.module.css'
import { useState } from 'react'

interface RejectReasonInputProps {
  codeValue: string
  isSubmitting: boolean
  onConfirm: (reason: string | undefined) => void
  onCancel: () => void
}

const MAX_REASON_LENGTH = 1024

/**
 * Optional reject reason capture for SCR-018 (AC-2 / us_044, UXR-504).
 * Reason field is intentionally optional — rejecting without a reason is valid.
 * Staff can dismiss without filling in a reason.
 */
export default function RejectReasonInput({
  codeValue,
  isSubmitting,
  onConfirm,
  onCancel,
}: RejectReasonInputProps) {
  const [reason, setReason] = useState('')

  function handleConfirm() {
    onConfirm(reason.trim() || undefined)
  }

  function handleKeyDown(e: React.KeyboardEvent<HTMLTextAreaElement>) {
    if (e.key === 'Escape') {
      onCancel()
    }
    // Ctrl/Cmd+Enter submits
    if ((e.ctrlKey || e.metaKey) && e.key === 'Enter') {
      handleConfirm()
    }
  }

  return (
    <div className={styles['reject-wrap']} role="group" aria-label="Reject reason entry">
      <p className={styles['reject-label']}>
        Reject <code className={styles['reject-code']}>{codeValue}</code>
      </p>
      <label htmlFor="reject-reason-input" className={styles['reason-label']}>
        Reason <span className={styles['optional-hint']}>(optional)</span>
      </label>
      <textarea
        id="reject-reason-input"
        className={styles['reason-textarea']}
        placeholder="Document clinical reason for rejection…"
        maxLength={MAX_REASON_LENGTH}
        rows={3}
        disabled={isSubmitting}
        value={reason}
        onChange={(e) => setReason(e.target.value)}
        onKeyDown={handleKeyDown}
        aria-label="Reject reason (optional)"
      />
      <div className={styles['reject-footer']}>
        <span className={styles['char-count']} aria-live="polite">
          {reason.length}/{MAX_REASON_LENGTH}
        </span>
        <div className={styles['reject-actions']}>
          <button
            type="button"
            className={`${styles['rej-btn']} ${styles['btn-cancel']}`}
            disabled={isSubmitting}
            onClick={onCancel}
          >
            Cancel
          </button>
          <button
            type="button"
            className={`${styles['rej-btn']} ${styles['btn-reject']}`}
            disabled={isSubmitting}
            aria-busy={isSubmitting}
            onClick={handleConfirm}
          >
            {isSubmitting ? 'Rejecting…' : 'Confirm Reject'}
          </button>
        </div>
      </div>
      <p className={styles['rej-hint']}>Press Ctrl+Enter to submit · Esc to cancel</p>
    </div>
  )
}
