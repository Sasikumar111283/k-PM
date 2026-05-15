import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import CancelAppointmentConfirmModal from '../../components/appointments/CancelAppointmentConfirmModal'
import ErrorBanner from '../../components/common/ErrorBanner'
import ToastHost, { type ToastItem } from '../../components/feedback/ToastHost'
import { useAuthSession } from '../../context/AuthSessionContext'
import { useBookingContext } from '../../context/BookingContext'
import { useNotificationContext } from '../../context/NotificationContext'
import { cancelPatientAppointment, getRescheduleContext } from '../../services/patientAppointmentsApi'
import {
  appointmentTypeLabelFromCode,
  toAppointmentTypeCode,
  type PatientAppointmentItem,
} from '../../types/patientAppointments'
import { getSwapNotificationSummary } from '../../types/swapNotification'
import '../../styles/accessibility.css'
import '../../components/booking/my-appointments.css'

type AppointmentTab = 'upcoming' | 'past' | 'cancelled'

function isPast(slotEndDateTimeUtc: string): boolean {
  return Date.parse(slotEndDateTimeUtc) < Date.now()
}

function toFriendlyStatus(status: string): string {
  const normalized = status.trim().toLowerCase()
  if (normalized === 'cancelled') {
    return 'Cancelled'
  }

  if (normalized === 'arrived') {
    return 'Arrived'
  }

  if (normalized === 'confirmed' || normalized === 'booked') {
    return 'Confirmed'
  }

  return status
}

function formatSlotDate(value: string): string {
  return new Date(value).toLocaleString([], {
    dateStyle: 'medium',
    timeStyle: 'short',
  })
}

function formatDay(value: string): string {
  return new Date(value).toLocaleDateString([], {
    day: '2-digit',
  })
}

function formatMonth(value: string): string {
  return new Date(value).toLocaleDateString([], {
    month: 'short',
  })
}

function formatTime(value: string): string {
  return new Date(value).toLocaleTimeString([], {
    timeStyle: 'short',
  })
}

function buildAppointmentMeta(appointment: PatientAppointmentItem): string {
  const timeLabel = formatTime(appointment.slotStartDateTimeUtc)

  if (appointment.appointmentType === 1) {
    return `${timeLabel} · Dr. Priya Patel · Dermatology · Telehealth`
  }

  return `${timeLabel} · Dr. Michael Chen · Primary Care · In-person`
}

const SWAP_TOAST_STATE_KEY = 'propeliq.notifications.swap.toast-state.v1'

function readSwapToastState(): Set<string> {
  const raw = localStorage.getItem(SWAP_TOAST_STATE_KEY)
  if (!raw) {
    return new Set<string>()
  }

  try {
    const parsed = JSON.parse(raw) as unknown
    if (!Array.isArray(parsed)) {
      return new Set<string>()
    }

    return new Set(
      parsed.filter((item): item is string => typeof item === 'string' && item.trim().length > 0),
    )
  } catch {
    return new Set<string>()
  }
}

function persistSwapToastState(state: Set<string>): void {
  localStorage.setItem(SWAP_TOAST_STATE_KEY, JSON.stringify(Array.from(state)))
}

