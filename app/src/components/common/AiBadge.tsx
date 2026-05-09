import styles from './AiBadge.module.css'
import type { AiBadgeVariant } from '../../types/patient360Tabbed'

interface AiBadgeProps {
  variant: AiBadgeVariant
  className?: string
}

const labels: Record<AiBadgeVariant, string> = {
  'ai-unconfirmed': 'AI',
  'ai-suggested': 'AI suggested',
  confirmed: 'Confirmed',
  unreviewed: 'Unreviewed',
  'pending-review': 'Pending review',
  'dedup-pending': 'De-duplication pending',
  canonical: 'Canonical',
}

export default function AiBadge({ variant, className }: AiBadgeProps) {
  const label = labels[variant]

  return (
    <span
      className={`${styles['ai-badge']} ${styles[`variant-${variant}`]} ${className ?? ''}`}
      aria-label={label}
      title={label}
    >
      {label}
    </span>
  )
}
