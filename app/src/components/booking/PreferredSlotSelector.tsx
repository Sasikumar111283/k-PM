import type { SlotSearchItem } from '../../types/slotSearch'

interface PreferredSlotSelectorProps {
  selectedSlotId: string | null
  options: SlotSearchItem[]
  onChange: (value: string | null) => void
  disabled?: boolean
}

function formatSlotLabel(slot: SlotSearchItem): string {
  const start = new Date(slot.startDateTimeUtc)
  const end = new Date(slot.endDateTimeUtc)

  return `${start.toLocaleDateString([], { dateStyle: 'medium' })} · ${start.toLocaleTimeString([], {
    timeStyle: 'short',
  })} - ${end.toLocaleTimeString([], { timeStyle: 'short' })}`
}

export default function PreferredSlotSelector({
  selectedSlotId,
  options,
  onChange,
  disabled = false,
}: PreferredSlotSelectorProps) {
  return (
    <div className="slot-search-form-group">
      <label htmlFor="preferred-slot">Preferred alternative slot (optional)</label>
      <select
        id="preferred-slot"
        value={selectedSlotId ?? ''}
        onChange={(event) => {
          const value = event.target.value
          onChange(value ? value : null)
        }}
        disabled={disabled}
      >
        <option value="">No preferred slot selected</option>
        {options.map((slot) => (
          <option key={slot.slotId} value={slot.slotId}>
            {formatSlotLabel(slot)}
          </option>
        ))}
      </select>
      <p className="slot-helper-text">
        This preference is optional and helps us prioritize you if a better slot opens.
      </p>
    </div>
  )
}
