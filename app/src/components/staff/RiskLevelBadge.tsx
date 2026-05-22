/**
 * RiskLevelBadge Component
 * Displays appointment no-show risk level with color, icon, and text label
 * Satisfies UXR-205 (accessibility) and UXR-402 (visual design)
 * 
 * Design Tokens Applied:
 * - High Risk: color.semantic.critical (var(--color-semantic-critical)) + âš  icon
 * - Medium Risk: color.semantic.warning (var(--color-semantic-warning)) + â— icon  
 * - Low Risk: color.semantic.success (var(--color-semantic-success)) + âœ“ icon
 * - Pending: color.neutral.500 (var(--color-neutral-500)) + â± icon (color-blind safe)
 */

import type { RiskLevel } from '../../types/staffDashboard'
import styles from './RiskLevelBadge.module.css'

interface RiskLevelBadgeProps {
  level: RiskLevel | null
  label?: string
  icon?: string
  tone?: 'danger' | 'warning' | 'success' | 'neutral'
  className?: string
}

/**
 * Renders accessible risk level badge with semantic color + icon + text
 * Fallback to 'Pending' state for null risk value
 */
export default function RiskLevelBadge({
  level,
  label,
  icon,
  tone,
  className,
}: RiskLevelBadgeProps) {
  // Determine badge appearance based on risk level or fallback to Pending
  const badgeLabel = label ?? level ?? 'Pending'
  const badgeIcon = icon ?? ''
  const badgeTone = tone ?? 'neutral'

  // Map tone to CSS class for color styling
  const toneClass = `badge-${badgeTone}`

  // ARIA label for screen readers
  const ariaLabel = `Risk level: ${badgeLabel}`

  return (
    <span
      className={`${styles['risk-badge']} ${styles[toneClass]} ${className ?? ''}`}
      role="status"
      aria-label={ariaLabel}
    >
      {badgeIcon && (
        <span className={styles['badge-icon']} aria-hidden="true">
          {badgeIcon}
        </span>
      )}
      <span className={styles['badge-label']}>{badgeLabel}</span>
    </span>
  )
}

