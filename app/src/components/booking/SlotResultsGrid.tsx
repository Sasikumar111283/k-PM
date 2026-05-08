import type { SlotSearchMeta, SlotSearchResponse } from '../../types/slotSearch'
import WaitlistCallout from './WaitlistCallout'

interface SlotResultsGridProps {
  result: SlotSearchResponse
  isRefreshing: boolean
  selectedSlotId: string | null
  onSelectSlot: (slotId: string) => void
  onJoinWaitlist: () => void
}

function formatDateTime(value: string): string {
  return new Date(value).toLocaleString([], {
    dateStyle: 'medium',
    timeStyle: 'short',
  })
}

function appointmentTypeLabel(code: number): string {
  return code === 1 ? 'Telehealth' : 'In-person'
}

function renderMeta(meta: SlotSearchMeta, isRefreshing: boolean) {
  return (
    <div className="slot-results-meta" aria-live="polite">
      <p>
        {meta.totalSlots} slot{meta.totalSlots === 1 ? '' : 's'} found
        {meta.isFromCache ? ' (cached)' : ''}
      </p>
      {isRefreshing && <span className="slot-refreshing-pill">Refreshing...</span>}
    </div>
  )
}

export default function SlotResultsGrid({
  result,
  isRefreshing,
  selectedSlotId,
  onSelectSlot,
  onJoinWaitlist,
}: SlotResultsGridProps) {
  if (result.meta.isEmpty) {
    return (
      <section className="slot-results-panel">
        {renderMeta(result.meta, isRefreshing)}
        <WaitlistCallout onJoinWaitlist={onJoinWaitlist} />
      </section>
    )
  }

  return (
    <section className="slot-results-panel">
      {renderMeta(result.meta, isRefreshing)}

      <div className="slot-results-grid">
        {result.slots.map((slot) => (
          <article
            key={slot.slotId}
            className={`slot-card ${selectedSlotId === slot.slotId ? 'slot-card-selected' : ''}`}
          >
            <p className="slot-card-time">{formatDateTime(slot.startDateTimeUtc)}</p>
            <p className="slot-card-duration">
              Ends {new Date(slot.endDateTimeUtc).toLocaleTimeString([], { timeStyle: 'short' })}
            </p>
            <span className="slot-card-type">{appointmentTypeLabel(slot.appointmentType)}</span>
            <button
              type="button"
              className="slot-button-ghost"
              onClick={() => {
                onSelectSlot(slot.slotId)
              }}
              aria-pressed={selectedSlotId === slot.slotId}
            >
              {selectedSlotId === slot.slotId ? 'Selected' : 'Select slot'}
            </button>
          </article>
        ))}
      </div>
    </section>
  )
}
