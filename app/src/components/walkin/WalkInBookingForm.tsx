import type { FormEvent, ReactNode } from 'react'
import { Link } from 'react-router-dom'
import InlineFieldError from '../common/InlineFieldError'
import type { WalkInAppointmentTypeCode } from '../../types/walkInBooking'

interface MissingRequirement {
  key: string
  label: string
  targetId: string
}

interface WalkInBookingFormProps {
  appointmentType: WalkInAppointmentTypeCode
  provider: string
  appointmentDate: string
  appointmentTime: string
  staffNotes: string
  insuranceProvider: string
  memberId: string
  isSubmitting: boolean
  missingRequirements: MissingRequirement[]
  onMissingRequirementClick: (targetId: string) => void
  errors: Record<string, string>
  onAppointmentTypeChange: (value: WalkInAppointmentTypeCode) => void
  onProviderChange: (value: string) => void
  onAppointmentDateChange: (value: string) => void
  onAppointmentTimeChange: (value: string) => void
  onStaffNotesChange: (value: string) => void
  onInsuranceProviderChange: (value: string) => void
  onMemberIdChange: (value: string) => void
  onSubmit: () => void
  children?: ReactNode
}

export default function WalkInBookingForm({
  appointmentType,
  provider,
  appointmentDate,
  appointmentTime,
  staffNotes,
  insuranceProvider,
  memberId,
  isSubmitting,
  missingRequirements,
  onMissingRequirementClick,
  errors,
  onAppointmentTypeChange,
  onProviderChange,
  onAppointmentDateChange,
  onAppointmentTimeChange,
  onStaffNotesChange,
  onInsuranceProviderChange,
  onMemberIdChange,
  onSubmit,
  children,
}: WalkInBookingFormProps) {
  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    onSubmit()
  }

  return (
    <form className="walkin-form" onSubmit={handleSubmit} noValidate>
      {children}

      <section className="walkin-card" aria-labelledby="walkin-appointment-heading">
        <h2 id="walkin-appointment-heading">Appointment details</h2>
        <p className="walkin-card-subtitle">Register the provider, date, time, and staff notes for the visit.</p>

        <div className="walkin-grid two-col">
          <div className="walkin-form-group">
            <label htmlFor="walkin-appointment-type">Appointment type *</label>
            <select
              id="walkin-appointment-type"
              value={String(appointmentType)}
              onChange={(event) => onAppointmentTypeChange(Number(event.target.value) as WalkInAppointmentTypeCode)}
              disabled={isSubmitting}
            >
              <option value="0">General Check-up</option>
              <option value="1">Urgent Care</option>
            </select>
          </div>

          <div className="walkin-form-group">
            <label htmlFor="walkin-provider">Provider *</label>
            <select
              id="walkin-provider"
              value={provider}
              onChange={(event) => onProviderChange(event.target.value)}
              aria-invalid={Boolean(errors.provider)}
              aria-describedby={errors.provider ? 'walkin-provider-error' : undefined}
              className={errors.provider ? 'field-invalid' : undefined}
              disabled={isSubmitting}
              required
            >
              <option value="">Select…</option>
              <option>Dr. Michael Chen</option>
              <option>Dr. Priya Patel</option>
            </select>
            {errors.provider && <InlineFieldError id="walkin-provider-error" message={errors.provider} />}
          </div>
        </div>

        <div className="walkin-grid two-col">
          <div className="walkin-form-group">
            <label htmlFor="walkin-appointment-date">Date *</label>
            <input
              id="walkin-appointment-date"
              type="date"
              value={appointmentDate}
              onChange={(event) => onAppointmentDateChange(event.target.value)}
              aria-invalid={Boolean(errors.appointmentDate)}
              aria-describedby={errors.appointmentDate ? 'walkin-appointment-date-error' : undefined}
              className={errors.appointmentDate ? 'field-invalid' : undefined}
              disabled={isSubmitting}
              required
            />
            {errors.appointmentDate && (
              <InlineFieldError id="walkin-appointment-date-error" message={errors.appointmentDate} />
            )}
          </div>

          <div className="walkin-form-group">
            <label htmlFor="walkin-appointment-time">Time slot *</label>
            <select
              id="walkin-appointment-time"
              value={appointmentTime}
              onChange={(event) => onAppointmentTimeChange(event.target.value)}
              aria-invalid={Boolean(errors.appointmentTime)}
              aria-describedby={errors.appointmentTime ? 'walkin-appointment-time-error' : undefined}
              className={errors.appointmentTime ? 'field-invalid' : undefined}
              disabled={isSubmitting}
              required
            >
              <option value="">Select…</option>
              <option>2:30 PM (30 min)</option>
              <option>3:00 PM (30 min)</option>
              <option>3:30 PM (45 min)</option>
            </select>
            {errors.appointmentTime && (
              <InlineFieldError id="walkin-appointment-time-error" message={errors.appointmentTime} />
            )}
          </div>
        </div>

        <div className="walkin-form-group">
          <label htmlFor="walkin-staff-notes">Staff notes</label>
          <textarea
            id="walkin-staff-notes"
            value={staffNotes}
            onChange={(event) => onStaffNotesChange(event.target.value)}
            placeholder="Reason for walk-in, urgency, etc."
            rows={3}
            disabled={isSubmitting}
          />
        </div>
      </section>

      <section className="walkin-card" aria-labelledby="walkin-insurance-heading">
        <h2 id="walkin-insurance-heading">Insurance</h2>
        <p className="walkin-card-subtitle">Capture the primary insurance carrier and member ID if available.</p>

        <div className="walkin-grid two-col">
          <div className="walkin-form-group">
            <label htmlFor="walkin-insurance-provider">Insurance provider</label>
            <select
              id="walkin-insurance-provider"
              value={insuranceProvider}
              onChange={(event) => onInsuranceProviderChange(event.target.value)}
              disabled={isSubmitting}
            >
              <option value="">Select…</option>
              <option>Blue Cross Blue Shield</option>
              <option>Aetna</option>
              <option>Self-pay</option>
            </select>
          </div>

          <div className="walkin-form-group">
            <label htmlFor="walkin-insurance-member-id">Member ID</label>
            <input
              id="walkin-insurance-member-id"
              type="text"
              value={memberId}
              onChange={(event) => onMemberIdChange(event.target.value)}
              disabled={isSubmitting}
            />
          </div>
        </div>
      </section>

      {missingRequirements.length > 0 && (
        <div className="walkin-submit-requirements" role="status" aria-live="polite">
          <p className="walkin-submit-requirements-title">Before confirming, complete:</p>
          <div className="walkin-submit-requirements-list" role="list">
            {missingRequirements.map((requirement) => (
              <button
                key={requirement.key}
                type="button"
                className="walkin-submit-requirement-item"
                onClick={() => onMissingRequirementClick(requirement.targetId)}
              >
                {requirement.label}
              </button>
            ))}
          </div>
        </div>
      )}

      <div className="walkin-form-actions">
        <Link to="/staff/dashboard" className="slot-button-secondary">
          Cancel
        </Link>
        <button type="submit" className="slot-button-primary" disabled={isSubmitting}>
          {isSubmitting ? 'Saving walk-in...' : 'Confirm walk-in'}
        </button>
      </div>
    </form>
  )
}
