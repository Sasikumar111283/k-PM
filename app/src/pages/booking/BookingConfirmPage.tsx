import { useCallback, useEffect, useMemo, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import InsurancePreCheckPanel from '../../components/booking/InsurancePreCheckPanel'
import InsurancePreCheckResultBadge from '../../components/booking/InsurancePreCheckResultBadge'
import PreferredSlotSelector from '../../components/booking/PreferredSlotSelector'
import ToastHost, { type ToastItem } from '../../components/feedback/ToastHost'
import { useAuthSession } from '../../context/AuthSessionContext'
import { useBookingContext } from '../../context/BookingContext'
import { confirmBooking } from '../../services/bookingApi'
import { reschedulePatientAppointment } from '../../services/patientAppointmentsApi'
import {
  getInsuranceValidationErrors,
  toInsurancePreCheckRequest,
  toInsurancePreCheckResult,
} from '../../services/insurancePreCheckApi'
import { appointmentTypeLabelFromCode } from '../../types/patientAppointments'
import '../../components/booking/slot-search.css'

function formatSlotDate(value: string): string {
  return new Date(value).toLocaleString([], {
    dateStyle: 'full',
    timeStyle: 'short',
  })
}

export default function BookingConfirmPage() {
  const navigate = useNavigate()
  const { session, profileSnapshot } = useAuthSession()
  const {
    selectedSlot,
    preferredSlotId,
    insuranceDraft,
    insuranceResult,
    latestSlotOptions,
    latestConfirmation,
    rescheduleIntent,
    setPreferredSlotId,
    setInsuranceDraft,
    setInsuranceResult,
    setLatestConflictMessage,
    setLatestConfirmation,
    upsertAppointmentSummary,
    updateAppointmentStatus,
    clearRescheduleIntent,
  } = useBookingContext()

  const [isSubmitting, setIsSubmitting] = useState(false)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)
  const [insuranceErrors, setInsuranceErrors] = useState<{
    providerName?: string
    memberId?: string
  }>({})
  const [toasts, setToasts] = useState<ToastItem[]>([])

  const handleDismissToast = useCallback((id: string) => {
    setToasts((previous) => previous.filter((item) => item.id !== id))
  }, [])

  useEffect(() => {
    document.title = 'Booking Confirmation | PatientAccess'
  }, [])

  useEffect(() => {
    if (!selectedSlot) {
      navigate('/patient/appointments/slots', { replace: true })
    }
  }, [navigate, selectedSlot])

  useEffect(() => {
    if (insuranceDraft.patientName || !profileSnapshot) {
      return
    }

    setInsuranceDraft({
      ...insuranceDraft,
      patientName: `${profileSnapshot.firstName} ${profileSnapshot.lastName}`,
    })
  }, [insuranceDraft, profileSnapshot, setInsuranceDraft])

  const preferredOptions = useMemo(() => {
    if (!selectedSlot) {
      return []
    }

    return latestSlotOptions.filter((slot) => slot.slotId !== selectedSlot.slotId)
  }, [latestSlotOptions, selectedSlot])

  async function handleSubmit(): Promise<void> {
    if (!session?.accessToken || !selectedSlot || isSubmitting) {
      return
    }

    const insuranceRequest = toInsurancePreCheckRequest(
      insuranceDraft.providerName,
      insuranceDraft.memberId,
    )
    const validationErrors = getInsuranceValidationErrors(insuranceRequest)
    if (Object.keys(validationErrors).length > 0) {
      setInsuranceErrors(validationErrors)
      return
    }

    setInsuranceErrors({})

    setIsSubmitting(true)
    setErrorMessage(null)

    const effectiveInsuranceResult =
      insuranceResult ??
      toInsurancePreCheckResult(
        insuranceDraft.providerName || insuranceDraft.memberId ? null : 'Not Provided',
        null,
      )

    const isRescheduleFlow = Boolean(rescheduleIntent)

    if (isRescheduleFlow && rescheduleIntent) {
      const rescheduleResult = await reschedulePatientAppointment(
        session.accessToken,
        rescheduleIntent.sourceAppointmentId,
        {
          newSlotId: selectedSlot.slotId,
          preferredSlotId,
          confirmReschedule: true,
        },
      )

      setIsSubmitting(false)

      if (!rescheduleResult.ok) {
        if (rescheduleResult.error.code === 'SLOT_JUST_TAKEN' || rescheduleResult.error.status === 409) {
          const message = 'Slot just taken. Please choose another slot.'
          setLatestConflictMessage(message)

          navigate('/patient/appointments/slots', {
            state: { conflictMessage: message, forceRefresh: true },
            replace: true,
          })
          return
        }

        setErrorMessage(rescheduleResult.error.message)
        return
      }

      if (
        !rescheduleResult.data.success ||
        rescheduleResult.data.code !== 'APPOINTMENT_RESCHEDULED' ||
        !rescheduleResult.data.newAppointmentId
      ) {
        setErrorMessage(rescheduleResult.data.message || 'Unable to reschedule appointment right now.')
        return
      }

      setLatestConflictMessage(null)
      updateAppointmentStatus(rescheduleResult.data.originalAppointmentId, 'Cancelled')

      upsertAppointmentSummary({
        appointmentId: rescheduleResult.data.newAppointmentId,
        appointmentType: selectedSlot.appointmentType,
        appointmentTypeLabel: appointmentTypeLabelFromCode(selectedSlot.appointmentType),
        slotStartDateTimeUtc: selectedSlot.startDateTimeUtc,
        slotEndDateTimeUtc: selectedSlot.endDateTimeUtc,
        status: rescheduleResult.data.appointmentStatus ?? 'Confirmed',
        bookedAtUtc: new Date().toISOString(),
      })

      setLatestConfirmation({
        appointmentId: rescheduleResult.data.newAppointmentId,
        slotId: selectedSlot.slotId,
        preferredSlotId,
        status: rescheduleResult.data.appointmentStatus ?? 'Confirmed',
        confirmationMessage: rescheduleResult.data.message,
        insuranceSummary: `${insuranceDraft.providerName || 'Not provided'} · ${effectiveInsuranceResult.status}`,
        insuranceResult: effectiveInsuranceResult,
        submittedAtUtc: new Date().toISOString(),
      })

      clearRescheduleIntent()

      setToasts((previous) => [
        ...previous,
        {
          id: `${Date.now()}-${Math.random().toString(16).slice(2)}`,
          message: 'Appointment rescheduled successfully.',
          tone: 'success',
          durationMs: 4000,
        },
      ])

      return
    }

    const result = await confirmBooking(session.accessToken, {
      slotId: selectedSlot.slotId,
      preferredSlotId,
      appointmentType: selectedSlot.appointmentType,
      insurance: insuranceRequest,
    })

    setIsSubmitting(false)

    if (!result.ok) {
      if (result.error.insurancePreCheckStatus || result.error.insurancePreCheckDisclaimer) {
        setInsuranceResult(
          toInsurancePreCheckResult(
            result.error.insurancePreCheckStatus,
            result.error.insurancePreCheckDisclaimer,
          ),
        )
      }

      if (result.error.code === 'SLOT_JUST_TAKEN' || result.error.status === 409) {
        const message = 'Slot just taken. Please choose another slot.'
        setLatestConflictMessage(message)

        navigate('/patient/appointments/slots', {
          state: { conflictMessage: message, forceRefresh: true },
          replace: true,
        })
        return
      }

      setErrorMessage(result.error.message)
      return
    }

    const nextInsuranceResult = toInsurancePreCheckResult(
      result.data.insurancePreCheckStatus,
      result.data.insurancePreCheckDisclaimer,
    )
    setInsuranceResult(nextInsuranceResult)

    if (!result.data.success || result.data.code !== 'BOOKING_CONFIRMED' || !result.data.appointmentId) {
      setErrorMessage(result.data.message || 'Unable to confirm booking right now.')
      return
    }

    setLatestConflictMessage(null)
    clearRescheduleIntent()

    upsertAppointmentSummary({
      appointmentId: result.data.appointmentId,
      appointmentType: selectedSlot.appointmentType,
      appointmentTypeLabel: appointmentTypeLabelFromCode(selectedSlot.appointmentType),
      slotStartDateTimeUtc: selectedSlot.startDateTimeUtc,
      slotEndDateTimeUtc: selectedSlot.endDateTimeUtc,
      status: result.data.appointmentStatus ?? 'Confirmed',
      bookedAtUtc: new Date().toISOString(),
    })

    setLatestConfirmation({
      appointmentId: result.data.appointmentId,
      slotId: result.data.slotId,
      preferredSlotId: result.data.preferredSlotId,
      status: result.data.appointmentStatus ?? 'Confirmed',
      confirmationMessage: result.data.message,
      insuranceSummary: `${insuranceDraft.providerName || 'Not provided'} · ${nextInsuranceResult.status}`,
      insuranceResult: nextInsuranceResult,
      submittedAtUtc: new Date().toISOString(),
    })

    setToasts((previous) => [
      ...previous,
      {
        id: `${Date.now()}-${Math.random().toString(16).slice(2)}`,
        message: 'Booking confirmed successfully.',
        tone: 'success',
        durationMs: 4000,
      },
    ])
  }

  if (!selectedSlot) {
    return null
  }

  const confirmation = latestConfirmation && latestConfirmation.slotId === selectedSlot.slotId
    ? latestConfirmation
    : null

  if (confirmation) {
    return (
      <section className="slot-search-page" aria-labelledby="booking-confirmed-title">
        <div className="slot-banner slot-banner-success" role="status" aria-live="polite">
          <strong>Appointment booked successfully.</strong> {confirmation.confirmationMessage}
        </div>

        <article className="booking-confirm-card">
          <h1 id="booking-confirmed-title">You are all set</h1>
          <p className="booking-reference">Booking reference: {confirmation.appointmentId}</p>

          <dl className="booking-confirm-details">
            <dt>Patient</dt>
            <dd>{insuranceDraft.patientName || 'Patient'}</dd>
            <dt>Appointment</dt>
            <dd>{formatSlotDate(selectedSlot.startDateTimeUtc)}</dd>
            <dt>Status</dt>
            <dd>{confirmation.status}</dd>
            <dt>Insurance</dt>
            <dd>{confirmation.insuranceSummary}</dd>
            <dt>No-show risk</dt>
            <dd>Assessment in progress</dd>
          </dl>

          <InsurancePreCheckResultBadge result={confirmation.insuranceResult} />

          {confirmation.preferredSlotId && (
            <p className="slot-helper-text" role="status" aria-live="polite">
              Preferred slot preference recorded and will be considered if availability changes.
            </p>
          )}
        </article>

        <div className="booking-confirm-actions">
          <Link to="/patient/dashboard" className="slot-button-primary">
            Back to dashboard
          </Link>
          <Link to="/patient/appointments/slots" className="slot-button-secondary">
            Book another appointment
          </Link>
        </div>

        <ToastHost items={toasts} onDismiss={handleDismissToast} />
      </section>
    )
  }

  const displayedInsuranceResult =
    insuranceResult ??
    toInsurancePreCheckResult(
      insuranceDraft.providerName || insuranceDraft.memberId ? null : 'Not Provided',
      null,
    )

  return (
    <section className="slot-search-page" aria-labelledby="booking-confirm-title">
      <header className="slot-search-header">
        <div>
          <h1 id="booking-confirm-title">Review and confirm booking</h1>
          <p>
            {rescheduleIntent
              ? 'Confirm your new slot to complete rescheduling.'
              : 'Step 5 of 5. Confirm your slot and optional preference.'}
          </p>
        </div>
      </header>

      {errorMessage && (
        <div className="slot-banner slot-banner-critical slot-banner-action" role="alert" aria-live="assertive">
          <p>{errorMessage}</p>
          <div className="slot-banner-actions">
            <button type="button" className="slot-button-ghost" onClick={() => setErrorMessage(null)}>
              Dismiss
            </button>
          </div>
        </div>
      )}

      <article className="booking-confirm-card">
        <h2>Selected slot</h2>
        <p className="slot-card-time">{formatSlotDate(selectedSlot.startDateTimeUtc)}</p>
        <p className="slot-card-duration">
          Ends {new Date(selectedSlot.endDateTimeUtc).toLocaleTimeString([], { timeStyle: 'short' })}
        </p>

        <div className="slot-search-form-grid">
          <div className="slot-search-form-group">
            <label htmlFor="booking-patient-name">Patient name</label>
            <input
              id="booking-patient-name"
              type="text"
              value={insuranceDraft.patientName}
              onChange={(event) => {
                setInsuranceDraft({
                  ...insuranceDraft,
                  patientName: event.target.value,
                })
              }}
              disabled={isSubmitting}
            />
          </div>
        </div>

        <InsurancePreCheckPanel
          value={insuranceDraft}
          errors={insuranceErrors}
          disabled={isSubmitting}
          onChange={(next) => {
            setInsuranceDraft(next)
            setInsuranceResult(null)
            if (insuranceErrors.providerName || insuranceErrors.memberId) {
              setInsuranceErrors({})
            }
          }}
        />

        <InsurancePreCheckResultBadge result={displayedInsuranceResult} />

        <PreferredSlotSelector
          selectedSlotId={preferredSlotId}
          options={preferredOptions}
          onChange={setPreferredSlotId}
          disabled={isSubmitting}
        />

        <div className="booking-confirm-actions">
          <button
            type="button"
            className="slot-button-secondary"
            onClick={() => navigate('/patient/appointments/slots')}
            disabled={isSubmitting}
          >
            Back to slots
          </button>
          <button type="button" className="slot-button-primary" onClick={() => void handleSubmit()} disabled={isSubmitting}>
            {isSubmitting ? 'Confirming...' : 'Confirm booking'}
          </button>
        </div>
      </article>

      <ToastHost items={toasts} onDismiss={handleDismissToast} />
    </section>
  )
}
