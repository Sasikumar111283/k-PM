import { useRef } from 'react'
import FocusScope from '../accessibility/FocusScope'
import type { PatientAppointmentItem } from '../../types/patientAppointments'

interface CancelAppointmentConfirmModalProps {
  appointment: PatientAppointmentItem | null
  isSubmitting: boolean
  onConfirm: (appointment: PatientAppointmentItem) => void
  onDismiss: () => void
}

function formatSlotSummary(appointment: PatientAppointmentItem): string {
  const startsAt = new Date(appointment.slotStartDateTimeUtc)

  return startsAt.toLocaleString([], {
    dateStyle: 'medium',
    timeStyle: 'short',
  })
}

export default function CancelAppointmentConfirmModal({
  appointment,
  isSubmitting,
  onConfirm,
  onDismiss,
}: CancelAppointmentConfirmModalProps) {
  const cancelButtonRef = useRef<HTMLButtonElement>(null)

  if (!appointment) {
    return null
  }

  return (
    <div className="waitlist-modal-backdrop" role="presentation" onClick={onDismiss}>
      <FocusScope
        initialFocus={cancelButtonRef}
        onEscape={onDismiss}
      >
        <div
          className="waitlist-modal waitlist-modal-compact modal-focus-trap"
          role="dialog"
          aria-modal="true"
          aria-labelledby="cancel-appointment-modal-title"
          onClick={(e) => e.stopPropagation()}
        >
          <div className="waitlist-modal-header">
            <div>
              <h2 id="cancel-appointment-modal-title">Cancel appointment?</h2>
              <p>
                <strong>{appointment.appointmentTypeLabel}</strong> · {formatSlotSummary(appointment)}
              </p>
            </div>
            <button
              type="button"
              className="slot-button-ghost"
              onClick={onDismiss}
              disabled={isSubmitting}
              aria-label="Close cancellation confirmation"
            >
              Close
            </button>
          </div>

          <p className="waitlist-modal-note">
            This action cannot be undone. If you still need care, you can reschedule to a new slot after cancelling.
          </p>

          <div className="waitlist-modal-actions">
            <button
              ref={cancelButtonRef}
              type="button"
              className="slot-button-secondary"
              onClick={onDismiss}
              disabled={isSubmitting}
            >
              Keep appointment
            </button>
            <button
              type="button"
              className="slot-button-primary waitlist-danger-button"
              onClick={() => onConfirm(appointment)}
              disabled={isSubmitting}
            >
              {isSubmitting ? 'Cancelling...' : 'Yes, cancel'}
            </button>
          </div>
        </div>
      </FocusScope>
    </div>
  )
}
