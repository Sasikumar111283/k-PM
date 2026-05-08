import type { SlotSearchFilters } from '../../types/slotSearch'

interface SlotSearchFormErrors {
  fromDate?: string
  toDate?: string
  general?: string
}

interface SlotSearchFormProps {
  filters: SlotSearchFilters
  errors: SlotSearchFormErrors
  isSubmitting: boolean
  onFiltersChange: (next: SlotSearchFilters) => void
  onSubmit: () => void
}

export default function SlotSearchForm({
  filters,
  errors,
  isSubmitting,
  onFiltersChange,
  onSubmit,
}: SlotSearchFormProps) {
  return (
    <form
      className="slot-search-form"
      noValidate
      onSubmit={(event) => {
        event.preventDefault()
        onSubmit()
      }}
    >
      <div className="slot-search-form-group">
        <label htmlFor="slot-appointment-type">Appointment type</label>
        <select
          id="slot-appointment-type"
          value={String(filters.appointmentType)}
          onChange={(event) => {
            onFiltersChange({
              ...filters,
              appointmentType: Number(event.target.value) as SlotSearchFilters['appointmentType'],
            })
          }}
          disabled={isSubmitting}
        >
          <option value="0">In-person</option>
          <option value="1">Telehealth</option>
        </select>
      </div>

      <div className="slot-search-form-grid">
        <div className="slot-search-form-group">
          <label htmlFor="slot-from-date">From date</label>
          <input
            id="slot-from-date"
            type="date"
            value={filters.fromDate}
            onChange={(event) => {
              onFiltersChange({
                ...filters,
                fromDate: event.target.value,
              })
            }}
            className={errors.fromDate ? 'field-invalid' : undefined}
            aria-invalid={Boolean(errors.fromDate)}
            aria-describedby={errors.fromDate ? 'slot-from-date-error' : undefined}
            disabled={isSubmitting}
            required
          />
          {errors.fromDate && (
            <p id="slot-from-date-error" className="slot-field-error" role="alert">
              {errors.fromDate}
            </p>
          )}
        </div>

        <div className="slot-search-form-group">
          <label htmlFor="slot-to-date">To date</label>
          <input
            id="slot-to-date"
            type="date"
            value={filters.toDate}
            onChange={(event) => {
              onFiltersChange({
                ...filters,
                toDate: event.target.value,
              })
            }}
            className={errors.toDate ? 'field-invalid' : undefined}
            aria-invalid={Boolean(errors.toDate)}
            aria-describedby={errors.toDate ? 'slot-to-date-error' : undefined}
            disabled={isSubmitting}
            required
          />
          {errors.toDate && (
            <p id="slot-to-date-error" className="slot-field-error" role="alert">
              {errors.toDate}
            </p>
          )}
        </div>
      </div>

      {errors.general && (
        <p className="slot-inline-warning" role="alert">
          {errors.general}
        </p>
      )}

      <button type="submit" className="slot-button-primary" disabled={isSubmitting}>
        {isSubmitting ? 'Searching...' : 'Search slots'}
      </button>
    </form>
  )
}
