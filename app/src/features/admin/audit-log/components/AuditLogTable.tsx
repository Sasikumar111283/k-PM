import LoadingSkeleton from '../../../../components/common/LoadingSkeleton'
import ResponsiveTableCard from '../../../../components/responsive/ResponsiveTableCard'
import type { AuditLogEntry } from '../../../../types/adminAuditLog'

interface AuditLogTableProps {
  items: AuditLogEntry[]
  page: number
  pageSize: number
  totalCount: number
  isLoading: boolean
  errorMessage: string | null
  hasActiveFilters: boolean
  onPageChange: (nextPage: number) => void
}

function formatTimestamp(iso: string): string {
  if (!iso) {
    return 'Unknown'
  }

  try {
    const date = new Date(iso)
    return date.toLocaleString(undefined, {
      dateStyle: 'medium',
      timeStyle: 'medium',
      timeZone: 'UTC',
    })
  } catch {
    return iso
  }
}

function toActionPillClass(action: string): string {
  const normalized = action.trim().toLowerCase()

  if (normalized === 'delete') {
    return 'audit-pill audit-pill-danger'
  }

  if (normalized === 'update' || normalized === 'swap') {
    return 'audit-pill audit-pill-warning'
  }

  if (normalized === 'view' || normalized === 'login') {
    return 'audit-pill audit-pill-info'
  }

  return 'audit-pill audit-pill-neutral'
}

export default function AuditLogTable({
  items,
  page,
  pageSize,
  totalCount,
  isLoading,
  errorMessage,
  hasActiveFilters,
  onPageChange,
}: AuditLogTableProps) {
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize))
  const canGoBack = page > 1
  const canGoForward = page < totalPages
  const start = totalCount === 0 ? 0 : (page - 1) * pageSize + 1
  const end = Math.min(page * pageSize, totalCount)

  if (isLoading) {
    return <LoadingSkeleton variant="table" rows={6} columns={6} />
  }

  if (errorMessage) {
    return (
      <div className="admin-alert" role="alert">
        <p>{errorMessage}</p>
      </div>
    )
  }

  if (items.length === 0) {
    return (
      <section className="audit-empty-state" aria-live="polite">
        <h2>{hasActiveFilters ? 'No matching audit records' : 'No audit records available yet'}</h2>
        <p>
          {hasActiveFilters
            ? 'Try adjusting filters or clearing search to broaden results.'
            : 'Audit events will appear here once activity is recorded.'}
        </p>
      </section>
    )
  }

  return (
    <section className="audit-table-card" aria-label="Audit records">
      <div className="audit-mobile-cards">
        {items.map((item) => (
          <ResponsiveTableCard
            key={`audit-card-${item.auditId}`}
            title={formatTimestamp(item.timestamp)}
            subtitle={item.entityType}
            badge={<span className={toActionPillClass(item.action)}>{item.action}</span>}
            fields={[
              {
                label: 'Actor',
                value: (
                  <>
                    <div className="audit-actor-id">{item.actorUserId}</div>
                    <div className="audit-muted">{item.actorRole}</div>
                  </>
                ),
              },
              { label: 'Entity ID', value: <span className="audit-mono">{item.entityId}</span> },
              { label: 'Source IP', value: <span className="audit-mono">{item.sourceIpAddress}</span> },
            ]}
          />
        ))}
      </div>

      <div className="audit-table-wrap">
        <table className="audit-table">
          <thead>
            <tr>
              <th scope="col">Timestamp (UTC)</th>
              <th scope="col">Actor</th>
              <th scope="col">Action</th>
              <th scope="col">Entity</th>
              <th scope="col">Entity ID</th>
              <th scope="col">Source IP</th>
            </tr>
          </thead>
          <tbody>
            {items.map((item) => (
              <tr key={item.auditId}>
                <td className="audit-mono">{formatTimestamp(item.timestamp)}</td>
                <td>
                  <div className="audit-actor-id">{item.actorUserId}</div>
                  <div className="audit-muted">{item.actorRole}</div>
                </td>
                <td>
                  <span className={toActionPillClass(item.action)}>{item.action}</span>
                </td>
                <td>{item.entityType}</td>
                <td className="audit-mono">{item.entityId}</td>
                <td className="audit-mono audit-muted">{item.sourceIpAddress}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="audit-pagination-row">
        <span className="audit-muted">
          Showing {start}-{end} of {totalCount}
        </span>
        <div className="audit-pagination-actions">
          <button
            type="button"
            className="admin-button-secondary"
            onClick={() => onPageChange(page - 1)}
            disabled={!canGoBack}
          >
            Previous
          </button>
          <span className="audit-page-label">
            Page {page} of {totalPages}
          </span>
          <button
            type="button"
            className="admin-button-secondary"
            onClick={() => onPageChange(page + 1)}
            disabled={!canGoForward}
          >
            Next
          </button>
        </div>
      </div>
    </section>
  )
}
