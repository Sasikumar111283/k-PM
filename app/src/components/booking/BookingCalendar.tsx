interface BookingCalendarProps {
  year: number
  month: number // 0-indexed (0 = January)
  availableDays: Set<string> // 'YYYY-MM-DD'
  selectedDate: string | null
  onSelectDate: (date: string) => void
  onMonthChange: (year: number, month: number) => void
}

const DAY_HEADERS = ['Su', 'Mo', 'Tu', 'We', 'Th', 'Fr', 'Sa']

function toIsoDate(year: number, month: number, day: number): string {
  return `${year}-${String(month + 1).padStart(2, '0')}-${String(day).padStart(2, '0')}`
}

function getMonthLabel(year: number, month: number): string {
  return new Date(year, month, 1).toLocaleString([], { month: 'long', year: 'numeric' })
}

export default function BookingCalendar({
  year,
  month,
  availableDays,
  selectedDate,
  onSelectDate,
  onMonthChange,
}: BookingCalendarProps) {
  const today = new Date()
  today.setHours(0, 0, 0, 0)

  const firstDayOfMonth = new Date(year, month, 1)
  const startWeekday = firstDayOfMonth.getDay() // 0=Sun
  const daysInMonth = new Date(year, month + 1, 0).getDate()

  const cells: Array<{ day: number; date: string } | null> = []

  for (let i = 0; i < startWeekday; i++) {
    cells.push(null)
  }

  for (let day = 1; day <= daysInMonth; day++) {
    cells.push({ day, date: toIsoDate(year, month, day) })
  }

  function handlePrev() {
    if (month === 0) {
      onMonthChange(year - 1, 11)
    } else {
      onMonthChange(year, month - 1)
    }
  }

  function handleNext() {
    if (month === 11) {
      onMonthChange(year + 1, 0)
    } else {
      onMonthChange(year, month + 1)
    }
  }

  return (
    <div className="booking-calendar">
      <div className="booking-calendar-header">
        <button
          type="button"
          className="booking-cal-nav-btn"
          onClick={handlePrev}
          aria-label="Previous month"
        >
          ‹
        </button>
        <h2 id="booking-cal-heading" className="booking-calendar-month-label">
          {getMonthLabel(year, month)}
        </h2>
        <button
          type="button"
          className="booking-cal-nav-btn"
          onClick={handleNext}
          aria-label="Next month"
        >
          ›
        </button>
      </div>

      <div className="booking-cal-grid" role="grid" aria-labelledby="booking-cal-heading">
        {DAY_HEADERS.map((h) => (
          <div key={h} className="booking-cal-day-header" aria-hidden="true">
            {h}
          </div>
        ))}

        {cells.map((cell, idx) => {
          if (!cell) {
            return <div key={`empty-${idx}`} aria-hidden="true" />
          }

          const cellDate = new Date(`${cell.date}T00:00:00`)
          const isPast = cellDate < today
          const isAvailable = !isPast && availableDays.has(cell.date)
          const isSelected = cell.date === selectedDate
          const isToday = cell.date === toIsoDate(today.getFullYear(), today.getMonth(), today.getDate())

          const classes = [
            'booking-cal-cell',
            isSelected ? 'booking-cal-cell-selected' : '',
            isAvailable && !isSelected ? 'booking-cal-cell-available' : '',
            !isAvailable && !isSelected ? 'booking-cal-cell-booked' : '',
            isToday && !isSelected ? 'booking-cal-cell-today' : '',
          ]
            .filter(Boolean)
            .join(' ')

          const label = `${cell.date}${isAvailable ? ', available' : ', unavailable'}${isToday ? ', today' : ''}${isSelected ? ', selected' : ''}`

          if (isAvailable || isSelected) {
            return (
              <button
                key={cell.date}
                type="button"
                className={classes}
                onClick={() => onSelectDate(cell.date)}
                aria-label={label}
                aria-pressed={isSelected}
                role="gridcell"
              >
                {cell.day}
              </button>
            )
          }

          return (
            <div
              key={cell.date}
              className={classes}
              role="gridcell"
              aria-label={label}
              aria-disabled="true"
            >
              {cell.day}
            </div>
          )
        })}
      </div>

      <div className="booking-cal-legend" aria-hidden="true">
        <span className="booking-cal-legend-item">
          <span className="booking-cal-legend-swatch booking-cal-swatch-available" />
          Available
        </span>
        <span className="booking-cal-legend-item">
          <span className="booking-cal-legend-swatch booking-cal-swatch-selected" />
          Selected
        </span>
        <span className="booking-cal-legend-item">
          <span className="booking-cal-legend-swatch booking-cal-swatch-booked" />
          Booked
        </span>
      </div>
    </div>
  )
}
