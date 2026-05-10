import type {
  AuditActionFilter,
  AuditActorRoleFilter,
  AuditLogFilters,
} from '../../../../types/adminAuditLog'

interface AuditLogFilterBarProps {
  value: AuditLogFilters
  isSubmitting: boolean
  onChange: (next: AuditLogFilters) => void
  onApply: () => void
  onReset: () => void
}

const actorRoleOptions: AuditActorRoleFilter[] = ['All', 'Admin', 'Staff', 'Patient']
const actionOptions: AuditActionFilter[] = [
  'All',
  'View',
  'Create',
  'Update',
  'Delete',
  'Login',
  'Logout',
  'Swap',
  'CheckIn',
  'Deactivate',
]

export default function AuditLogFilterBar({
  value,
  isSubmitting,
  onChange,
  onApply,
  onReset,
}: AuditLogFilterBarProps) {
  return (
    <section className="audit-filter-card" aria-label="Audit log filters">
      <div className="audit-filter-grid">
        <label className="audit-filter-field">
          <span>From date</span>
          <input
            type="date"
            value={value.fromDate}
            onChange={(event) => onChange({ ...value, fromDate: event.target.value })}
          />
        </label>

        <label className="audit-filter-field">
          <span>To date</span>
          <input
            type="date"
            value={value.toDate}
            onChange={(event) => onChange({ ...value, toDate: event.target.value })}
          />
        </label>

        <label className="audit-filter-field">
          <span>Actor role</span>
          <select
            value={value.actorRole}
            onChange={(event) =>
              onChange({ ...value, actorRole: event.target.value as AuditActorRoleFilter })
            }
          >
            {actorRoleOptions.map((option) => (
              <option key={option} value={option}>
                {option === 'All' ? 'All roles' : option}
              </option>
            ))}
          </select>
        </label>

        <label className="audit-filter-field">
          <span>Action type</span>
          <select
            value={value.action}
            onChange={(event) =>
              onChange({ ...value, action: event.target.value as AuditActionFilter })
            }
          >
            {actionOptions.map((option) => (
              <option key={option} value={option}>
                {option === 'All' ? 'All actions' : option}
              </option>
            ))}
          </select>
        </label>
      </div>

      <div className="audit-filter-actions">
        <label className="audit-filter-field audit-filter-search">
          <span>Entity ID search</span>
          <input
            type="search"
            placeholder="Search by entity ID"
            value={value.entityIdQuery}
            onChange={(event) => onChange({ ...value, entityIdQuery: event.target.value })}
          />
        </label>

        <button type="button" className="admin-button-secondary" onClick={onReset} disabled={isSubmitting}>
          Reset
        </button>
        <button
          type="button"
          className="admin-button-primary"
          onClick={onApply}
          disabled={isSubmitting}
        >
          {isSubmitting ? 'Applying...' : 'Apply filters'}
        </button>
      </div>
    </section>
  )
}
