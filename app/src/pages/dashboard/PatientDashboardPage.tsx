import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import LoadingSkeleton from '../../components/common/LoadingSkeleton'
import SwapUpgradeNotice from '../../components/notifications/SwapUpgradeNotice'
import { useBookingContext } from '../../context/BookingContext'
import { useNotificationContext } from '../../context/NotificationContext'
import { useMinimumSkeletonDisplay } from '../../hooks/useMinimumSkeletonDisplay'
import { getLatestDraftEntry } from '../../services/sessionDraftStorage'
import '../../styles/accessibility.css'
import './patient-dashboard.css'

function isUpcoming(slotEndDateTimeUtc: string): boolean {
  return Date.parse(slotEndDateTimeUtc) > Date.now()
}

function formatSlotDate(value: string): string {
  return new Date(value).toLocaleString([], {
    dateStyle: 'medium',
    timeStyle: 'short',
  })
}

export default function PatientDashboardPage() {
  const [isDismissed, setIsDismissed] = useState(false)
  const {
    latestUnreadSwap,
    isLoading,
    isRefreshing,
    lastSyncAtUtc,
    errorMessage,
    markSwapAsRead,
  } = useNotificationContext()
  const { appointmentSummaries } = useBookingContext()
  const showLoadingSkeleton = useMinimumSkeletonDisplay(isLoading)

  const latestDraft = useMemo(() => getLatestDraftEntry(), [])
  const showResume = Boolean(latestDraft) && !isDismissed
  const upcomingAppointments = useMemo(
    () =>
      appointmentSummaries
        .filter((appointment) => appointment.status.trim().toLowerCase() !== 'cancelled')
        .filter((appointment) => isUpcoming(appointment.slotEndDateTimeUtc))
        .sort(
          (left, right) =>
            Date.parse(left.slotStartDateTimeUtc) - Date.parse(right.slotStartDateTimeUtc),
        )
        .slice(0, 2),
    [appointmentSummaries],
  )

  return (
    <section className="role-dashboard patient-dashboard-page" aria-labelledby="patient-dashboard-title">
      <header className="patient-dashboard-header">
        <div>
          <h1 id="patient-dashboard-title">Patient Dashboard</h1>
          <p className="patient-dashboard-subtitle">Track appointments and swap updates in real time.</p>
        </div>
        <p className="patient-dashboard-sync" role="status" aria-live="polite">
          {isRefreshing && 'Updating...'}
          {!isRefreshing && lastSyncAtUtc && `Last checked ${formatSlotDate(lastSyncAtUtc)}`}
          {!isRefreshing && !lastSyncAtUtc && 'Realtime updates start automatically.'}
        </p>
      </header>

      {showResume && latestDraft && (
        <div className="draft-resume-banner" role="status" aria-live="polite">
          <p>
            You have unsaved changes from a previous session.
            <Link to={latestDraft.routePath}> Resume task</Link>
          </p>
          <button type="button" onClick={() => setIsDismissed(true)}>
            Dismiss
          </button>
        </div>
      )}

      {latestUnreadSwap && (
        <SwapUpgradeNotice
          notification={latestUnreadSwap}
          onDismiss={(notificationId) => {
            markSwapAsRead(notificationId)
          }}
        />
      )}

      {showLoadingSkeleton && <LoadingSkeleton variant="card-list" count={2} />}

      {!showLoadingSkeleton && errorMessage && (
        <p className="patient-dashboard-status patient-dashboard-status-error" role="status" aria-live="polite">
          {errorMessage}
        </p>
      )}

      {!showLoadingSkeleton && upcomingAppointments.length === 0 && (
        <div className="patient-dashboard-empty" role="status" aria-live="polite">
          <h2>No upcoming appointments</h2>
          <p>Book a visit now and we will notify you if a preferred slot becomes available.</p>
        </div>
      )}

      {!showLoadingSkeleton && upcomingAppointments.length > 0 && (
        <div className="patient-dashboard-grid" role="list">
          {upcomingAppointments.map((appointment) => (
            <article key={appointment.appointmentId} className="patient-dashboard-card" role="listitem">
              <h2>{appointment.appointmentTypeLabel}</h2>
              <p>{formatSlotDate(appointment.slotStartDateTimeUtc)}</p>
              <p className="patient-dashboard-meta">Reference: {appointment.appointmentId}</p>
              <Link
                to={`/patient/intake/${appointment.appointmentId}`}
                className="patient-dashboard-card-link"
              >
                Complete Intake →
              </Link>
            </article>
          ))}
        </div>
      )}

      <div className="patient-dashboard-actions">
        <Link to="/patient/appointments/slots" className="patient-dashboard-link patient-dashboard-link-primary">
          Find appointment slots
        </Link>
        <Link to="/patient/appointments" className="patient-dashboard-link">
          Manage my appointments
        </Link>
        <Link to="/documents/upload" className="patient-dashboard-link">
          Upload clinical documents
        </Link>
        <Link to="/patient/waitlist" className="patient-dashboard-link">
          View waitlist status
        </Link>
      </div>
    </section>
  )
}
