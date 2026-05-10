import { SkeletonBlock, SkeletonLine } from './Skeleton'

interface LoadingSkeletonProps {
  variant?: 'card' | 'table'
  rows?: number
  columns?: number
}

export default function LoadingSkeleton({
  variant = 'card',
  rows = 6,
  columns = 6,
}: LoadingSkeletonProps) {
  if (variant === 'table') {
    return (
      <div role="status" aria-live="polite" aria-label="Loading audit records">
        <span className="sr-only">Loading audit records</span>
        <div style={{ border: '1px solid #d6deea', borderRadius: 12, background: '#ffffff', padding: 12 }}>
          <div style={{ display: 'grid', gridTemplateColumns: `repeat(${columns}, minmax(0, 1fr))`, gap: 8 }}>
            {Array.from({ length: columns }, (_, i) => (
              <SkeletonLine key={`header-${i}`} />
            ))}
          </div>
          <div style={{ marginTop: 10, display: 'grid', gap: 10 }}>
            {Array.from({ length: rows }, (_, rowIndex) => (
              <div
                key={`row-${rowIndex}`}
                style={{ display: 'grid', gridTemplateColumns: `repeat(${columns}, minmax(0, 1fr))`, gap: 8 }}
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

  return (
    <div role="status" aria-live="polite" aria-label="Loading content">
      <span className="sr-only">Loading content</span>
      <SkeletonBlock />
    </div>
  )
}
