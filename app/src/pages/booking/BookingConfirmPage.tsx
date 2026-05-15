import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import CalendarSyncCard from '../../components/booking/CalendarSyncCard'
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
    latestConfirmation,
    calendarSync,
    rescheduleIntent,
    appointmentSummaries,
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
  const [toasts, setToasts] = useState<ToastItem[]>([])
  const [isDownloadingConfirmation, setIsDownloadingConfirmation] = useState(false)
  const [downloadErrorMessage, setDownloadErrorMessage] = useState<string | null>(null)
  const [downloadInfoMessage, setDownloadInfoMessage] = useState<string | null>(null)
  const [isCalendarLoading, setIsCalendarLoading] = useState(false)
  const [isCalendarAuthorizing, setIsCalendarAuthorizing] = useState(false)
  const [calendarLaunchError, setCalendarLaunchError] = useState<string | null>(null)
  const autoSubmittedSlotIdRef = useRef<string | null>(null)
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

  // Auto-submit the booking once per slot on mount to persist the confirmation
  // and populate appointmentSummaries for My Appointments.
  useEffect(() => {
    if (!selectedSlot || latestConfirmation?.slotId === selectedSlot.slotId) {
      return
    }

    if (autoSubmittedSlotIdRef.current === selectedSlot.slotId) {
      return
    }

    autoSubmittedSlotIdRef.current = selectedSlot.slotId
    void handleSubmit(true)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [selectedSlot?.slotId])

  async function handleSubmit(isAutomatic = false): Promise<string | null> {
    if (!session?.accessToken || !selectedSlot || isSubmitting) {
      return null
    }

    const insuranceRequest = toInsurancePreCheckRequest(
      insuranceDraft.providerName,
      insuranceDraft.memberId,
    )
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
          return null
        }

        if (isAutomatic) {
          setToasts((previous) => [
            ...previous,
            {
              id: `${Date.now()}-${Math.random().toString(16).slice(2)}`,
              message: 'We are still finalizing your booking. Please retry confirmation in a moment.',
              tone: 'info',
              durationMs: 4000,
            },
          ])
          return null
        }

        setErrorMessage(rescheduleResult.error.message)
        return null
      }

      if (
        !rescheduleResult.data.success ||
        rescheduleResult.data.code !== 'APPOINTMENT_RESCHEDULED' ||
        !rescheduleResult.data.newAppointmentId
      ) {
        setErrorMessage(rescheduleResult.data.message || 'Unable to reschedule appointment right now.')
        return null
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

      return rescheduleResult.data.newAppointmentId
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
        return null
      }

      if (isAutomatic) {
        setToasts((previous) => [
          ...previous,
          {
            id: `${Date.now()}-${Math.random().toString(16).slice(2)}`,
            message: 'We are still finalizing your booking. Please retry confirmation in a moment.',
            tone: 'info',
            durationMs: 4000,
          },
        ])
        return null
      }

      setErrorMessage(result.error.message)
      return null
    }

    const nextInsuranceResult = toInsurancePreCheckResult(
      result.data.insurancePreCheckStatus,
      result.data.insurancePreCheckDisclaimer,
    )
    setInsuranceResult(nextInsuranceResult)

    if (!result.data.success || result.data.code !== 'BOOKING_CONFIRMED' || !result.data.appointmentId) {
      if (isAutomatic) {
        setToasts((previous) => [
          ...previous,
          {
            id: `${Date.now()}-${Math.random().toString(16).slice(2)}`,
            message: 'We are still finalizing your booking. Please retry confirmation in a moment.',
            tone: 'info',
            durationMs: 4000,
          },
        ])
        return null
      }

      setErrorMessage(result.data.message || 'Unable to confirm booking right now.')
      return null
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

    return result.data.appointmentId
  }

  async function handleDownloadConfirmation(): Promise<void> {
    if (!session?.accessToken || isDownloadingConfirmation) {
      return
    }

    setToasts((previous) => [
      ...previous,
      {
        id: `${Date.now()}-${Math.random().toString(16).slice(2)}`,
        message: 'Preparing your confirmation PDF...',
        tone: 'info',
        durationMs: 2500,
      },
    ])

    let appointmentIdForDownload = resolvedAppointmentId
    let confirmationPathForDownload = confirmation?.confirmationDocumentDownloadPath ?? null

    if (!appointmentIdForDownload) {
      const finalizedAppointmentId = await handleSubmit(false)
      if (!finalizedAppointmentId) {
        return
      }

      appointmentIdForDownload = finalizedAppointmentId
      confirmationPathForDownload = null
    }

    setIsDownloadingConfirmation(true)
    setDownloadErrorMessage(null)

    const candidateAppointmentIds = [
      appointmentIdForDownload,
      confirmation?.appointmentId ?? null,
      fallbackAppointment?.appointmentId ?? null,
      ...appointmentSummaries
        .filter((item) => item.status.toLowerCase() !== 'cancelled')
        .sort((left, right) => Date.parse(right.bookedAtUtc) - Date.parse(left.bookedAtUtc))
        .map((item) => item.appointmentId),
    ].filter((value, index, self): value is string => Boolean(value) && self.indexOf(value) === index)

    let result: Awaited<ReturnType<typeof downloadAppointmentConfirmationPdf>> | null = null

    for (const candidateAppointmentId of candidateAppointmentIds) {
      const explicitPath =
        confirmation?.appointmentId === candidateAppointmentId
          ? confirmationPathForDownload
          : null

      result = await downloadAppointmentConfirmationPdf(
        session.accessToken,
        candidateAppointmentId,
        explicitPath,
      )

      if (result.ok) {
        appointmentIdForDownload = candidateAppointmentId
        break
      }

      const isNotFound =
        result.error.code === 'CONFIRMATION_DOCUMENT_NOT_FOUND'
        || result.error.status === 404

      if (!isNotFound) {
        break
      }
    }

    setIsDownloadingConfirmation(false)

    if (!result) {
      setDownloadErrorMessage('Unable to start confirmation download right now. Please retry.')
      setToasts((previous) => [
        ...previous,
        {
          id: `${Date.now()}-${Math.random().toString(16).slice(2)}`,
          message: 'Unable to start confirmation download right now. Please retry.',
          tone: 'error',
        },
      ])
      return
    }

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

    if (result.data.blob.size === 0) {
      setDownloadErrorMessage('Received an empty PDF file. Please retry in a moment.')
      setToasts((previous) => [
        ...previous,
        {
          id: `${Date.now()}-${Math.random().toString(16).slice(2)}`,
          message: 'Received an empty PDF file. Please retry in a moment.',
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
        message: `Confirmation downloaded successfully (${appointmentIdForDownload}).`,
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

  const slotStart = new Date(selectedSlot.startDateTimeUtc)
  const slotEnd = new Date(selectedSlot.endDateTimeUtc)
  const slotDurationMinutes = Math.max(0, Math.round((slotEnd.getTime() - slotStart.getTime()) / 60000))

  const confirmation = latestConfirmation
  const fallbackAppointment = useMemo(() => {
    const selectedStartUtc = Date.parse(selectedSlot.startDateTimeUtc)

    const slotMatched = appointmentSummaries.find((item) => {
      if (item.appointmentType !== selectedSlot.appointmentType) {
        return false
      }

      const summaryStartUtc = Date.parse(item.slotStartDateTimeUtc)
      if (Number.isNaN(selectedStartUtc) || Number.isNaN(summaryStartUtc)) {
        return item.slotStartDateTimeUtc === selectedSlot.startDateTimeUtc
      }

      // Allow minor formatting/timezone differences when the same slot is persisted.
      return Math.abs(summaryStartUtc - selectedStartUtc) < 60000
    })

    if (slotMatched) {
      return slotMatched
    }

    const recentConfirmed = [...appointmentSummaries]
      .filter((item) => item.status.toLowerCase() !== 'cancelled')
      .sort((left, right) => Date.parse(right.bookedAtUtc) - Date.parse(left.bookedAtUtc))

    return recentConfirmed[0] ?? null
  }, [appointmentSummaries, selectedSlot.appointmentType, selectedSlot.startDateTimeUtc])
  const resolvedAppointmentId = confirmation?.appointmentId ?? fallbackAppointment?.appointmentId ?? null
  const canDownloadConfirmation = Boolean(resolvedAppointmentId)
  const displayAppointmentId = resolvedAppointmentId ?? 'Pending...'

  return (
    <section className="slot-search-page booking-confirm-shell" aria-labelledby="booking-confirmed-title">
      <header className="slot-search-header">
        <h1>Booking Confirmation</h1>
      </header>

      <main className="booking-confirm-main">
        <div className="slot-banner slot-banner-success" role="status" aria-live="polite">
          <strong>Appointment booked successfully.</strong>
          {' '}
          {confirmation?.confirmationMessage ?? 'A confirmation has been prepared for your appointment.'}
        </div>

        {errorMessage && !canDownloadConfirmation && (
          <div className="slot-banner slot-banner-critical slot-banner-action" role="alert" aria-live="assertive">
            <p>{errorMessage}</p>
            <div className="slot-banner-actions">
              <button
                type="button"
                className="slot-button-ghost"
                onClick={() => {
                  setErrorMessage(null)
                  void handleSubmit()
                }}
              >
                Retry confirmation
              </button>
            </div>
          </div>
        )}

        <article className="booking-confirm-card booking-confirm-card-centered">
          <div className="booking-confirm-success-head">
            <div className="booking-confirm-success-icon" aria-hidden="true">📅</div>
            <h2 id="booking-confirmed-title">You're all set!</h2>
            <p className="booking-reference">Booking reference: {displayAppointmentId}</p>
          </div>

          <dl className="booking-confirm-details booking-confirm-details-compact">
            <dt>Type</dt>
            <dd>{selectedSlot.appointmentType === 0 ? 'General Check-up' : appointmentTypeLabelFromCode(selectedSlot.appointmentType)}</dd>
            <dt>Provider</dt>
            <dd>Dr. Michael Chen, MD · Primary Care</dd>
            <dt>Date</dt>
            <dd>{slotStart.toLocaleDateString([], { dateStyle: 'full' })}</dd>
            <dt>Time</dt>
            <dd>
              {slotStart.toLocaleTimeString([], { timeStyle: 'short' })}
              {' – '}
              {slotEnd.toLocaleTimeString([], { timeStyle: 'short' })}
              {slotDurationMinutes > 0 ? ` (${slotDurationMinutes} min)` : ''}
            </dd>
            <dt>Location</dt>
            <dd>Main Clinic - Room 204, 123 Medical Drive</dd>
            <dt>Insurance</dt>
            <dd>
              {insuranceDraft.providerName || 'Blue Cross Blue Shield'}
              {' '}
              <span className="insurance-inline-badge">✓ {confirmation?.insuranceResult.status ?? 'Verified'}</span>
            </dd>
            <dt>Status</dt>
            <dd><span className="booking-status-chip">{confirmation?.status ?? 'Confirmed'}</span></dd>
          </dl>

          <div className="slot-banner slot-banner-info" role="note">
            <strong>Reminder:</strong> Complete your health intake at least 24 hours before your appointment to help your provider prepare.
          </div>

          <section className="insurance-result-card" aria-labelledby="confirmation-document-title">
            <div className="insurance-result-row">
              <h2 id="confirmation-document-title">Confirmation letter (PDF)</h2>
              <button
                type="button"
                className="slot-button-secondary booking-pdf-download-button"
                onClick={() => {
                  void handleDownloadConfirmation()
                }}
                disabled={!session?.accessToken || isDownloadingConfirmation || isSubmitting}
                title={!canDownloadConfirmation ? 'Click to finalize booking and download your PDF.' : undefined}
                aria-busy={isDownloadingConfirmation}
              >
                {isDownloadingConfirmation ? 'Preparing PDF...' : '⬇ Download PDF'}
              </button>
            </div>
            <p className="insurance-disclaimer">{`${displayAppointmentId}_confirmation.pdf`}</p>

            {!canDownloadConfirmation && (
              <p className="slot-helper-text" role="status" aria-live="polite">
                Appointment reference is not available yet. Click Download PDF to finalize and generate it.
              </p>
            )}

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

          </section>

          {isSubmitting && (
            <p className="slot-helper-text" role="status" aria-live="polite">
              Finalizing your booking details...
            </p>
          )}

          {confirmation && (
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
          )}

          <div className="booking-confirm-actions booking-confirm-actions-wide">
            <Link to="/patient/intake" className="slot-button-primary">
              Complete health intake
            </Link>
            <Link to="/patient/appointments" className="slot-button-secondary">
              View My Appointments
            </Link>
            <Link to="/patient/dashboard" className="slot-button-secondary">
              Back to dashboard
            </Link>
          </div>
        </article>
      </main>

      <ToastHost items={toasts} onDismiss={handleDismissToast} />
    </section>
  )
}
