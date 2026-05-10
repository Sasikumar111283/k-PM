import styles from './ConfidenceBar.module.css'

interface ConfidenceBarProps {
  /** Confidence score in [0, 1] range. */
  score: number
  /** Width of the bar track (CSS value). Defaults to '90px'. */
  trackWidth?: string
}

/**
 * Reusable confidence bar with always-visible numeric percentage (AC-5, UXR-404, UXR-205).
 *
 * Color tiers (bar fill + number color):
 *   high   80â€“100%  green   var(--color-semantic-success)
 *   medium 60â€“79%   amber   var(--color-semantic-warning)
 *   low    0â€“59%    red     var(--color-semantic-critical)
 *
 * A numeric label is ALWAYS rendered adjacent to the color bar so the
 * information is conveyed without relying on color alone (UXR-205).
 */
export default function ConfidenceBar({ score, trackWidth }: ConfidenceBarProps) {
  const pct = Math.round(Math.max(0, Math.min(1, score)) * 100)

  const tier: 'high' | 'medium' | 'low' =
    pct >= 80 ? 'high' : pct >= 60 ? 'medium' : 'low'

  return (
    <div className={styles['confidence-wrap']}>
      <div
        className={styles['confidence-track']}
        style={trackWidth ? { width: trackWidth, maxWidth: trackWidth } : undefined}
        role="progressbar"
        aria-valuenow={pct}
        aria-valuemin={0}
        aria-valuemax={100}
        aria-label={`Confidence ${pct}%`}
      >
        <div
          className={`${styles['confidence-fill']} ${styles[`fill-${tier}`]}`}
          style={{ width: `${pct}%` }}
        />
      </div>
      <span className={`${styles['confidence-pct']} ${styles[`pct-${tier}`]}`}>
        {pct}%
      </span>
    </div>
  )
}

