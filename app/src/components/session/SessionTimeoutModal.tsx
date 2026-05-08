interface SessionTimeoutModalProps {
  isOpen: boolean
  countdownSeconds: number
  isSaving: boolean
  onStaySignedIn: () => Promise<void>
  onSaveAndSignOut: () => Promise<void>
}

export default function SessionTimeoutModal({
  isOpen,
  countdownSeconds,
  isSaving,
  onStaySignedIn,
  onSaveAndSignOut,
}: SessionTimeoutModalProps) {
  if (!isOpen) {
    return null
  }

  return (
    <div className="session-timeout-backdrop" role="presentation">
      <section
        className="session-timeout-modal"
        role="dialog"
        aria-modal="true"
        aria-labelledby="session-timeout-title"
      >
        <h2 id="session-timeout-title">Session expiring</h2>
        <p>
          Your session will expire in <strong>{countdownSeconds} seconds</strong> due to inactivity.
          Stay signed in to continue where you left off.
        </p>

        <div className="session-timeout-actions">
          <button type="button" className="primary-button" onClick={onStaySignedIn} disabled={isSaving}>
            Stay Signed In
          </button>
          <button
            type="button"
            className="secondary-button"
            onClick={onSaveAndSignOut}
            disabled={isSaving}
          >
            {isSaving ? 'Saving...' : 'Save & Sign Out'}
          </button>
        </div>
      </section>
    </div>
  )
}
