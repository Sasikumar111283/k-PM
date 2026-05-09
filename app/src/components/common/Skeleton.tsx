import styles from './Skeleton.module.css'

interface SkeletonProps {
  className?: string
}

/** Generic shimmer line skeleton */
export function SkeletonLine({ className }: SkeletonProps) {
  return <div className={`${styles.skeleton} ${styles.line} ${className ?? ''}`} aria-hidden="true" />
}

/** Generic shimmer block skeleton */
export function SkeletonBlock({ className }: SkeletonProps) {
  return <div className={`${styles.skeleton} ${styles.block} ${className ?? ''}`} aria-hidden="true" />
}

/**
 * SCR-018 suggestion card skeleton variant (UXR-501: must appear within 200ms).
 * Mirrors the TrustFirstCodeSuggestionCard visual structure:
 * header → citation block → action controls.
 */
export function CodeSuggestionCardSkeleton() {
  return (
    <div className={styles['code-card-skeleton']} role="status" aria-label="Loading code suggestion">
      {/* Card header: code value + confidence bar */}
      <div className={styles['skeleton-card-header']}>
        <div className={styles['skeleton-header-left']}>
          <SkeletonLine className={styles['w-24']} />
          <SkeletonLine className={styles['w-40']} />
        </div>
        <SkeletonBlock className={styles['skeleton-confidence']} />
      </div>

      {/* Citation block skeleton (trust-first — rendered before action skeleton) */}
      <div className={styles['skeleton-citation']}>
        <SkeletonLine className={styles['w-48']} />
        <SkeletonLine className={styles['w-full']} />
        <SkeletonLine className={styles['w-5-6']} />
        <SkeletonLine className={styles['w-3-4']} />
      </div>

      {/* Action group skeleton */}
      <div className={styles['skeleton-actions']}>
        <SkeletonBlock className={styles['skeleton-btn']} />
        <SkeletonBlock className={styles['skeleton-btn']} />
        <SkeletonBlock className={styles['skeleton-btn']} />
      </div>
    </div>
  )
}

/** Renders N card skeletons for the SCR-018 loading state. */
export function CodeSuggestionPanelSkeleton({ count = 3 }: { count?: number }) {
  return (
    <div role="status" aria-live="polite" aria-label="Loading code suggestions">
      <span className="sr-only">Loading AI code suggestions…</span>
      {Array.from({ length: count }, (_, i) => (
        <CodeSuggestionCardSkeleton key={i} />
      ))}
    </div>
  )
}
