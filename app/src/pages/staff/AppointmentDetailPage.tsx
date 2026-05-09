import { useEffect, useMemo, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { useAuthSession } from '../../context/AuthSessionContext'
import {
  getStaffAppointmentDetail,
  toInsurancePreCheckResult,
} from '../../services/insurancePreCheckApi'
import InsurancePreCheckResultBadge from '../../components/booking/InsurancePreCheckResultBadge'
import '../../components/booking/slot-search.css'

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
  const [errorMessage, setErrorMessage] = useState<string | null>(null)
  const [detail, setDetail] = useState<
    | {
        appointmentId: string
        patientId: string
        slotId: string
        slotStartDateTimeUtc: string
        slotEndDateTimeUtc: string
        appointmentType: string
        status: string
        insurance: {
          status: string
          disclaimer: string
          isSoftCheckOnly: boolean
        }
      }
    | null
  >(null)

  useEffect(() => {
    document.title = 'Appointment Detail | PatientAccess'
  }, [])

  useEffect(() => {
    if (!appointmentId) {
      navigate('/staff/dashboard', { replace: true })
      return
    }

    if (!session?.accessToken) {
      setErrorMessage('You are not authenticated. Please sign in again.')
      setIsLoading(false)
      return
    }

    let cancelled = false

    async function load(): Promise<void> {
      setIsLoading(true)
      setErrorMessage(null)

      const result = await getStaffAppointmentDetail(session.accessToken, appointmentId)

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

  return (
    <section className="slot-search-page appointment-detail-page" aria-labelledby="appointment-detail-title">
      <header className="slot-search-header">
        <div>
          <h1 id="appointment-detail-title">Appointment detail</h1>
          <p>SCR-016 staff view with insurance soft pre-check visibility.</p>
        </div>
        <Link to="/staff/dashboard" className="slot-button-secondary">
          Back to dashboard
        </Link>
      </header>

      {isLoading && <div className="slot-banner slot-banner-info">Loading appointment details...</div>}

      {errorMessage && (
        <div className="slot-banner slot-banner-critical slot-banner-action" role="alert" aria-live="assertive">
          <p>{errorMessage}</p>
          <div className="slot-banner-actions">
            <button
              type="button"
              className="slot-button-ghost"
              onClick={() => {
                navigate('/staff/dashboard')
              }}
            >
              Return to dashboard
            </button>
          </div>
        </div>
      )}

      {!isLoading && detail && insuranceResult && (
        <article className="booking-confirm-card">
          <h2>Staff appointment snapshot</h2>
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

          <InsurancePreCheckResultBadge result={insuranceResult} />

          <div className="booking-next-row">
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
    </section>
  )
}
