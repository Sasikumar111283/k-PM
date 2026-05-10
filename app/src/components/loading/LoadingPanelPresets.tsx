import LoadingSkeleton from '../common/LoadingSkeleton'

interface CountProps {
  count?: number
}

export function LoadingCardList({ count = 3 }: CountProps) {
  return <LoadingSkeleton variant="card-list" count={count} />
}

export function LoadingStatGrid({ count = 3 }: CountProps) {
  return <LoadingSkeleton variant="stat-grid" count={count} />
}

interface TableProps {
  rows?: number
  columns?: number
}

export function LoadingTable({ rows = 4, columns = 5 }: TableProps) {
  return <LoadingSkeleton variant="table" rows={rows} columns={columns} />
}
