import type { SlotSearchItem } from '../../types/slotSearch'

interface BookingTimeSlotsPanelProps {
  selectedDate: string | null
  slots: SlotSearchItem[]
  selectedSlotId: string | null
  onSelectSlot: (slotId: string) => void
}

function formatTime(utcString: string): string {
  return new Date(utcString).toLocaleTimeString([], { timeStyle: 'short' })
}

function durationMinutes(start: string, end: string): number {
  return Math.round((new Date(end).getTime() - new Date(start).getTime()) / 60000)
}

function appointmentTypeLabel(code: number): string {
  return code === 1 ? 'Telehealth' : 'In-person'
}

function formatDateHeading(dateStr: string): string {
  return new Date(`${dateStr}T00:00:00`).toLocaleDateString([], {
    month: 'short',
    day: 'numeric',
  })
}

export default function BookingTimeSlotsPanel({
  selectedDate,
  slots,
  selectedSlotId,
  onSelectSlot,
}: BookingTimeSlotsPanelProps) {
  if (!selectedDate) {
    return (
      <div className="booking-timeslots-empty">
        <p>Select a date on the calendar to see available times.</p>
      </div>
    )
  }

  const daySlots = slots.filter((slot) => slot.startDateTimeUtc.startsWith(selectedDate))

  if (daySlots.length === 0) {
    return (
      <div className="booking-timeslots-empty">
        <p>No available times for {formatDateHeading(selectedDate)}. Choose another date.</p>
      </div>
    )
  }

  return (
    <div className="booking-timeslots-panel">
      <h3 className="booking-timeslots-heading">
        Available times — {formatDateHeading(selectedDate)}
      </h3>
      <div role="listbox" aria-label="Available appointment times">
        {daySlots.map((slot) => {
          const isSelected = slot.slotId === selectedSlotId
          const duration = durationMinutes(slot.startDateTimeUtc, slot.endDateTimeUtc)
          return (
            <button
              key={slot.slotId}
              type="button"
              role="option"
              aria-selected={isSelected}
              className={`booking-time-slot${isSelected ? ' booking-time-slot-selected' : ''}`}
              onClick={() => onSelectSlot(slot.slotId)}
            >
              <div className="booking-time-slot-info">
                <span className="booking-time-slot-time">{formatTime(slot.startDateTimeUtc)}</span>
                <span className="booking-time-slot-meta">
                  {duration} min · {appointmentTypeLabel(slot.appointmentType)}
                </span>
              </div>
              <span
                className={`booking-time-slot-badge${isSelected ? ' booking-time-slot-badge-selected' : ''}`}
              >
                {isSelected ? 'Selected' : 'Available'}
              </span>
            </button>
          )
        })}
      </div>
    </div>
  )
}
