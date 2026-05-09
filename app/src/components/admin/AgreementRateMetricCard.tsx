import type { AgreementRateThreshold, ActionBreakdown } from '../../types/clinicalCodeSuggestion'
import styles from './AgreementRateMetricCard.module.css'

interface AgreementRateMetricCardProps {
  overallAgreementRatePercent: number | null
  thresholdStatus: AgreementRateThreshold
  thresholdLabel: string
  actionBreakdown: ActionBreakdown
}

const THRESHOLD_ICONS: Record<AgreementRateThreshold, string> = {
  MeetsTarget: '✓',
  BelowTargetAmber: '⚠',
  BelowTargetRed: '✕',
  Unavailable: '–',
}

const VALUE_CLASS: Record<AgreementRateThreshold, string> = {
  MeetsTarget: styles['value-meets-target'],
  BelowTargetAmber: styles['value-amber'],
  BelowTargetRed: styles['value-red'],
  Unavailable: styles['value-unavailable'],
}

const BADGE_CLASS: Record<AgreementRateThreshold, string> = {
  MeetsTarget: styles['badge-meets-target'],
  BelowTargetAmber: styles['badge-amber'],
  BelowTargetRed: styles['badge-red'],
  Unavailable: styles['badge-unavailable'],
}

/**
 * SCR-023 primary metric card — overall agreement rate with threshold breach state.
 *
 * Renders color + text label (AC-4, UXR-205: never color alone) so the threshold
 * status is communicated accessibly.
 *
 * No-data state (overallAgreementRatePercent === null) shows "—" in place of a number.
 */
export default function AgreementRateMetricCard({
  overallAgreementRatePercent,
  thresholdStatus,
  thresholdLabel,
  actionBreakdown,
}: AgreementRateMetricCardProps) {
  const displayRate =
    overallAgreementRatePercent !== null ? `${overallAgreementRatePercent.toFixed(1)}%` : '—'

  const totalReviewed =
    actionBreakdown.acceptedCount +
    actionBreakdown.rejectedCount +
    actionBreakdown.substitutedCount

  return (
    <div className={styles['card']} role="region" aria-label="Overall agreement rate">
      <div className={styles['label']}>Overall Agreement Rate</div>

      <div
        className={`${styles['value']} ${VALUE_CLASS[thresholdStatus]}`}
        aria-label={`Overall agreement rate: ${displayRate}`}
      >
        {displayRate}
      </div>

      {/* Threshold badge — color + text label (AC-4 / UXR-205) */}
      <div
        className={`${styles['threshold-badge']} ${BADGE_CLASS[thresholdStatus]}`}
        role="status"
        aria-live="polite"
      >
        <span aria-hidden="true">{THRESHOLD_ICONS[thresholdStatus]}</span>
        <span>{thresholdLabel}</span>
      </div>

      {/* Action breakdown row */}
      <div className={styles['breakdown-row']} aria-label="Action breakdown">
        <div className={styles['breakdown-item']}>
          <span className={`${styles['breakdown-count']} ${styles['count-accepted']}`}>
            {actionBreakdown.acceptedCount.toLocaleString()}
          </span>
          <span className={styles['breakdown-label']}>Accepted</span>
        </div>
        <div className={styles['breakdown-item']}>
          <span className={`${styles['breakdown-count']} ${styles['count-rejected']}`}>
            {actionBreakdown.rejectedCount.toLocaleString()}
          </span>
          <span className={styles['breakdown-label']}>Rejected</span>
        </div>
        <div className={styles['breakdown-item']}>
          <span className={`${styles['breakdown-count']} ${styles['count-substituted']}`}>
            {actionBreakdown.substitutedCount.toLocaleString()}
          </span>
          <span className={styles['breakdown-label']}>Substituted</span>
        </div>
        <div className={styles['breakdown-item']}>
          <span className={`${styles['breakdown-count']} ${styles['count-pending']}`}>
            {actionBreakdown.pendingCount.toLocaleString()}
          </span>
          <span className={styles['breakdown-label']}>Pending</span>
        </div>
      </div>

      <p className={styles['description']}>
        {totalReviewed > 0
          ? `${totalReviewed.toLocaleString()} suggestions reviewed across ${actionBreakdown.totalSuggestions.toLocaleString()} total`
          : 'No reviewed suggestions yet. Dashboard will populate once providers begin reviewing.'}
      </p>
    </div>
  )
}