export default function MyAppointmentsPage() {
  const navigate = useNavigate()
  const { session } = useAuthSession()
  const {
    appointmentSummaries,
    updateAppointmentStatus,
    upsertAppointmentSummary,
    setRescheduleIntent,
    clearRescheduleIntent,
  } = useBookingContext()
  const {
    swapNotifications,
    latestUnreadSwap,
    markSwapAsRead,
    markAllSwapsAsRead,
    refreshSwapNotifications,
  } = useNotificationContext()
  const shownSwapToastIdsRef = useRef<Set<string>>(readSwapToastState())

  const [activeTab, setActiveTab] = useState<AppointmentTab>('upcoming')
  const [toasts, setToasts] = useState<ToastItem[]>([])
  const [errorMessage, setErrorMessage] = useState<string | null>(null)
  const [pendingCancellation, setPendingCancellation] = useState<PatientAppointmentItem | null>(null)
  const [isCancelling, setIsCancelling] = useState(false)
  const [isReschedulingId, setIsReschedulingId] = useState<string | null>(null)

  const handleDismissToast = useCallback((id: string) => {
    setToasts((previous) => previous.filter((item) => item.id !== id))
  }, [])

  const pushToast = useCallback((message: string, tone: ToastItem['tone']) => {
    setToasts((previous) => [
      ...previous,
      {
        id: `${Date.now()}-${Math.random().toString(16).slice(2)}`,
        message,
        tone,
        durationMs: tone === 'error' ? undefined : 4000,
      },
    ])
  }, [])

  useEffect(() => {
    if (!latestUnreadSwap) {
      return
    }

    if (shownSwapToastIdsRef.current.has(latestUnreadSwap.notificationId)) {
      return
    }

    shownSwapToastIdsRef.current.add(latestUnreadSwap.notificationId)
    persistSwapToastState(shownSwapToastIdsRef.current)
    pushToast(getSwapNotificationSummary(latestUnreadSwap), 'success')
  }, [latestUnreadSwap, pushToast])

  useEffect(() => {
    if (!latestUnreadSwap) {
      return
    }

    const existing = appointmentSummaries.find(
      (appointment) => appointment.appointmentId === latestUnreadSwap.appointmentId,
    )

    if (!existing) {
      return
    }

    const isAlreadySynced =
      existing.slotStartDateTimeUtc === latestUnreadSwap.newSlotStartDateTimeUtc &&
      existing.slotEndDateTimeUtc === latestUnreadSwap.newSlotEndDateTimeUtc

    if (isAlreadySynced) {
      return
    }

    const appointmentType = existing.appointmentType === 1 ? 1 : 0

    upsertAppointmentSummary({
      ...existing,
      appointmentType,
      appointmentTypeLabel: appointmentTypeLabelFromCode(appointmentType),
      slotStartDateTimeUtc: latestUnreadSwap.newSlotStartDateTimeUtc,
      slotEndDateTimeUtc: latestUnreadSwap.newSlotEndDateTimeUtc,
      status: 'Confirmed',
    })
  }, [latestUnreadSwap, appointmentSummaries, upsertAppointmentSummary])

  const filteredAppointments = useMemo(() => {
    return appointmentSummaries
      .slice()
      .sort((left, right) => Date.parse(left.slotStartDateTimeUtc) - Date.parse(right.slotStartDateTimeUtc))
      .filter((appointment) => {
        const status = appointment.status.trim().toLowerCase()
        if (activeTab === 'cancelled') {
          return status === 'cancelled'
        }

        if (activeTab === 'past') {
          return status !== 'cancelled' && isPast(appointment.slotEndDateTimeUtc)
        }

        return status !== 'cancelled' && !isPast(appointment.slotEndDateTimeUtc)
      })
  }, [activeTab, appointmentSummaries])

  const latestSwapByAppointmentId = useMemo(() => {
    const map = new Map<string, (typeof swapNotifications)[number]>()

    swapNotifications.forEach((notification) => {
      const existing = map.get(notification.appointmentId)
      if (!existing) {
        map.set(notification.appointmentId, notification)
        return
      }

      if (Date.parse(notification.createdAtUtc) > Date.parse(existing.createdAtUtc)) {
        map.set(notification.appointmentId, notification)
      }
    })

    return map
  }, [swapNotifications])

  async function handleConfirmCancellation(appointment: PatientAppointmentItem): Promise<void> {
    if (!session?.accessToken || isCancelling) {
      return
    }

    setIsCancelling(true)
    setErrorMessage(null)

    const result = await cancelPatientAppointment(session.accessToken, appointment.appointmentId, {
      confirmCancellation: true,
      cancellationReason: 'Patient requested cancellation from My Appointments.',
    })

    setIsCancelling(false)

    if (!result.ok) {
      if (result.error.code === 'APPOINTMENT_ARRIVED_BLOCKED') {
        setErrorMessage(
          'This appointment is already marked as Arrived and cannot be cancelled online. Please contact reception for assistance.',
        )
      } else {
        setErrorMessage(result.error.message)
      }

      return
    }

    const nextStatus = result.data.appointmentStatus ?? 'Cancelled'
    updateAppointmentStatus(result.data.appointmentId, nextStatus)
    setPendingCancellation(null)
    pushToast('Appointment cancelled successfully.', 'success')

    if (activeTab !== 'cancelled') {
      setActiveTab('cancelled')
    }
  }

  async function handleReschedule(appointment: PatientAppointmentItem): Promise<void> {
    if (!session?.accessToken || isReschedulingId) {
      return
    }

    setErrorMessage(null)
    setIsReschedulingId(appointment.appointmentId)

    const result = await getRescheduleContext(session.accessToken, appointment.appointmentId)

    setIsReschedulingId(null)

    if (!result.ok) {
      setErrorMessage(result.error.message)
      return
    }

    clearRescheduleIntent()
    setRescheduleIntent({
      sourceAppointmentId: result.data.appointmentId,
      slotSearchPath: result.data.slotSearchPath || '/patient/appointments/slots',
      appointmentType: toAppointmentTypeCode(result.data.appointmentType),
      currentSlotStartDateTimeUtc: result.data.currentSlotStartDateTimeUtc,
      currentSlotEndDateTimeUtc: result.data.currentSlotEndDateTimeUtc,
      createdAtUtc: new Date().toISOString(),
    })

    pushToast(
      `Reschedule mode ready for ${appointmentTypeLabelFromCode(toAppointmentTypeCode(result.data.appointmentType))}.`,
      'info',
    )

    navigate(result.data.slotSearchPath || '/patient/appointments/slots')
  }

  const hasAppointments = appointmentSummaries.length > 0

  return (
    <section className="my-appointments-page" aria-labelledby="my-appointments-title">
      <header className="my-appointments-header">
        <div>
          <h1 id="my-appointments-title">My Appointments</h1>
          <p>Manage upcoming visits, cancel with confirmation, or start a reschedule flow.</p>
        </div>
        <Link to="/patient/appointments/slots" className="slot-button-primary">
          Book new
        </Link>
      </header>

      {latestUnreadSwap && (
        <div className="my-appointments-swap-banner" role="status" aria-live="polite">
          <p>
            {getSwapNotificationSummary(latestUnreadSwap)} Review your updated appointment details below.
          </p>
          <div className="my-appointments-swap-actions">
            <button
              type="button"
              className="slot-button-secondary"
              onClick={() => {
                markAllSwapsAsRead()
              }}
            >
              Mark all as read
            </button>
            <button
              type="button"
              className="slot-button-ghost"
              onClick={() => {
                void refreshSwapNotifications()
              }}
            >
              Check now
            </button>
          </div>
        </div>
      )}

      {errorMessage && (
        <ErrorBanner
          title="Unable to complete request"
          message={errorMessage}
          onDismiss={() => setErrorMessage(null)}
        />
      )}

      <div className="my-appointments-tabs" role="tablist" aria-label="Filter appointments">
        <button
          type="button"
          role="tab"
          className={activeTab === 'upcoming' ? 'slot-button-primary' : 'slot-button-ghost'}
          aria-selected={activeTab === 'upcoming'}
          onClick={() => setActiveTab('upcoming')}
        >
          Upcoming
        </button>
        <button
          type="button"
          role="tab"
          className={activeTab === 'past' ? 'slot-button-primary' : 'slot-button-ghost'}
          aria-selected={activeTab === 'past'}
          onClick={() => setActiveTab('past')}
        >
          Past
        </button>
        <button
          type="button"
          role="tab"
          className={activeTab === 'cancelled' ? 'slot-button-primary' : 'slot-button-ghost'}
          aria-selected={activeTab === 'cancelled'}
          onClick={() => setActiveTab('cancelled')}
        >
          Cancelled
        </button>
      </div>

      {!hasAppointments && (
        <div className="my-appointments-empty" role="status" aria-live="polite">
          <h2>No appointments yet</h2>
          <p>You have not booked an appointment yet. Start with slot search.</p>
          <Link to="/patient/appointments/slots" className="slot-button-secondary">
            Find slots
          </Link>
        </div>
      )}

      {hasAppointments && filteredAppointments.length === 0 && (
        <div className="my-appointments-empty" role="status" aria-live="polite">
          <h2>No appointments in this view</h2>
          <p>Switch tabs to review other appointment statuses.</p>
        </div>
      )}

      {filteredAppointments.length > 0 && (
        <div className="my-appointments-list" role="list">
          {filteredAppointments.map((appointment) => {
            const status = toFriendlyStatus(appointment.status)
            const isCancelled = status === 'Cancelled'
            const isArrived = status === 'Arrived'
            const swapNotification = latestSwapByAppointmentId.get(appointment.appointmentId)
            const wasUpgraded =
              Boolean(swapNotification) &&
              appointment.slotStartDateTimeUtc === swapNotification?.newSlotStartDateTimeUtc

            return (
              <article key={appointment.appointmentId} className="appt-card" role="listitem">
                <div
                  className="appt-date-block"
                  aria-label={new Date(appointment.slotStartDateTimeUtc).toLocaleDateString([], {
                    month: 'long',
                    day: 'numeric',
                  })}
                >
                  <div className="appt-date-day">{formatDay(appointment.slotStartDateTimeUtc)}</div>
                  <div className="appt-date-month">{formatMonth(appointment.slotStartDateTimeUtc)}</div>
                </div>

                <div className="appt-body">
                  <div className="appt-type">{appointment.appointmentTypeLabel}</div>
                  <div className="appt-meta">{buildAppointmentMeta(appointment)}</div>
                  <div className="appt-meta">
                    Ref:
                    {' '}
                    <span className="mono">{appointment.appointmentId}</span>
                  </div>

                  {swapNotification && (
                    <p className="appt-meta appt-meta-info" role="status" aria-live="polite">
                      Upgraded from{' '}
                      {swapNotification.previousSlotStartDateTimeUtc
                        ? formatSlotDate(swapNotification.previousSlotStartDateTimeUtc)
                        : 'a previous slot'}
                      .
                      {swapNotification.originalSlotReleased ? ' Original slot released.' : ''}
                    </p>
                  )}

                  <div className="appt-actions">
                    {wasUpgraded && <span className="badge badge-upgraded">Upgraded</span>}
                    <span className={`badge badge-status-${status.toLowerCase()}`}>{status}</span>

                    {!isCancelled && !isArrived && (
                      <Link to={`/patient/intake/${appointment.appointmentId}`} className="appt-intake slot-button-primary">
                        Complete Intake
                      </Link>
                    )}

                    <button
                      type="button"
                      className="slot-button-secondary"
                      onClick={() => void handleReschedule(appointment)}
                      disabled={isCancelled || isReschedulingId === appointment.appointmentId}
                    >
                      {isReschedulingId === appointment.appointmentId ? 'Preparing...' : 'Reschedule'}
                    </button>

                    <button
                      type="button"
                      className="slot-button-ghost appt-cancel"
                      onClick={() => setPendingCancellation(appointment)}
                      disabled={isCancelled || isArrived}
                    >
                      Cancel
                    </button>

                    {swapNotification?.readAtUtc === null && (
                      <button
                        type="button"
                        className="slot-button-ghost"
                        onClick={() => {
                          markSwapAsRead(swapNotification.notificationId)
                        }}
                      >
                        Mark update as read
                      </button>
                    )}
                  </div>
                </div>
              </article>
            )
          })}
        </div>
      )}

      <CancelAppointmentConfirmModal
        appointment={pendingCancellation}
        isSubmitting={isCancelling}
        onDismiss={() => setPendingCancellation(null)}
        onConfirm={(appointment) => {
          void handleConfirmCancellation(appointment)
        }}
      />

      <ToastHost items={toasts} onDismiss={handleDismissToast} />
    </section>
  )
}
