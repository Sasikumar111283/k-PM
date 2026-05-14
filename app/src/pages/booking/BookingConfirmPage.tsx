import { useCallback, useEffect, useMemo, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import CalendarSyncCard from '../../components/booking/CalendarSyncCard'
import ConfirmationDownloadButton from '../../components/booking/ConfirmationDownloadButton'
import InsurancePreCheckPanel from '../../components/booking/InsurancePreCheckPanel'
import InsurancePreCheckResultBadge from '../../components/booking/InsurancePreCheckResultBadge'
import PreferredSlotSelector from '../../components/booking/PreferredSlotSelector'
import ErrorBanner from '../../components/common/ErrorBanner'
import ToastHost, { type ToastItem } from '../../components/feedback/ToastHost'
import { useAuthSession } from '../../context/AuthSessionContext'
import { useBookingContext } from '../../context/BookingContext'
import { useFileDownload } from '../../hooks/useFileDownload'
import { usePopupAuth } from '../../hooks/usePopupAuth'
import { downloadAppointmentConfirmationPdf } from '../../services/appointmentDocumentsApi'
import { getCalendarConnections, startCalendarAuthorization } from '../../services/calendarSyncApi'
import { confirmBooking } from '../../services/bookingApi'
import { reschedulePatientAppointment } from '../../services/patientAppointmentsApi'
import {
  getInsuranceValidationErrors,
  toInsurancePreCheckRequest,
  toInsurancePreCheckResult,
} from '../../services/insurancePreCheckApi'
import type { CalendarAuthorizationCallbackState, CalendarProvider } from '../../types/calendarSync'
import { appointmentTypeLabelFromCode } from '../../types/patientAppointments'
import '../../styles/accessibility.css'
import '../../components/booking/slot-search.css'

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
    calendarSync,
    rescheduleIntent,
    setPreferredSlotId,
    setInsuranceDraft,
    setInsuranceResult,
    setLatestConflictMessage,
    setLatestConfirmation,
    patchCalendarSync,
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
  const [isDownloadingConfirmation, setIsDownloadingConfirmation] = useState(false)
  const [downloadErrorMessage, setDownloadErrorMessage] = useState<string | null>(null)
  const [downloadInfoMessage, setDownloadInfoMessage] = useState<string | null>(null)
  const [isCalendarLoading, setIsCalendarLoading] = useState(false)
  const [isCalendarAuthorizing, setIsCalendarAuthorizing] = useState(false)
  const [calendarLaunchError, setCalendarLaunchError] = useState<string | null>(null)
  const triggerFileDownload = useFileDownload()
  const popupAuth = usePopupAuth()

  const calendarCallbackPath = '/patient/appointments/confirm/calendar-callback'
  const calendarCallbackUrl = `${window.location.origin}${calendarCallbackPath}`

  const handleDismissToast = useCallback((id: string) => {
    setToasts((previous) => previous.filter((item) => item.id !== id))
  }, [])

  useEffect(() => {
    document.title = 'Booking Confirmation | PatientAccess'
  }, [])

  useEffect(() => {
    setDownloadErrorMessage(null)
    setDownloadInfoMessage(null)
    setIsDownloadingConfirmation(false)
  }, [latestConfirmation?.appointmentId])

  const refreshCalendarConnections = useCallback(async () => {
    if (!session?.accessToken) {
      return
    }

    setIsCalendarLoading(true)
    const result = await getCalendarConnections(session.accessToken)
    setIsCalendarLoading(false)

    if (!result.ok) {
      setCalendarLaunchError('Unable to load calendar connection status right now. You can still continue.')
      return
    }

    patchCalendarSync({
      connections: result.data,
      lastUpdatedAtUtc: new Date().toISOString(),
    })
  }, [patchCalendarSync, session?.accessToken])

  useEffect(() => {
    if (!latestConfirmation?.appointmentId || !session?.accessToken) {
      return
    }

    void refreshCalendarConnections()
  }, [latestConfirmation?.appointmentId, refreshCalendarConnections, session?.accessToken])

  useEffect(() => {
    const callbackState: CalendarAuthorizationCallbackState = calendarSync.callbackState
    if (!callbackState.code) {
      return
    }

    if (callbackState.code === 'CALENDAR_AUTHORIZED') {
      setToasts((previous) => [
        ...previous,
        {
          id: `${Date.now()}-${Math.random().toString(16).slice(2)}`,
          message: callbackState.provider
            ? `${callbackState.provider} connected successfully.`
            : 'Calendar connected successfully.',
          tone: 'success',
          durationMs: 4000,
        },
      ])
      void refreshCalendarConnections()
      return
    }

    setToasts((previous) => [
      ...previous,
      {
        id: `${Date.now()}-${Math.random().toString(16).slice(2)}`,
        message: callbackState.message ?? 'Calendar authorization was not completed. You can retry anytime.',
        tone: 'info',
        durationMs: 4000,
      },
    ])
  }, [calendarSync.callbackState, refreshCalendarConnections])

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
        confirmationDocumentDownloadPath: null,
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
      confirmationDocumentDownloadPath: result.data.confirmationDocumentDownloadPath,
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

  async function handleDownloadConfirmation(): Promise<void> {
    if (!session?.accessToken || !confirmation || isDownloadingConfirmation) {
      return
    }

    setIsDownloadingConfirmation(true)
    setDownloadErrorMessage(null)

    const result = await downloadAppointmentConfirmationPdf(
      session.accessToken,
      confirmation.appointmentId,
      confirmation.confirmationDocumentDownloadPath,
    )

    setIsDownloadingConfirmation(false)

    if (!result.ok) {
      if (
        result.error.code === 'CONFIRMATION_DOCUMENT_NOT_FOUND'
        || result.error.status === 404
      ) {
        setDownloadInfoMessage(result.error.message)
        setToasts((previous) => [
          ...previous,
          {
            id: `${Date.now()}-${Math.random().toString(16).slice(2)}`,
            message: 'Confirmation is still being prepared. Please retry in a moment.',
            tone: 'info',
            durationMs: 4000,
          },
        ])
        return
      }

      setDownloadErrorMessage(result.error.message)
      setToasts((previous) => [
        ...previous,
        {
          id: `${Date.now()}-${Math.random().toString(16).slice(2)}`,
          message: result.error.message,
          tone: 'error',
        },
      ])
      return
    }

    setDownloadInfoMessage(null)
    triggerFileDownload({
      blob: result.data.blob,
      fileName: result.data.fileName,
    })

    setToasts((previous) => [
      ...previous,
      {
        id: `${Date.now()}-${Math.random().toString(16).slice(2)}`,
        message: 'Confirmation downloaded successfully.',
        tone: 'success',
        durationMs: 4000,
      },
    ])
  }

  function parseProviderFromCallback(url: URL): CalendarProvider | null {
    const provider = url.searchParams.get('provider')
    if (!provider) {
      return null
    }

    const normalized = provider.toLowerCase()
    if (normalized === 'google') {
      return 'Google'
    }

    if (normalized === 'microsoft' || normalized === 'outlook') {
      return 'Microsoft'
    }

    return null
  }

  async function handleCalendarConnect(provider: CalendarProvider): Promise<void> {
    if (!session?.accessToken || !confirmation || isCalendarAuthorizing) {
      return
    }

    setIsCalendarAuthorizing(true)
    setCalendarLaunchError(null)

    patchCalendarSync({
      selectedProvider: provider,
    })

    const startResult = await startCalendarAuthorization(
      session.accessToken,
      provider,
      calendarCallbackUrl,
    )

    if (!startResult.ok || !startResult.data.authorizationUrl) {
      setIsCalendarAuthorizing(false)
      setCalendarLaunchError(startResult.ok
        ? 'Unable to launch calendar authorization. Please retry.'
        : startResult.error.message)
      return
    }

    const popupResult = await popupAuth({
      authorizationUrl: startResult.data.authorizationUrl,
      callbackPath: calendarCallbackPath,
    })

    if (popupResult.status === 'blocked') {
      window.location.assign(startResult.data.authorizationUrl)
      return
    }

    if (popupResult.status === 'dismissed' || popupResult.status === 'timed-out') {
      setIsCalendarAuthorizing(false)
      setToasts((previous) => [
        ...previous,
        {
          id: `${Date.now()}-${Math.random().toString(16).slice(2)}`,
          message: 'Calendar authorization was dismissed. Booking remains confirmed.',
          tone: 'info',
          durationMs: 4000,
        },
      ])
      return
    }

    if (popupResult.callbackUrl) {
      const callbackUrl = new URL(popupResult.callbackUrl)
      patchCalendarSync({
        selectedProvider: parseProviderFromCallback(callbackUrl) ?? provider,
        callbackState: {
          provider: parseProviderFromCallback(callbackUrl),
          code: callbackUrl.searchParams.get('code'),
          message: callbackUrl.searchParams.get('message'),
        },
        lastUpdatedAtUtc: new Date().toISOString(),
      })
      await refreshCalendarConnections()
    }

    setIsCalendarAuthorizing(false)
  }

  if (!selectedSlot) {
    return null
  }

  const confirmation = latestConfirmation && latestConfirmation.slotId === selectedSlot.slotId
    ? latestConfirmation
    : null

  if (confirmation) {
    return (
      <section className="slot-search-page booking-confirm-shell" aria-labelledby="booking-confirmed-title">
        <header className="slot-search-header">
          <h1>Booking Confirmation</h1>
        </header>

        <main className="booking-confirm-main">
          <div className="slot-banner slot-banner-success" role="status" aria-live="polite">
            <strong>Appointment booked successfully.</strong> {confirmation.confirmationMessage}
          </div>

          <article className="booking-confirm-card booking-confirm-card-centered">
            <div className="booking-confirm-success-head">
              <div className="booking-confirm-success-icon" aria-hidden="true">📅</div>
              <h2 id="booking-confirmed-title">You're all set!</h2>
              <p className="booking-reference">Booking reference: {confirmation.appointmentId}</p>
            </div>

            <dl className="booking-confirm-details booking-confirm-details-compact">
              <dt>Type</dt>
              <dd>{appointmentTypeLabelFromCode(selectedSlot.appointmentType)}</dd>
              <dt>Date</dt>
              <dd>{new Date(selectedSlot.startDateTimeUtc).toLocaleDateString([], { dateStyle: 'full' })}</dd>
              <dt>Time</dt>
              <dd>
                {new Date(selectedSlot.startDateTimeUtc).toLocaleTimeString([], { timeStyle: 'short' })}
                {' – '}
                {new Date(selectedSlot.endDateTimeUtc).toLocaleTimeString([], { timeStyle: 'short' })}
              </dd>
              <dt>Patient</dt>
              <dd>{insuranceDraft.patientName || 'Patient'}</dd>
              <dt>Insurance</dt>
              <dd>{confirmation.insuranceSummary}</dd>
              <dt>Status</dt>
              <dd>{confirmation.status}</dd>
            </dl>

            <InsurancePreCheckResultBadge result={confirmation.insuranceResult} />

            {confirmation.preferredSlotId && (
              <p className="slot-helper-text" role="status" aria-live="polite">
                Preferred slot preference recorded and will be considered if availability changes.
              </p>
            )}

            <div className="slot-banner slot-banner-info" role="note">
              <strong>Reminder:</strong> Complete your health intake before your appointment so your provider can prepare.
            </div>
          </article>

          <section className="insurance-result-card" aria-labelledby="confirmation-document-title">
            <div className="insurance-result-row">
              <h2 id="confirmation-document-title">Confirmation letter (PDF)</h2>
            </div>
            <p className="insurance-disclaimer">Download is available independently of email delivery retries.</p>

            {downloadInfoMessage && (
              <div className="slot-banner slot-banner-info" role="status" aria-live="polite">
                {downloadInfoMessage}
              </div>
            )}

            {downloadErrorMessage && (
              <ErrorBanner
                title="Unable to download confirmation"
                message={downloadErrorMessage}
                onDismiss={() => setDownloadErrorMessage(null)}
              />
            )}

            <ConfirmationDownloadButton
              isLoading={isDownloadingConfirmation}
              isRetrying={Boolean(downloadErrorMessage || downloadInfoMessage)}
              onClick={() => {
                void handleDownloadConfirmation()
              }}
            />
          </section>

          <CalendarSyncCard
            connections={calendarSync.connections}
            isLoading={isCalendarLoading}
            isAuthorizing={isCalendarAuthorizing}
            launchError={calendarLaunchError}
            callbackState={calendarSync.callbackState}
            onConnect={(provider) => {
              void handleCalendarConnect(provider)
            }}
            onDismissLaunchError={() => setCalendarLaunchError(null)}
          />

          <div className="booking-confirm-actions booking-confirm-actions-wide">
            <Link to="/patient/intake" className="slot-button-primary">
              Complete health intake
            </Link>
            <Link to="/patient/dashboard" className="slot-button-secondary">
              Back to dashboard
            </Link>
          </div>
        </main>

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
    <section className="slot-search-page booking-confirm-shell" aria-labelledby="booking-confirm-title">
      <header className="slot-search-header">
        <h1 id="booking-confirm-title">Booking Confirmation</h1>
      </header>

      <main className="booking-confirm-main">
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

        <article className="booking-confirm-card booking-confirm-card-centered">
          <div className="booking-confirm-success-head">
            <div className="booking-confirm-success-icon" aria-hidden="true">📅</div>
            <h2>
              {rescheduleIntent ? 'Confirm your new appointment' : 'Review your appointment'}
            </h2>
            <p className="booking-reference">Final step before confirmation</p>
          </div>

          <dl className="booking-confirm-details booking-confirm-details-compact">
            <dt>Type</dt>
            <dd>{appointmentTypeLabelFromCode(selectedSlot.appointmentType)}</dd>
            <dt>Date</dt>
            <dd>{new Date(selectedSlot.startDateTimeUtc).toLocaleDateString([], { dateStyle: 'full' })}</dd>
            <dt>Time</dt>
            <dd>
              {new Date(selectedSlot.startDateTimeUtc).toLocaleTimeString([], { timeStyle: 'short' })}
              {' – '}
              {new Date(selectedSlot.endDateTimeUtc).toLocaleTimeString([], { timeStyle: 'short' })}
            </dd>
          </dl>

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

          <div className="booking-confirm-actions booking-confirm-actions-wide">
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
      </main>

      <ToastHost items={toasts} onDismiss={handleDismissToast} />
    </section>
  )
}
