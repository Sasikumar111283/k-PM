import { useEffect } from 'react'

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
  useEffect(() => {
    if (!isOpen) {
      return
    }

    function handleKeyDown(event: KeyboardEvent): void {
      if (event.key === 'Escape' && !isSubmitting) {
        onCancel()
      }
    }

    window.addEventListener('keydown', handleKeyDown)

    return () => {
      window.removeEventListener('keydown', handleKeyDown)
    }
  }, [isOpen, isSubmitting, onCancel])

  if (!isOpen) {
    return null
  }

  return (
    <div className="admin-modal-backdrop" role="presentation">
      <div
        className="admin-modal"
        role="dialog"
        aria-modal="true"
        aria-labelledby="admin-deactivate-title"
      >
        <h2 id="admin-deactivate-title">Deactivate account?</h2>
        <p>
          This will immediately remove sign-in access for <strong>{userName}</strong>.
        </p>
        <div className="admin-modal-actions">
          <button type="button" className="admin-button-secondary" onClick={onCancel} disabled={isSubmitting}>
            Cancel
          </button>
          <button type="button" className="admin-button-danger" onClick={onConfirm} disabled={isSubmitting}>
            {isSubmitting ? 'Deactivating...' : 'Deactivate'}
          </button>
        </div>
      </div>
    </div>
  )
}
