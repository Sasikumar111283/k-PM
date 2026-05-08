interface ManualSwitchBannerProps {
  appointmentId: string
  onSwitch: () => void
  isLoading?: boolean
  /** Show a prominent version when in fallback/unavailable state */
  variant?: 'persistent' | 'fallback' | 'auto-activated'
  message?: string
  ctaLabel?: string
}

/**
 * Persistent switch-to-manual control visible at every step of SCR-008.
 *
 * UXR-102: Manual form CTA MUST be present at all steps; switching preserves entered data.
 * AC-5: Timeout / AI-failure paths show a clear CTA with no indefinite spinner.
 */
export default function ManualSwitchBanner({
  onSwitch,
  isLoading = false,
  variant = 'persistent',
  message,
  ctaLabel,
}: ManualSwitchBannerProps) {
  if (variant === 'fallback') {
    return (
      <div className="manual-switch-banner" role="alert" aria-live="assertive">
        <p>
          <strong>AI assistant unavailable.</strong>{' '}
          {message ??
            'Your entered data has been preserved. Switch to the manual form to complete your intake.'}
        </p>
        <button
          type="button"
          className="manual-switch-link"
          onClick={onSwitch}
          disabled={isLoading}
          aria-label={ctaLabel ?? 'Switch to manual intake form'}
        >
          {ctaLabel ?? 'Use Manual Form'}
        </button>
      </div>
    )
  }

  if (variant === 'auto-activated') {
    return (
      <div className="manual-switch-banner" role="status" aria-live="polite">
        <p>
          <strong>Manual intake is currently active.</strong>{' '}
          {message ??
            'You can continue in manual mode and switch back to AI chat any time it is available.'}
        </p>
        <button
          type="button"
          className="manual-switch-link"
          onClick={onSwitch}
          disabled={isLoading}
          aria-label={ctaLabel ?? 'Switch intake mode'}
        >
          {ctaLabel ?? 'Switch Intake Mode'}
        </button>
      </div>
    )
  }

  return (
    <div className="manual-switch-banner" role="status">
      <p>{message ?? 'Prefer to fill out a form instead?'}</p>
      <button
        type="button"
        className="manual-switch-link"
        onClick={onSwitch}
        disabled={isLoading}
        aria-label={ctaLabel ?? 'Switch to manual intake form'}
      >
        {ctaLabel ?? 'Switch to Manual Form'}
      </button>
    </div>
  )
}
