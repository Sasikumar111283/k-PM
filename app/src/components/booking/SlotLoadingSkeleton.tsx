export default function SlotLoadingSkeleton() {
  return (
    <div className="slot-skeleton-grid" aria-hidden="true">
      {Array.from({ length: 6 }).map((_, index) => (
        <div key={index} className="slot-skeleton-card">
          <span className="slot-skeleton-line slot-skeleton-line-lg" />
          <span className="slot-skeleton-line" />
          <span className="slot-skeleton-line slot-skeleton-line-sm" />
        </div>
      ))}
    </div>
  )
}
