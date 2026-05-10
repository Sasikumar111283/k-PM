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
        <div className="audit-filter-field">
          <label htmlFor="audit-from-date">From date</label>
          <input
            id="audit-from-date"
            type="date"
            value={value.fromDate}
            onChange={(event) => onChange({ ...value, fromDate: event.target.value })}
          />
        </div>

        <div className="audit-filter-field">
          <label htmlFor="audit-to-date">To date</label>
          <input
            id="audit-to-date"
            type="date"
            value={value.toDate}
            onChange={(event) => onChange({ ...value, toDate: event.target.value })}
          />
        </div>

        <div className="audit-filter-field">
          <label htmlFor="audit-actor-role">Actor role</label>
          <select
            id="audit-actor-role"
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
        </div>

        <div className="audit-filter-field">
          <label htmlFor="audit-action-type">Action type</label>
          <select
            id="audit-action-type"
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
        </div>
      </div>

      <div className="audit-filter-actions">
        <div className="audit-filter-field audit-filter-search">
          <label htmlFor="audit-entity-search">Entity ID search</label>
          <input
            id="audit-entity-search"
            type="search"
            placeholder="Search by entity ID"
            value={value.entityIdQuery}
            onChange={(event) => onChange({ ...value, entityIdQuery: event.target.value })}
          />
        </div>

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
