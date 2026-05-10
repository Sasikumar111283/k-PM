import { useRef } from 'react'
import FocusScope from '../accessibility/FocusScope'

interface DeactivateUserModalProps {
  isOpen: boolean
  userName: string
  isSubmitting: boolean
  onCancel: () => void
  onConfirm: () => void
}

export default function DeactivateUserModal({
  isOpen,
  userName,
  isSubmitting,
  onCancel,
  onConfirm,
}: DeactivateUserModalProps) {
  const cancelButtonRef = useRef<HTMLButtonElement>(null)

  if (!isOpen) {
    return null
  }

  return (
    <div className="admin-modal-backdrop" role="presentation">
      <FocusScope
        initialFocus={cancelButtonRef}
        onEscape={onCancel}
      >
        <div
          className="admin-modal modal-focus-trap"
          role="dialog"
          aria-modal="true"
          aria-labelledby="admin-deactivate-title"
        >
          <h2 id="admin-deactivate-title">Deactivate account?</h2>
          <p>
            This will immediately remove sign-in access for <strong>{userName}</strong>.
          </p>

          <div style={{ display: 'flex', gap: '12px', marginTop: '20px' }}>
            <button
              ref={cancelButtonRef}
              type="button"
              className="secondary-button"
              onClick={onCancel}
              disabled={isSubmitting}
            >
              Cancel
            </button>
            <button
              type="button"
              className="primary-button"
              onClick={onConfirm}
              disabled={isSubmitting}
            >
              {isSubmitting ? 'Deactivating...' : 'Deactivate'}
            </button>
          </div>
        </div>
      </FocusScope>
    </div>
  )
}
