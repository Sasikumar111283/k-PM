import type {
  ReminderConfigurationGroup,
  ReminderConfigurationItem,
} from '../../types/reminderConfiguration'
import ResponsiveTableCard from '../responsive/ResponsiveTableCard'
import { toAppointmentTypeLabel, toReminderChannelLabel } from '../../types/reminderConfiguration'

interface ReminderConfigTableProps {
  groups: ReminderConfigurationGroup[]
  onEdit: (item: ReminderConfigurationItem) => void
  onDelete: (item: ReminderConfigurationItem) => void
}

export default function ReminderConfigTable({ groups, onEdit, onDelete }: ReminderConfigTableProps) {
  return (
    <div className="reminder-table-wrap">
      {groups.map((group) => {
        const typeLabel = toAppointmentTypeLabel(group.appointmentType)

        return (
          <section key={typeLabel} className="reminder-group-card" aria-labelledby={`reminder-group-${typeLabel}`}>
            <div className="reminder-group-header">
              <h2 id={`reminder-group-${typeLabel}`}>{typeLabel}</h2>
              {group.usingSystemFallback && (
                <span className="reminder-fallback-badge">No custom configuration - using system defaults</span>
              )}
            </div>

            {group.configurations.length === 0 ? (
              <div className="reminder-empty-row" role="status" aria-live="polite">
                <p>No custom rows configured.</p>
                {group.effectiveFallbacks.length > 0 && (
                  <ul>
                    {group.effectiveFallbacks.map((fallback) => (
                      <li key={`${typeLabel}-${fallback.channel}-${fallback.reminderIntervalHours}`}>
                        {fallback.reminderIntervalHours}h {toReminderChannelLabel(fallback.channel)} ({fallback.source})
                      </li>
                    ))}
                  </ul>
                )}
              </div>
            ) : (
              <>
                <div className="reminder-mobile-cards">
                  {group.configurations.map((item) => (
                    <ResponsiveTableCard
                      key={`reminder-card-${item.configId}`}
                      title={`${item.reminderIntervalHours}h ${toReminderChannelLabel(item.channel)}`}
                      subtitle={item.isActive ? 'Active configuration' : 'Inactive configuration'}
                      fields={[
                        { label: 'Template', value: item.messageTemplate },
                        { label: 'Status', value: item.isActive ? 'Yes' : 'No' },
                      ]}
                      actions={(
                        <div className="reminder-row-actions">
                          <button
                            type="button"
                            className="admin-button-secondary"
                            onClick={() => onEdit(item)}
                          >
                            Edit
                          </button>
                          <button
                            type="button"
                            className="admin-button-danger"
                            onClick={() => onDelete(item)}
                          >
                            Delete
                          </button>
                        </div>
                      )}
                    />
                  ))}
                </div>

                <div className="reminder-config-table-wrap">
                  <table className="reminder-config-table" aria-label={`${typeLabel} reminder rows`}>
                    <thead>
                      <tr>
                        <th scope="col">Interval (hours)</th>
                        <th scope="col">Channel</th>
                        <th scope="col">Template</th>
                        <th scope="col">Active</th>
                        <th scope="col">Actions</th>
                      </tr>
                    </thead>
                    <tbody>
                      {group.configurations.map((item) => (
                        <tr key={item.configId}>
                          <td>{item.reminderIntervalHours}</td>
                          <td>{toReminderChannelLabel(item.channel)}</td>
                          <td className="reminder-template-preview">{item.messageTemplate}</td>
                          <td>{item.isActive ? 'Yes' : 'No'}</td>
                          <td>
                            <div className="reminder-row-actions">
                              <button
                                type="button"
                                className="admin-button-secondary"
                                onClick={() => onEdit(item)}
                              >
                                Edit
                              </button>
                              <button
                                type="button"
                                className="admin-button-danger"
                                onClick={() => onDelete(item)}
                              >
                                Delete
                              </button>
                            </div>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </>
            )}
          </section>
        )
      })}
    </div>
  )
}
