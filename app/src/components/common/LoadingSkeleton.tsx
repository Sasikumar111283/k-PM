import { SkeletonBlock, SkeletonLine } from './Skeleton'
import styles from './LoadingSkeleton.module.css'

interface LoadingSkeletonProps {
  variant?: 'card' | 'card-list' | 'table' | 'stat-grid'
  rows?: number
  columns?: number
  count?: number
}

export default function LoadingSkeleton({
  variant = 'card',
  rows = 6,
  columns = 6,
  count = 3,
}: LoadingSkeletonProps) {
  if (variant === 'table') {
    return (
      <div role="status" aria-live="polite" aria-label="Loading audit records">
        <span className="sr-only">Loading audit records</span>
        <div className={styles['skeleton-panel']}>
          <div
            className={styles['table-header']}
            style={{ gridTemplateColumns: `repeat(${columns}, minmax(0, 1fr))` }}
          >
            {Array.from({ length: columns }, (_, i) => (
              <SkeletonLine key={`header-${i}`} />
            ))}
          </div>
          <div className={styles['table-row-grid']}>
            {Array.from({ length: rows }, (_, rowIndex) => (
              <div
                key={`row-${rowIndex}`}
                className={styles['table-row']}
                style={{ gridTemplateColumns: `repeat(${columns}, minmax(0, 1fr))` }}
              >
                {Array.from({ length: columns }, (_, colIndex) => (
                  <SkeletonBlock key={`cell-${rowIndex}-${colIndex}`} />
                ))}
              </div>
            ))}
          </div>
        </div>
      </div>
    )
  }

  if (variant === 'card-list') {
    return (
      <div role="status" aria-live="polite" aria-label="Loading content">
        <span className="sr-only">Loading content</span>
        <div className={styles['card-list']} aria-hidden="true">
          {Array.from({ length: count }, (_, index) => (
            <article key={`card-${index}`} className={styles.card}>
              <SkeletonLine className={styles['card-title']} />
              <SkeletonLine className={styles['card-line']} />
              <SkeletonLine className={styles['card-line-short']} />
            </article>
          ))}
        </div>
      </div>
    )
  }

  if (variant === 'stat-grid') {
    return (
      <div role="status" aria-live="polite" aria-label="Loading metrics">
        <span className="sr-only">Loading metrics</span>
        <div className={styles['stat-grid']} aria-hidden="true">
          {Array.from({ length: count }, (_, index) => (
            <article key={`stat-${index}`} className={styles['stat-card']}>
              <SkeletonLine className={styles['stat-kicker']} />
              <SkeletonBlock className={styles['stat-value']} />
              <SkeletonLine className={styles['stat-line']} />
            </article>
          ))}
        </div>
      </div>
    )
  }

  return (
    <div role="status" aria-live="polite" aria-label="Loading content">
      <span className="sr-only">Loading content</span>
      <div className={styles['skeleton-panel']} aria-hidden="true">
        <SkeletonBlock />
      </div>
    </div>
  )
}

