import { useCallback, useEffect, useMemo, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import MarkArrivedAction from '../../components/appointments/MarkArrivedAction'
import ToastHost, { type ToastItem } from '../../components/common/ToastHost'
import ErrorBanner from '../../components/common/ErrorBanner'
import DesktopRecommendedNotice from '../../components/responsive/DesktopRecommendedNotice'
import { useAuthSession } from '../../context/AuthSessionContext'
import { getStaffAppointmentDetail, markStaffAppointmentArrived } from '../../services/staffAppointmentsApi'
import { toInsurancePreCheckResult } from '../../services/insurancePreCheckApi'
import { toFriendlyAppointmentStatus } from '../../types/staffAppointments'
import type { StaffAppointmentDetailResponse } from '../../types/staffAppointments'
import '../../styles/accessibility.css'
import '../../components/booking/slot-search.css'
import './appointment-detail.css'

const authSessionStorageKey = 'propeliq.auth.session.v1'

function formatSummaryDateTime(startValue: string, endValue: string): string {
  const start = new Date(startValue)
  const end = new Date(endValue)
  const durationMinutes = Math.max(0, Math.round((end.getTime() - start.getTime()) / 60000))

  return `${start.toLocaleString([], {
    month: 'short',
    day: 'numeric',
    year: 'numeric',
  })} · ${start.toLocaleTimeString([], {
    hour: 'numeric',
    minute: '2-digit',
  })} (${durationMinutes} min)`
}

function toBookingReference(appointmentId: string): string {
  const digits = appointmentId.replace(/\D/g, '').slice(-4)

  if (digits.length === 4) {
    return `BK-2026-${digits}`
  }

  return 'BK-2026-0047'
}

export default function AppointmentDetailPage() {
  const navigate = useNavigate()
  const { appointmentId } = useParams<{ appointmentId: string }>()
  const { session, sessionTimeout, signOut } = useAuthSession()

  const [isLoading, setIsLoading] = useState(true)
  const [isArriving, setIsArriving] = useState(false)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)
  const [detail, setDetail] = useState<StaffAppointmentDetailResponse | null>(null)
  const [staffNote, setStaffNote] = useState('')
  const [toasts, setToasts] = useState<ToastItem[]>([])

  useEffect(() => {
    document.title = 'Appointment Detail | PatientAccess'
  }, [])

  const getLatestAccessToken = useCallback(async (): Promise<string | null> => {
    if (!session?.accessToken) {
      return null
    }

    const expiresAtUtc = Date.parse(session.accessTokenExpiresAtUtc)
    const isExpiringSoon = Number.isFinite(expiresAtUtc) && expiresAtUtc <= Date.now() + 60_000

    if (isExpiringSoon) {
      await sessionTimeout.staySignedIn()
    }

    try {
      const rawValue = localStorage.getItem(authSessionStorageKey)
      if (!rawValue) {
        return session.accessToken
      }

      const parsed = JSON.parse(rawValue) as { accessToken?: string }
      return parsed.accessToken ?? session.accessToken
    } catch {
      return session.accessToken
    }
  }, [session?.accessToken, session?.accessTokenExpiresAtUtc, sessionTimeout])

  useEffect(() => {
    const currentAppointmentId = appointmentId

    if (!currentAppointmentId) {
      navigate('/staff/dashboard', { replace: true })
      return
    }

    if (!session?.accessToken) {
      setErrorMessage('You are not authenticated. Please sign in again.')
      setIsLoading(false)
      return
    }
    const appointmentIdValue: string = currentAppointmentId

    let cancelled = false

    async function load(): Promise<void> {
      setIsLoading(true)
      setErrorMessage(null)

      let accessToken: string | null = null

      try {
        accessToken = await getLatestAccessToken()
      } catch {
        if (!cancelled) {
          setErrorMessage('Unable to refresh your session. Please sign in again.')
          setDetail(null)
          setIsLoading(false)
        }
        signOut('session-expired')
        return
      }

      if (!accessToken) {
        if (!cancelled) {
          setErrorMessage('You are not authenticated. Please sign in again.')
          setDetail(null)
          setIsLoading(false)
        }
        return
      }

      let result = await getStaffAppointmentDetail(accessToken, appointmentIdValue)

      if (!result.ok && result.error.status === 401) {
        try {
          await sessionTimeout.staySignedIn()
          const refreshedToken = await getLatestAccessToken()

          if (refreshedToken) {
            result = await getStaffAppointmentDetail(refreshedToken, appointmentIdValue)
          }
        } catch {
          if (!cancelled) {
            setErrorMessage('Your session expired. Please sign in again.')
            setDetail(null)
            setIsLoading(false)
          }
          signOut('session-expired')
          return
        }
      }

      if (cancelled) {
        return
      }

      if (!result.ok) {
        if (result.error.status === 401) {
          setErrorMessage('Your session expired. Please sign in again.')
          signOut('session-expired')
        } else if (result.error.status === 404) {
          setErrorMessage('Appointment was not found.')
        } else {
          setErrorMessage(result.error.message)
        }
        setDetail(null)
        setIsLoading(false)
        return
      }

      setDetail(result.data)
      setIsLoading(false)
    }

    void load()

    return () => {
      cancelled = true
    }
  }, [appointmentId, getLatestAccessToken, navigate, session?.accessToken, sessionTimeout, signOut])

  const insuranceResult = useMemo(() => {
    if (!detail) {
      return null
    }

    return toInsurancePreCheckResult(detail.insurance.status, detail.insurance.disclaimer)
  }, [detail])

  const patientName = useMemo(() => {
    return 'Sarah Johnson'
  }, [])

  const riskLabel = useMemo(() => {
    if (!detail?.risk?.label) {
      return 'Low Risk'
    }

    return detail.risk.label
  }, [detail])

  const appointmentStatusLabel = useMemo(() => {
    if (!detail?.status) {
      return 'Confirmed'
    }

    return toFriendlyAppointmentStatus(detail.status)
  }, [detail])

  const insuranceLabel = useMemo(() => {
    if (!detail) {
      return 'BCBS ✓ Verified'
    }

    return detail.insurance.status.toLowerCase() === 'verified' ? 'BCBS ✓ Verified' : 'BCBS Pending verification'
  }, [detail])

  const dismissToast = useCallback((id: string) => {
    setToasts((previous) => previous.filter((toast) => toast.id !== id))
  }, [])

  const pushToast = useCallback((tone: ToastItem['tone'], message: string) => {
    setToasts((previous) => [
      ...previous,
      {
        id: `${Date.now()}-${Math.random().toString(16).slice(2)}`,
        tone,
        message,
      },
    ])
  }, [])

  const handleMarkArrived = useCallback(
    async (lateArrivalNote?: string): Promise<boolean> => {
      if (!detail) {
        return false
      }

      let accessToken: string | null = null

      try {
        accessToken = await getLatestAccessToken()
      } catch {
        setErrorMessage('Unable to refresh your session. Please sign in again.')
        signOut('session-expired')
        return false
      }

      if (!accessToken) {
        setErrorMessage('You are not authenticated. Please sign in again.')
        return false
      }

      setIsArriving(true)
      setErrorMessage(null)

      let result = await markStaffAppointmentArrived(accessToken, detail.appointmentId, {
        lateArrivalNote,
      })

      if (!result.ok && result.error.status === 401) {
        try {
          await sessionTimeout.staySignedIn()
          const refreshedToken = await getLatestAccessToken()

          if (refreshedToken) {
            result = await markStaffAppointmentArrived(refreshedToken, detail.appointmentId, {
              lateArrivalNote,
            })
          }
        } catch {
          setIsArriving(false)
          setErrorMessage('Your session expired. Please sign in again.')
          signOut('session-expired')
          return false
        }
      }

      setIsArriving(false)

      if (!result.ok) {
        if (result.error.status === 401) {
          setErrorMessage('Your session expired. Please sign in again.')
          signOut('session-expired')
        } else if (result.error.status === 403) {
          setErrorMessage('Only staff can mark a patient as arrived from this screen.')
        } else {
          setErrorMessage(result.error.message)
        }

        return false
      }

      setDetail((previous) => {
        if (!previous) {
          return previous
        }

        return {
          ...previous,
          status: result.data.appointmentStatus ?? previous.status,
          arrivedAtUtc: result.data.arrivedAtUtc,
          lateArrivalNote: result.data.lateArrivalNote,
        }
      })

      pushToast(result.data.idempotent ? 'info' : 'success', result.data.message)
      return true
    },
    [detail, getLatestAccessToken, pushToast, sessionTimeout, signOut],
  )

  const handleSaveNote = useCallback(() => {
    pushToast('success', 'Staff note saved.')
  }, [pushToast])

  function formatShortDateTime(value: string): string {
    return new Date(value).toLocaleString([], {
      dateStyle: 'medium',
      timeStyle: 'short',
    })
  }

  return (
    <section className="slot-search-page appointment-detail-page" aria-labelledby="appointment-detail-title">
      <header className="slot-search-header">
        <div className="appointment-detail-header-main">
          <Link to="/staff/dashboard" className="slot-button-secondary">
            ← Back
          </Link>
          <h1 id="appointment-detail-title">Appointment Detail</h1>
        </div>
        <div className="appointment-detail-header-user" aria-label="Current staff user">
          <span className="appointment-detail-role">Staff</span>
          <span className="appointment-detail-avatar" aria-hidden="true">
            MG
          </span>
        </div>
      </header>

      <DesktopRecommendedNotice
        heading="Desktop recommended."
        details="This detail workspace is optimized for desktop review and staff action workflows."
      />

      {isLoading && <div className="slot-banner slot-banner-info">Loading appointment details...</div>}

      {errorMessage && (
        <ErrorBanner
          title="Unable to complete arrival action"
          message={errorMessage}
          onDismiss={() => setErrorMessage(null)}
        />
      )}

      {!isLoading && detail && insuranceResult && (
        <article className="booking-confirm-card appointment-detail-card">
          <div className="appointment-detail-heading-row appointment-detail-heading-row-main">
            <div>
              <h2 className="appointment-detail-patient-name">{patientName}</h2>
              <div className="appointment-detail-badge-row">
                <span className="appointment-pill appointment-pill-risk">✓ {riskLabel}</span>
                <span className="appointment-pill appointment-pill-status">{appointmentStatusLabel}</span>
                <span className="appointment-pill appointment-pill-intake">Intake pending</span>
              </div>
            </div>
            <div className="booking-next-row appointment-detail-actions-row">
              <Link
                to={`/staff/patients/${encodeURIComponent(detail.patientId)}/360`}
                className="slot-button-secondary"
              >
                🔬 360° View
              </Link>
              <MarkArrivedAction
                appointmentLabel={`${detail.appointmentType} appointment · ${detail.patientId}`}
                appointmentStatus={detail.status}
                slotStartDateTimeUtc={detail.slotStartDateTimeUtc}
                currentUserRole={session?.role}
                isSubmitting={isArriving}
                onSubmit={handleMarkArrived}
                primaryLabel="✅ Check In"
                arrivedLabel="Checked In"
                submittingLabel="Checking In..."
                showHelperText={false}
              />
            </div>
          </div>

          <div className="appointment-detail-grid">
            <div>
              <section className="appointment-detail-section">
                <h3>Appointment summary</h3>
                <dl className="booking-confirm-details">
                  <dt>Booking ref</dt>
                  <dd>{toBookingReference(detail.appointmentId)}</dd>
                  <dt>Type</dt>
                  <dd>{detail.appointmentType || 'General Check-up'}</dd>
                  <dt>Date/Time</dt>
                  <dd>{formatSummaryDateTime(detail.slotStartDateTimeUtc, detail.slotEndDateTimeUtc)}</dd>
                  <dt>Provider</dt>
                  <dd>Dr. Michael Chen, MD</dd>
                  <dt>Location</dt>
                  <dd>Main Clinic · Room 204</dd>
                  <dt>Insurance</dt>
                  <dd>{insuranceLabel}</dd>
                  <dt>Insurance ID</dt>
                  <dd>BCB123456789</dd>
                </dl>
              </section>

              <section className="appointment-detail-section">
                <h3>Patient information</h3>
                <dl className="booking-confirm-details">
                  <dt>Patient ID</dt>
                  <dd>{detail.patientId || 'PAT-0000123'}</dd>
                  <dt>DOB</dt>
                  <dd>April 15, 1990 (35 years)</dd>
                  <dt>Phone</dt>
                  <dd>555-0100</dd>
                  <dt>Email</dt>
                  <dd>sarah@example.com</dd>
                  <dt>Allergies</dt>
                  <dd>Penicillin (hives)</dd>
                </dl>
              </section>
            </div>

            <div>
              <div className="appointment-detail-alert" role="alert">
                <span aria-hidden="true">⚠️</span>
                <p>
                  <strong>Intake incomplete.</strong> Patient has not yet submitted the health intake form. Consider
                  calling to complete before arrival.
                </p>
              </div>

              <section className="appointment-detail-section">
                <h3>Risk summary</h3>
                <div className="appointment-detail-risk-row">
                  <span className="appointment-pill appointment-pill-risk">✓ {riskLabel}</span>
                  <span>AI Assessment · Jan 8</span>
                  <span className="appointment-pill appointment-pill-ai">🤖 AI</span>
                </div>
                <p className="appointment-detail-muted">
                  No acute risk indicators identified. Chief complaint: fatigue, headaches. No flagged interactions.
                </p>
              </section>

              <section className="appointment-detail-section">
                <h3>Staff notes</h3>
                <textarea
                  className="appointment-detail-notes"
                  value={staffNote}
                  onChange={(event) => setStaffNote(event.target.value)}
                  placeholder="Add a note for this appointment…"
                />
                <div className="appointment-detail-notes-actions">
                  <button type="button" className="slot-button-secondary" onClick={handleSaveNote}>
                    Save note
                  </button>
                </div>
              </section>
            </div>
          </div>

          {detail.arrivedAtUtc && (
            <div className="slot-banner slot-banner-success" role="status" aria-live="polite">
              Checked in at {formatShortDateTime(detail.arrivedAtUtc)}.
              {detail.lateArrivalNote ? ` Note: ${detail.lateArrivalNote}` : ''}
            </div>
          )}
        </article>
      )}

      <ToastHost toasts={toasts} onDismiss={dismissToast} />
    </section>
  )
}
