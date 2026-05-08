import { useEffect, useId, useMemo, useState } from 'react'
import type { AppointmentTypeCode } from '../../types/slotSearch'
import { appointmentTypeLabel } from '../../types/waitlist'

interface WaitlistEnrollModalProps {
  isOpen: boolean
  initialFromDate: string
  initialToDate: string
  appointmentType: AppointmentTypeCode
  isSubmitting: boolean
  errorMessage: string | null
  onClose: () => void
  onSubmit: (payload: {
    fromDate: string
    toDate: string
    appointmentType: AppointmentTypeCode
  }) => Promise<void>
}

function validateDateRange(fromDate: string, toDate: string): { fromDate?: string; toDate?: string; general?: string } {
  const errors: { fromDate?: string; toDate?: string; general?: string } = {}

  if (!fromDate) {
    errors.fromDate = 'From date is required.'
  }

  if (!toDate) {
    errors.toDate = 'To date is required.'
  }

  if (errors.fromDate || errors.toDate) {
    return errors
  }

  const from = new Date(`${fromDate}T00:00:00Z`)
  const to = new Date(`${toDate}T00:00:00Z`)

  if (Number.isNaN(from.valueOf()) || Number.isNaN(to.valueOf())) {
    errors.general = 'Please enter valid date values.'
    return errors
  }

  if (to < from) {
    errors.toDate = 'To date must be the same as or after from date.'
  }

  const today = new Date()
  today.setUTCHours(0, 0, 0, 0)
  if (from < today) {
    errors.fromDate = 'From date cannot be in the past.'
  }

  const maxDate = new Date(today)
  maxDate.setUTCDate(maxDate.getUTCDate() + 90)
  if (to > maxDate) {
    errors.toDate = 'Date range must be within the next 90 days.'
  }

  return errors
}

export default function WaitlistEnrollModal({
  isOpen,
  initialFromDate,
  initialToDate,
  appointmentType,
  isSubmitting,
  errorMessage,
  onClose,
  onSubmit,
}: WaitlistEnrollModalProps) {
  const dialogTitleId = useId()
  const [fromDate, setFromDate] = useState(initialFromDate)
  const [toDate, setToDate] = useState(initialToDate)
  const [errors, setErrors] = useState<{ fromDate?: string; toDate?: string; general?: string }>({})

  useEffect(() => {
    if (!isOpen) {
      return
    }

    setFromDate(initialFromDate)
    setToDate(initialToDate)
    setErrors({})
  }, [initialFromDate, initialToDate, isOpen])

  const summary = useMemo(() => appointmentTypeLabel(appointmentType), [appointmentType])

  if (!isOpen) {
    return null
  }

  return (
    <div className="waitlist-modal-backdrop" role="presentation">
      <section
        className="waitlist-modal"
        role="dialog"
        aria-modal="true"
        aria-labelledby={dialogTitleId}
      >
        <header className="waitlist-modal-header">
          <div>
            <h2 id={dialogTitleId}>Join waitlist</h2>
            <p>
              We will alert you if a {summary.toLowerCase()} slot opens during your requested window.
            </p>
          </div>
          <button type="button" className="slot-button-ghost" onClick={onClose} disabled={isSubmitting}>
            Close
          </button>
        </header>

        {(errors.general || errorMessage) && (
          <div className="slot-banner slot-banner-critical" role="alert" aria-live="assertive">
            {errors.general || errorMessage}
          </div>
        )}

        <div className="slot-search-form-grid">
          <div className="slot-search-form-group">
            <label htmlFor="waitlist-from-date">From date</label>
            <input
              id="waitlist-from-date"
              type="date"
              value={fromDate}
              className={errors.fromDate ? 'field-invalid' : ''}
              onChange={(event) => setFromDate(event.target.value)}
              disabled={isSubmitting}
            />
            {errors.fromDate && <p className="slot-field-error">{errors.fromDate}</p>}
          </div>

          <div className="slot-search-form-group">
            <label htmlFor="waitlist-to-date">To date</label>
            <input
              id="waitlist-to-date"
              type="date"
              value={toDate}
              className={errors.toDate ? 'field-invalid' : ''}
              onChange={(event) => setToDate(event.target.value)}
              disabled={isSubmitting}
            />
            {errors.toDate && <p className="slot-field-error">{errors.toDate}</p>}
          </div>
        </div>

        <div className="waitlist-modal-note" role="note">
          <strong>How notifications work:</strong> if multiple patients match the same opening, everyone may be notified and booking remains first-come-first-served.
        </div>

        <div className="waitlist-modal-actions">
          <button type="button" className="slot-button-secondary" onClick={onClose} disabled={isSubmitting}>
            Cancel
          </button>
          <button
            type="button"
            className="slot-button-primary"
            disabled={isSubmitting}
            onClick={() => {
              const validation = validateDateRange(fromDate, toDate)
              setErrors(validation)
              if (Object.keys(validation).length > 0) {
                return
              }

              void onSubmit({
                fromDate,
                toDate,
                appointmentType,
              })
            }}
          >
            {isSubmitting ? 'Joining...' : 'Join waitlist'}
          </button>
        </div>
      </section>
    </div>
  )
}