import { useCallback, useEffect, useMemo, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import AppointmentStatusBadge from '../../components/appointments/AppointmentStatusBadge'
import MarkArrivedAction from '../../components/appointments/MarkArrivedAction'
import ToastHost, { type ToastItem } from '../../components/common/ToastHost'
import ErrorBanner from '../../components/common/ErrorBanner'
import DesktopRecommendedNotice from '../../components/responsive/DesktopRecommendedNotice'
import { useAuthSession } from '../../context/AuthSessionContext'
import { getStaffAppointmentDetail, markStaffAppointmentArrived } from '../../services/staffAppointmentsApi'
import { toInsurancePreCheckResult } from '../../services/insurancePreCheckApi'
import InsurancePreCheckResultBadge from '../../components/booking/InsurancePreCheckResultBadge'
import RiskLevelBadge from '../../components/staff/RiskLevelBadge'
import type { StaffAppointmentDetailResponse } from '../../types/staffAppointments'
import '../../styles/accessibility.css'
import '../../components/booking/slot-search.css'
import './appointment-detail.css'

function formatDateTime(value: string): string {
  return new Date(value).toLocaleString([], {
    dateStyle: 'full',
    timeStyle: 'short',
  })
}

export default function AppointmentDetailPage() {
  const navigate = useNavigate()
  const { appointmentId } = useParams<{ appointmentId: string }>()
  const { session } = useAuthSession()

  const [isLoading, setIsLoading] = useState(true)
  const [isArriving, setIsArriving] = useState(false)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)
  const [detail, setDetail] = useState<StaffAppointmentDetailResponse | null>(null)
  const [toasts, setToasts] = useState<ToastItem[]>([])

  useEffect(() => {
    document.title = 'Appointment Detail | PatientAccess'
  }, [])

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
    const rawAccessToken = session.accessToken
    if (typeof rawAccessToken !== 'string' || rawAccessToken.length === 0) {
      setErrorMessage('You are not authenticated. Please sign in again.')
      setIsLoading(false)
      return
    }
    const accessToken = rawAccessToken
    const appointmentIdValue: string = currentAppointmentId

    let cancelled = false

    async function load(): Promise<void> {
      setIsLoading(true)
      setErrorMessage(null)

      const result = await getStaffAppointmentDetail(accessToken, appointmentIdValue)

      if (cancelled) {
        return
      }

      if (!result.ok) {
        if (result.error.status === 404) {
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
  }, [appointmentId, navigate, session?.accessToken])

  const insuranceResult = useMemo(() => {
    if (!detail) {
      return null
    }

    return toInsurancePreCheckResult(detail.insurance.status, detail.insurance.disclaimer)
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
      if (!session?.accessToken || !detail) {
        return false
      }

      setIsArriving(true)
      setErrorMessage(null)

      const result = await markStaffAppointmentArrived(session.accessToken, detail.appointmentId, {
        lateArrivalNote,
      })

      setIsArriving(false)

      if (!result.ok) {
        if (result.error.status === 403) {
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
    [detail, pushToast, session?.accessToken],
  )

  function formatShortDateTime(value: string): string {
    return new Date(value).toLocaleString([], {
      dateStyle: 'medium',
      timeStyle: 'short',
    })
  }

  return (
    <section className="slot-search-page appointment-detail-page" aria-labelledby="appointment-detail-title">
      <header className="slot-search-header">
        <div>
          <h1 id="appointment-detail-title">Appointment Detail</h1>
          <p>SCR-016 staff detail view with check-in confirmation workflow.</p>
        </div>
        <Link to="/staff/dashboard" className="slot-button-secondary">
          ← Back
        </Link>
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
        <article className="booking-confirm-card">
          <div className="appointment-detail-heading-row">
            <div>
              <h2>Appointment summary</h2>
              <p className="booking-reference">Patient reference {detail.patientId}</p>
            </div>
            <div className="appointment-detail-badge-row">
              <RiskLevelBadge
                level={detail.risk.level}
                label={detail.risk.label}
                icon={detail.risk.icon}
                tone={detail.risk.tone}
              />
              <AppointmentStatusBadge status={detail.status} />
            </div>
          </div>

          <dl className="booking-confirm-details">
            <dt>Appointment ID</dt>
            <dd>{detail.appointmentId}</dd>
            <dt>Patient ID</dt>
            <dd>{detail.patientId}</dd>
            <dt>Slot</dt>
            <dd>{formatDateTime(detail.slotStartDateTimeUtc)}</dd>
            <dt>Slot end</dt>
            <dd>{formatDateTime(detail.slotEndDateTimeUtc)}</dd>
            <dt>Appointment type</dt>
            <dd>{detail.appointmentType}</dd>
            <dt>Status</dt>
            <dd>{detail.status}</dd>
          </dl>

          {detail.arrivedAtUtc && (
            <div className="slot-banner slot-banner-success" role="status" aria-live="polite">
              Checked in at {formatShortDateTime(detail.arrivedAtUtc)}.
              {detail.lateArrivalNote ? ` Note: ${detail.lateArrivalNote}` : ''}
            </div>
          )}

          <InsurancePreCheckResultBadge result={insuranceResult} />

          <div className="booking-next-row appointment-detail-actions-row">
            <MarkArrivedAction
              appointmentLabel={`${detail.appointmentType} appointment · ${detail.patientId}`}
              appointmentStatus={detail.status}
              slotStartDateTimeUtc={detail.slotStartDateTimeUtc}
              currentUserRole={session?.role}
              isSubmitting={isArriving}
              onSubmit={handleMarkArrived}
            />
            <Link
              to={`/documents/upload?patientId=${encodeURIComponent(detail.patientId)}`}
              className="slot-button-primary"
            >
              Upload patient documents
            </Link>
            <Link
              to={`/staff/patients/${encodeURIComponent(detail.patientId)}/360`}
              className="slot-button-secondary"
            >
              Open Patient 360
            </Link>
          </div>
        </article>
      )}

      <ToastHost toasts={toasts} onDismiss={dismissToast} />
    </section>
  )
}
