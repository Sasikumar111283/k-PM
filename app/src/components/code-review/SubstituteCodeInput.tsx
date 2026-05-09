import { useRef, useState } from 'react'
import styles from './SubstituteCodeInput.module.css'

interface SubstituteCodeInputProps {
  originalCode: string
  isSubmitting: boolean
  onConfirm: (substituteCode: string) => void
  onCancel: () => void
}

const MAX_CODE_LENGTH = 64

/**
 * Free-text substitute code entry for SCR-018 (AC-3 / us_044).
 * Phase 1: no online ICD-10/CPT validation gate — accepts any non-empty string up to 64 chars.
 * Focus is moved to the input on mount to streamline keyboard navigation.
 */
export default function SubstituteCodeInput({
  originalCode,
  isSubmitting,
  onConfirm,
  onCancel,
}: SubstituteCodeInputProps) {
  const [value, setValue] = useState('')
  const [touched, setTouched] = useState(false)
  const inputRef = useRef<HTMLInputElement>(null)

  const isInvalid = touched && value.trim().length === 0

  function handleConfirm() {
    setTouched(true)
    const trimmed = value.trim()
    if (!trimmed) {
      inputRef.current?.focus()
      return
    }
    onConfirm(trimmed)
  }

  function handleKeyDown(e: React.KeyboardEvent) {
    if (e.key === 'Enter') {
      handleConfirm()
    } else if (e.key === 'Escape') {
      onCancel()
    }
  }

  return (
    <div className={styles['substitute-wrap']} role="group" aria-label="Substitute code entry">
      <p className={styles['substitute-label']}>
        Enter substitute code for <code className={styles['orig-code']}>{originalCode}</code>
      </p>
      <p className={styles['substitute-note']}>
        Phase 1: free-text entry. ICD-10/CPT format validation will be added in a future sprint.
      </p>
      <div className={styles['substitute-row']}>
        <input
          ref={inputRef}
          type="text"
          className={`${styles['substitute-input']} ${isInvalid ? styles['input-invalid'] : ''}`}
          placeholder="e.g. M54.5"
          value={value}
          maxLength={MAX_CODE_LENGTH}
          disabled={isSubmitting}
          aria-label="Substitute code"
          aria-invalid={isInvalid}
          aria-describedby={isInvalid ? 'substitute-error' : undefined}
          autoFocus
          onChange={(e) => setValue(e.target.value)}
          onBlur={() => setTouched(true)}
          onKeyDown={handleKeyDown}
        />
        <button
          type="button"
          className={`${styles['sub-btn']} ${styles['btn-confirm']}`}
          disabled={isSubmitting}
          aria-busy={isSubmitting}
          onClick={handleConfirm}
        >
          {isSubmitting ? 'Saving…' : 'Confirm'}
        </button>
        <button
          type="button"
          className={`${styles['sub-btn']} ${styles['btn-cancel']}`}
          disabled={isSubmitting}
          onClick={onCancel}
        >
          Cancel
        </button>
      </div>
      {isInvalid && (
        <p id="substitute-error" className={styles['input-error-msg']} role="alert">
          Substitute code is required.
        </p>
      )}
      <p className={styles['char-count']} aria-live="polite">
        {value.length}/{MAX_CODE_LENGTH}
      </p>
    </div>
  )
}
