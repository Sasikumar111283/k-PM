interface InlineAlertProps {
  title?: string
  message: string
  tone?: 'info' | 'success' | 'warning' | 'critical'
  ctaLabel?: string
  ctaHref?: string
  onCtaClick?: () => void
  className?: string
}

export default function InlineAlert({
  title,
  message,
  tone = 'info',
  ctaLabel,
  ctaHref,
  onCtaClick,
  className,
}: InlineAlertProps) {
  const role = tone === 'critical' ? 'alert' : 'status'
  const live = tone === 'critical' ? 'assertive' : 'polite'

  return (
    <div className={`inline-alert inline-alert-${tone} ${className ?? ''}`.trim()} role={role} aria-live={live}>
      <div className="inline-alert-content">
        {title && <p className="inline-alert-title">{title}</p>}
        <p className="inline-alert-message">{message}</p>
      </div>
      {ctaLabel && ctaHref && (
        <a className="inline-alert-cta" href={ctaHref} onClick={onCtaClick}>
          {ctaLabel}
        </a>
      )}
      {ctaLabel && !ctaHref && onCtaClick && (
        <button type="button" className="inline-alert-cta" onClick={onCtaClick}>
          {ctaLabel}
        </button>
      )}
    </div>
  )
}
