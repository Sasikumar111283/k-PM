import type { FormEvent, ReactNode } from 'react'
import InlineFieldError from '../common/InlineFieldError'
import type { WalkInAppointmentTypeCode } from '../../types/walkInBooking'

interface WalkInBookingFormProps {
  fullName: string
  phoneNumber: string
  appointmentType: WalkInAppointmentTypeCode
  queueOnly: boolean
  noSlotMessageVisible: boolean
  isSubmitting: boolean
  errors: Record<string, string>
  onFullNameChange: (value: string) => void
  onPhoneNumberChange: (value: string) => void
  onAppointmentTypeChange: (value: WalkInAppointmentTypeCode) => void
  onQueueOnlyChange: (value: boolean) => void
  onSubmit: () => void
  children?: ReactNode
}

export default function WalkInBookingForm({
  fullName,
  phoneNumber,
  appointmentType,
  queueOnly,
  noSlotMessageVisible,
  isSubmitting,
  errors,
  onFullNameChange,
  onPhoneNumberChange,
  onAppointmentTypeChange,
  onQueueOnlyChange,
  onSubmit,
  children,
}: WalkInBookingFormProps) {
  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    onSubmit()
  }

  return (
    <form className="walkin-form" onSubmit={handleSubmit} noValidate>
      <section className="walkin-card" aria-labelledby="walkin-demographics-heading">
        <h2 id="walkin-demographics-heading">Walk-in demographics</h2>
        <p className="walkin-card-subtitle">Minimum required fields are patient name and phone number.</p>

        <div className="walkin-grid two-col">
          <div className="walkin-form-group">
            <label htmlFor="walkin-full-name">Patient full name *</label>
            <input
              id="walkin-full-name"
              type="text"
              value={fullName}
              onChange={(event) => onFullNameChange(event.target.value)}
              aria-invalid={Boolean(errors.fullName)}
              aria-describedby={errors.fullName ? 'walkin-full-name-error' : undefined}
              className={errors.fullName ? 'field-invalid' : undefined}
              disabled={isSubmitting}
              required
            />
            {errors.fullName && <InlineFieldError id="walkin-full-name-error" message={errors.fullName} />}
          </div>

          <div className="walkin-form-group">
            <label htmlFor="walkin-phone-number">Phone number *</label>
            <input
              id="walkin-phone-number"
              type="tel"
              value={phoneNumber}
              onChange={(event) => onPhoneNumberChange(event.target.value)}
              aria-invalid={Boolean(errors.phoneNumber)}
              aria-describedby={errors.phoneNumber ? 'walkin-phone-number-error' : undefined}
              className={errors.phoneNumber ? 'field-invalid' : undefined}
              disabled={isSubmitting}
              required
            />
            {errors.phoneNumber && (
              <InlineFieldError id="walkin-phone-number-error" message={errors.phoneNumber} />
            )}
          </div>
        </div>
      </section>

      {children}

      <section className="walkin-card" aria-labelledby="walkin-appointment-heading">
        <h2 id="walkin-appointment-heading">Appointment handling</h2>

        <div className="walkin-grid two-col">
          <div className="walkin-form-group">
            <label htmlFor="walkin-appointment-type">Appointment type *</label>
            <select
              id="walkin-appointment-type"
              value={String(appointmentType)}
              onChange={(event) => onAppointmentTypeChange(Number(event.target.value) as WalkInAppointmentTypeCode)}
              disabled={isSubmitting}
            >
              <option value="0">In-person</option>
              <option value="1">Telehealth</option>
            </select>
          </div>
        </div>

        <label className="walkin-queue-toggle" htmlFor="walkin-queue-only">
          <input
            id="walkin-queue-only"
            type="checkbox"
            checked={queueOnly}
            onChange={(event) => onQueueOnlyChange(event.target.checked)}
            disabled={isSubmitting}
          />
          Queue-only mode (no same-day slot available)
        </label>

        {noSlotMessageVisible && (
          <p className="walkin-helper" role="status" aria-live="polite">
            No-slot mode enabled. Patient will be added to the same-day queue without a slot assignment.
          </p>
        )}
      </section>

      <div className="walkin-form-actions">
        <button type="submit" className="slot-button-primary" disabled={isSubmitting}>
          {isSubmitting ? 'Creating walk-in booking...' : 'Confirm walk-in booking'}
        </button>
      </div>
    </form>
  )
}
