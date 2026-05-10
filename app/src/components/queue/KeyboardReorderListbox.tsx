import type { KeyboardEvent } from 'react'
import AppointmentStatusBadge from '../appointments/AppointmentStatusBadge'
import MarkArrivedAction from '../appointments/MarkArrivedAction'
import type { QueueMoveDirection, SameDayQueueItem } from '../../types/staffQueue'
import type { UserRole } from '../../types/authSession'
import './queue-manager.css'

interface KeyboardReorderListboxProps {
  items: SameDayQueueItem[]
  selectedQueueEntryId: string | null
  onSelect: (queueEntryId: string) => void
  onMove: (queueEntryId: string, direction: QueueMoveDirection) => Promise<void>
  onRequestRemove: (item: SameDayQueueItem) => void
  onMarkArrived: (item: SameDayQueueItem, lateArrivalNote?: string) => Promise<boolean>
  currentUserRole: UserRole | null | undefined
  disabled?: boolean
}

function getOptionId(queueEntryId: string): string {
  return `queue-option-${queueEntryId}`
}

export function KeyboardReorderListbox({
  items,
  selectedQueueEntryId,
  onSelect,
  onMove,
  onRequestRemove,
  onMarkArrived,
  currentUserRole,
  disabled = false,
}: KeyboardReorderListboxProps) {
  const selectedIndex = selectedQueueEntryId
    ? items.findIndex((item) => item.queueEntryId === selectedQueueEntryId)
    : -1

  const activeIndex = selectedIndex >= 0 ? selectedIndex : 0
  const activeItem = items[activeIndex]

  const handleKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
    if (disabled || items.length === 0 || !activeItem) {
      return
    }

    if (event.key === 'ArrowUp') {
      event.preventDefault()
      void onMove(activeItem.queueEntryId, 'up')
      return
    }

    if (event.key === 'ArrowDown') {
      event.preventDefault()
      void onMove(activeItem.queueEntryId, 'down')
      return
    }

    if (event.key === 'Home') {
      event.preventDefault()
      onSelect(items[0].queueEntryId)
      return
    }

    if (event.key === 'End') {
      event.preventDefault()
      onSelect(items[items.length - 1].queueEntryId)
    }
  }

  function formatArrivedAt(value: string | null): string | null {
    if (!value) {
      return null
    }

    return new Date(value).toLocaleString([], {
      dateStyle: 'medium',
      timeStyle: 'short',
    })
  }

  return (
    <section className="queue-listbox-shell" aria-labelledby="queue-listbox-title">
      <h2 id="queue-listbox-title" className="queue-listbox-title">
        Same-day queue
      </h2>
      <p className="queue-listbox-help">
        Select a patient, then use Up or Down arrow keys to reorder. Home and End move focus to first or last item.
      </p>

      <div
        className="queue-listbox"
        role="listbox"
        tabIndex={0}
        aria-activedescendant={activeItem ? getOptionId(activeItem.queueEntryId) : undefined}
        aria-label="Same-day queue reorder list"
        onKeyDown={handleKeyDown}
      >
        {items.map((item, index) => {
          const isSelected = item.queueEntryId === activeItem?.queueEntryId

          return (
            <article
              key={item.queueEntryId}
              id={getOptionId(item.queueEntryId)}
              className="queue-option"
              role="option"
              aria-selected={isSelected}
              onClick={() => onSelect(item.queueEntryId)}
            >
              <div className="queue-option-header">
                <p className="queue-patient-name">{item.patientName}</p>
                <div className="queue-option-badges">
                  <AppointmentStatusBadge status={item.status} />
                  <span className="queue-position-pill">Position {item.queuePosition}</span>
                </div>
              </div>

              <p className="queue-item-meta">Appointment type: {item.appointmentType}</p>
              {formatArrivedAt(item.arrivedAtUtc) && (
                <p className="queue-item-meta">Checked in {formatArrivedAt(item.arrivedAtUtc)}</p>
              )}
              {item.lateArrivalNote && <p className="queue-item-note">Late note: {item.lateArrivalNote}</p>}

              <div className="queue-item-actions">
                <MarkArrivedAction
                  appointmentLabel={`${item.patientName} · ${item.appointmentType}`}
                  appointmentStatus={item.status}
                  slotStartDateTimeUtc={null}
                  currentUserRole={currentUserRole}
                  isSubmitting={disabled}
                  onSubmit={(lateArrivalNote) => onMarkArrived(item, lateArrivalNote)}
                />

                <div className="queue-reorder-controls" aria-label={`Reorder controls for ${item.patientName}`}>
                  <button
                    type="button"
                    className="queue-reorder-button"
                    onClick={() => void onMove(item.queueEntryId, 'up')}
                    disabled={disabled || index === 0}
                  >
                    Move up
                  </button>
                  <button
                    type="button"
                    className="queue-reorder-button"
                    onClick={() => void onMove(item.queueEntryId, 'down')}
                    disabled={disabled || index === items.length - 1}
                  >
                    Move down
                  </button>
                </div>

                <button
                  type="button"
                  className="queue-remove-button"
                  onClick={() => onRequestRemove(item)}
                  disabled={disabled}
                >
                  Remove from queue
                </button>
              </div>
            </article>
          )
        })}
      </div>
    </section>
  )
}
