/**
 * Staff Dashboard Page (SCR-013)
 * Displays appointments with embedded risk indicators and auto-refresh coordination
 * Supports filtering by risk level and handles transient refresh failures gracefully
 */

import { useEffect, useMemo, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useAuthSession } from '../../context/AuthSessionContext'
import { useStaffQueue } from '../../context/StaffQueueContext'
import { StaffDashboardProvider, useStaffDashboard } from '../../context/StaffDashboardContext'
import RiskLevelBadge from '../../components/staff/RiskLevelBadge'
import ErrorBanner from '../../components/common/ErrorBanner'
import LoadingSkeleton from '../../components/common/LoadingSkeleton'
import DesktopRecommendedNotice from '../../components/responsive/DesktopRecommendedNotice'
import { useMinimumSkeletonDisplay } from '../../hooks/useMinimumSkeletonDisplay'
import { getLatestDraftEntry } from '../../services/sessionDraftStorage'
import '../../components/booking/slot-search.css'
import './staff-dashboard.css'

/**
 * Inner page component that uses staff dashboard context
 */
function StaffDashboardPageContent() {
  const navigate = useNavigate()
  const { session } = useAuthSession()
  const {
    appointments,
    isLoading,
    isRefreshing,
    error,
    dismissError,
    refreshNow,
    activeFilter,
    setActiveFilter,
  } = useStaffDashboard()
  const showLoadingSkeleton = useMinimumSkeletonDisplay(isLoading)
  const { queueRefreshVersion } = useStaffQueue()
  const [isDraftDismissed, setIsDraftDismissed] = useState(false)
  const latestDraft = useMemo(() => getLatestDraftEntry(), [])
  const showResume = Boolean(latestDraft) && !isDraftDismissed

  // Guard: redirect to login if not authenticated
  useEffect(() => {
    if (!session?.accessToken) {
      navigate('/login', { replace: true })
    }
  }, [session?.accessToken, navigate])

  useEffect(() => {
    if (!session?.accessToken) {
      return
    }

    void refreshNow()
  }, [queueRefreshVersion, refreshNow, session?.accessToken])

  if (!session?.accessToken) {
    return null
  }

  // Helper: Format datetime for display
  const formatDateTime = (utcDateString: string): string => {
    try {
      return new Date(utcDateString).toLocaleString([], {
        dateStyle: 'short',
        timeStyle: 'short',
      })
    } catch {
      return utcDateString
    }
  }

  return (
    <section className="slot-search-page staff-dashboard-page" aria-labelledby="dashboard-title">
      <header className="slot-search-header">
        <div>
          <h1 id="dashboard-title">Staff Dashboard</h1>
          <p>Appointment management with risk indicators (SCR-013)</p>
        </div>
      </header>

      <DesktopRecommendedNotice
        heading="Desktop recommended."
        details="This dashboard is optimized for larger screens. Tablet mode remains available with compact table controls."
      />

      {showResume && latestDraft && (
        <div className="draft-resume-banner" role="status" aria-live="polite">
          <p>
            You have unsaved changes from a previous session.
            <Link to={latestDraft.routePath}> Resume task</Link>
          </p>
          <button type="button" onClick={() => setIsDraftDismissed(true)}>
            Dismiss
          </button>
        </div>
      )}

      {/* Non-blocking refresh error banner */}
      {error && (
        <ErrorBanner
          title="Refresh failed"
          message={`Could not refresh appointments: ${error.message}. Showing last known data.`}
          onDismiss={dismissError}
        />
      )}

      {/* Filter chips */}
      <div className="staff-filter-chips">
        <button
          className={`filter-chip ${activeFilter === 'all' ? 'active' : ''}`}
          onClick={() => setActiveFilter('all')}
          aria-pressed={activeFilter === 'all'}
        >
          All Appointments
        </button>
        <button
          className={`filter-chip ${activeFilter === 'high-risk' ? 'active' : ''}`}
          onClick={() => setActiveFilter('high-risk')}
          aria-pressed={activeFilter === 'high-risk'}
        >
          High Risk
        </button>
        <button
          className={`filter-chip ${activeFilter === 'pending' ? 'active' : ''}`}
          onClick={() => setActiveFilter('pending')}
          aria-pressed={activeFilter === 'pending'}
        >
          Pending Risk
        </button>
      </div>

      {/* Loading state */}
      {showLoadingSkeleton && <LoadingSkeleton variant="table" rows={4} columns={6} />}

      {/* Empty state */}
      {!showLoadingSkeleton && appointments.length === 0 && (
        <div className="slot-empty-state">
          <p>No appointments found.</p>
          <p className="slot-empty-state-detail">Check back soon for upcoming appointments.</p>
        </div>
      )}

      {/* Appointments table */}
      {!showLoadingSkeleton && appointments.length > 0 && (
        <div className="staff-appointments-table-wrapper">
          <table className="staff-appointments-table" role="grid" aria-label="Staff appointments">
            <thead>
              <tr>
                <th>Patient Name</th>
                <th>Appointment Type</th>
                <th>Scheduled Time</th>
                <th>Risk Level</th>
                <th>Status</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              {appointments.map((appt) => (
                <tr key={appt.appointmentId} className="staff-appt-row">
                  <td className="cell-patient-name">
                    <span title={appt.patientName}>{appt.patientName}</span>
                    {appt.isNewPatient && <span className="badge-new-patient">New</span>}
                  </td>
                  <td className="cell-appt-type">{appt.appointmentType}</td>
                  <td className="cell-appt-time">{formatDateTime(appt.slotStartDateTimeUtc)}</td>
                  <td className="cell-risk-badge">
                    {appt.risk ? (
                      <RiskLevelBadge
                        level={appt.risk.level}
                        label={appt.risk.label}
                        icon={appt.risk.icon}
                        tone={appt.risk.tone}
                      />
                    ) : (
                      <RiskLevelBadge level={null} />
                    )}
                  </td>
                  <td className="cell-status">{appt.status}</td>
                  <td className="cell-actions">
                    <button
                      type="button"
                      className="slot-button-secondary"
                      onClick={() => navigate(`/staff/appointments/${appt.appointmentId}`)}
                      aria-label={`View details for ${appt.patientName}`}
                    >
                      View
                    </button>
                    <button
                      type="button"
                      className="slot-button-ghost"
                      onClick={() => navigate(`/staff/patients/${appt.patientId}/360`)}
                      aria-label={`Open Patient 360 for ${appt.patientName}`}
                    >
                      Patient 360
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {/* Refresh indicator */}
      {isRefreshing && (
        <div className="staff-refresh-indicator" aria-live="polite">
          <span className="spinner" aria-hidden="true" />
          Updating...
        </div>
      )}
    </section>
  )
}

/**
 * Wrapper component that provides staff dashboard context
 */
export default function StaffDashboardPage() {
  return (
    <StaffDashboardProvider>
      <StaffDashboardPageContent />
    </StaffDashboardProvider>
  )
}
