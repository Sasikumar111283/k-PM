interface ConfirmationDownloadButtonProps {
  isLoading: boolean
  isRetrying: boolean
  onClick: () => void
}

export default function ConfirmationDownloadButton({
  isLoading,
  isRetrying,
  onClick,
}: ConfirmationDownloadButtonProps) {
  const label = isLoading
    ? 'Preparing download...'
    : isRetrying
      ? 'Retry download confirmation'
      : 'Download confirmation'

  return (
    <button
      type="button"
      className="slot-button-secondary"
      onClick={onClick}
      disabled={isLoading}
      aria-busy={isLoading}
    >
      {label}
    </button>
  )
}
