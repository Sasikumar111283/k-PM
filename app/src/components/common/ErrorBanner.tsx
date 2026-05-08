interface ErrorBannerProps {
  title?: string
  message: string
  onDismiss: () => void
}

export default function ErrorBanner({ title = 'Action blocked', message, onDismiss }: ErrorBannerProps) {
  return (
    <div className="slot-banner slot-banner-critical slot-banner-action" role="alert" aria-live="assertive">
      <div>
        <p className="my-appointments-error-title">{title}</p>
        <p>{message}</p>
      </div>
      <div className="slot-banner-actions">
        <button type="button" className="slot-button-ghost" onClick={onDismiss}>
          Dismiss
        </button>
      </div>
    </div>
  )
}
