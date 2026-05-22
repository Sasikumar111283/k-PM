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
import type { StaffAppointmentItem } from '../../types/staffDashboard'
import '../../components/booking/slot-search.css'
import './staff-dashboard.css'

const staffDashboardRefreshSignalStorageKey = 'propeliq.staff.dashboard.refresh.v1'
const staffDashboardLatestWalkInStorageKey = 'propeliq.staff.dashboard.latest-walkin.v1'

interface StaffDashboardWalkInPayload {
  appointmentId: string | null
  patientId: string | null
  patientName: string
  patientReference: string
  appointmentType: string
  providerName: string
  slotStartDateTimeUtc: string
  status: string
  intakeStatus: 'Pending' | 'Done'
  createdAtUtc: string
}

function readLatestWalkInPayload(): StaffDashboardWalkInPayload | null {
  try {
    const rawValue = localStorage.getItem(staffDashboardLatestWalkInStorageKey)
    if (!rawValue) {
      return null
    }

    const parsed = JSON.parse(rawValue) as StaffDashboardWalkInPayload
    const createdAt = Date.parse(parsed.createdAtUtc)

    if (!Number.isFinite(createdAt) || Date.now() - createdAt > 2 * 60 * 60 * 1000) {
      return null
    }

    return parsed
  } catch {
    return null
  }
}

function toDisplayPatientReference(value: string | undefined, fallbackPatientId: string): string {
  const candidate = (value ?? '').trim()

  if (candidate.toUpperCase().startsWith('PAT-')) {
    return candidate
  }

  if (candidate.toUpperCase() === 'WALK-IN') {
    return candidate
  }

  if (fallbackPatientId.toUpperCase().startsWith('PAT-')) {
    return fallbackPatientId
  }

  return ''
}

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
  } = useStaffDashboard()
  const showLoadingSkeleton = useMinimumSkeletonDisplay(isLoading)
  const { queueRefreshVersion } = useStaffQueue()
  const [isDraftDismissed, setIsDraftDismissed] = useState(false)
  const [searchValue, setSearchValue] = useState('')
  const [latestWalkInPayload, setLatestWalkInPayload] = useState<StaffDashboardWalkInPayload | null>(null)
  const [selectedChip, setSelectedChip] = useState<
    'all' | 'high-risk' | 'medium' | 'low' | 'waiting' | 'arrived' | 'intake-pending'
  >('all')
  const latestDraft = useMemo(() => getLatestDraftEntry(), [])
  const showResume = Boolean(latestDraft) && !isDraftDismissed
  const kpiCards = useMemo(() => {
    return [
      {
        title: "Today's Appointments",
        value: '28',
        detail: 'across 4 providers',
      },
      {
        title: 'Arrived',
        value: '11',
        detail: 'checked in',
      },
      {
        title: 'High Risk',
        value: '3',
        detail: 'flagged patients',
      },
      {
        title: 'Walk-ins',
        value: '2',
        detail: 'today',
      },
    ]
  }, [])

  const appointmentsWithLatestWalkIn = useMemo(() => {
    if (!latestWalkInPayload) {
      return appointments
    }

    const mappedWalkIn: StaffAppointmentItem = {
      appointmentId: latestWalkInPayload.appointmentId ?? `walkin-${latestWalkInPayload.createdAtUtc}`,
      patientId: latestWalkInPayload.patientId ?? latestWalkInPayload.patientReference,
      patientName: latestWalkInPayload.patientName,
      patientReference: latestWalkInPayload.patientReference,
      appointmentType: latestWalkInPayload.appointmentType,
      providerName: latestWalkInPayload.providerName,
      slotStartDateTimeUtc: latestWalkInPayload.slotStartDateTimeUtc,
      slotEndDateTimeUtc: latestWalkInPayload.slotStartDateTimeUtc,
      status: latestWalkInPayload.status,
      intakeStatus: latestWalkInPayload.intakeStatus,
      risk: null,
      isNewPatient: true,
      noShowRiskScore: null,
    }

    if (!latestWalkInPayload.appointmentId) {
      return [mappedWalkIn, ...appointments]
    }

    const existingIndex = appointments.findIndex((item) => item.appointmentId === latestWalkInPayload.appointmentId)

    if (existingIndex < 0) {
      return [mappedWalkIn, ...appointments]
    }

    return appointments.map((item) => {
      if (item.appointmentId !== latestWalkInPayload.appointmentId) {
        return item
      }

      return {
        ...item,
        patientName: latestWalkInPayload.patientName || item.patientName,
        patientReference: latestWalkInPayload.patientReference || item.patientReference,
        appointmentType: latestWalkInPayload.appointmentType || item.appointmentType,
        providerName: latestWalkInPayload.providerName || item.providerName,
        slotStartDateTimeUtc: latestWalkInPayload.slotStartDateTimeUtc || item.slotStartDateTimeUtc,
        status: latestWalkInPayload.status || item.status,
        intakeStatus: latestWalkInPayload.intakeStatus || item.intakeStatus,
      }
    })
  }, [appointments, latestWalkInPayload])

  const filteredAppointments = useMemo(() => {
    const query = searchValue.trim().toLowerCase()

    const byText = appointmentsWithLatestWalkIn.filter((appt) => {
      const patientReference = appt.patientReference ?? appt.patientId

      if (!query) {
        return true
      }

      return (
        appt.patientName.toLowerCase().includes(query)
        || appt.appointmentType.toLowerCase().includes(query)
        || patientReference.toLowerCase().includes(query)
      )
    })

    return byText.filter((appt) => {
      const riskLevel = (appt.risk?.level ?? '').toString().toLowerCase()
      const status = appt.status.toLowerCase()
      const intakeStatus = (appt.intakeStatus ?? 'pending').toLowerCase()

      switch (selectedChip) {
        case 'high-risk':
          return riskLevel === 'high'
        case 'medium':
          return riskLevel === 'medium'
        case 'low':
          return riskLevel === 'low'
        case 'waiting':
          return status.includes('wait') || status.includes('confirm') || status.includes('walkin')
        case 'arrived':
          return status.includes('arrived')
        case 'intake-pending':
          return intakeStatus !== 'done'
        default:
          return true
      }
    })
  }, [appointmentsWithLatestWalkIn, searchValue, selectedChip])

  const chipOptions: Array<{
    key: 'all' | 'high-risk' | 'medium' | 'low' | 'waiting' | 'arrived' | 'intake-pending'
    label: string
  }> = [
    { key: 'all', label: 'All' },
    { key: 'high-risk', label: '⚠ High Risk' },
    { key: 'medium', label: '● Medium' },
    { key: 'low', label: '✓ Low Risk' },
    { key: 'waiting', label: '⏳ Waiting' },
    { key: 'arrived', label: '✅ Arrived' },
    { key: 'intake-pending', label: '📋 Intake Pending' },
  ]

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

  useEffect(() => {
    if (!session?.accessToken) {
      return
    }

    setLatestWalkInPayload(readLatestWalkInPayload())
  }, [session?.accessToken])

  useEffect(() => {
    if (!session?.accessToken) {
      return
    }

    const handleStorage = (event: StorageEvent) => {
      if (event.key === staffDashboardRefreshSignalStorageKey) {
        void refreshNow()
      }

      if (event.key === staffDashboardLatestWalkInStorageKey) {
        setLatestWalkInPayload(readLatestWalkInPayload())
      }
    }

    window.addEventListener('storage', handleStorage)

    return () => {
      window.removeEventListener('storage', handleStorage)
    }
  }, [refreshNow, session?.accessToken])

  if (!session?.accessToken) {
    return null
  }

  // Helper: Format datetime for display
  const formatTimeOnly = (utcDateString: string): string => {
    try {
      return new Date(utcDateString).toLocaleTimeString([], {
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

      <section className="staff-kpi-grid" aria-label="Dashboard summary metrics">
        {kpiCards.map((card) => (
          <article key={card.title} className="staff-kpi-card">
            <p className="staff-kpi-title">{card.title}</p>
            <p className="staff-kpi-value">{card.value}</p>
            <p className="staff-kpi-detail">{card.detail}</p>
          </article>
        ))}
      </section>

      <div className="staff-dashboard-toolbar">
        <div className="staff-dashboard-search-wrap">
          <label htmlFor="staff-dashboard-search" className="staff-dashboard-search-label">Search patients</label>
          <input
            id="staff-dashboard-search"
            className="staff-dashboard-search"
            type="search"
            value={searchValue}
            onChange={(event) => setSearchValue(event.target.value)}
            placeholder="Search patient name or booking ref..."
          />
        </div>
        <Link to="/staff/walkin-booking" className="slot-button-primary">
          + Walk-in
        </Link>
      </div>

      <div className="staff-filter-chips">
        {chipOptions.map((chip) => (
          <button
            key={chip.key}
            className={`filter-chip ${selectedChip === chip.key ? 'active' : ''}`}
            onClick={() => setSelectedChip(chip.key)}
            aria-pressed={selectedChip === chip.key}
          >
            {chip.label}
          </button>
        ))}
      </div>

      {/* Loading state */}
      {showLoadingSkeleton && <LoadingSkeleton variant="table" rows={4} columns={6} />}

      {/* Empty state */}
      {!showLoadingSkeleton && filteredAppointments.length === 0 && (
        <div className="slot-empty-state">
          <p>No appointments found.</p>
          <p className="slot-empty-state-detail">Check back soon for upcoming appointments.</p>
        </div>
      )}

      {/* Appointments table */}
      {!showLoadingSkeleton && filteredAppointments.length > 0 && (
        <div className="staff-appointments-table-wrapper">
          <table className="staff-appointments-table" role="grid" aria-label="Staff appointments">
            <thead>
              <tr>
                <th>Time</th>
                <th>Patient</th>
                <th>Type</th>
                <th>Provider</th>
                <th>Risk</th>
                <th>Status</th>
                <th>Intake</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              {filteredAppointments.map((appt) => (
                <tr key={appt.appointmentId} className="staff-appt-row">
                  <td className="cell-appt-time">{formatTimeOnly(appt.slotStartDateTimeUtc)}</td>
                  <td className="cell-patient-name">
                    <span className="cell-patient-primary" title={appt.patientName}>{appt.patientName}</span>
                    {toDisplayPatientReference(appt.patientReference, appt.patientId) && (
                      <span className="cell-patient-secondary">{toDisplayPatientReference(appt.patientReference, appt.patientId)}</span>
                    )}
                    {appt.isNewPatient && <span className="badge-new-patient">New</span>}
                  </td>
                  <td className="cell-appt-type">{appt.appointmentType}</td>
                  <td className="cell-provider">{appt.providerName ?? 'Unassigned'}</td>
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
                  <td className="cell-status"><span className="staff-status-badge">{appt.status}</span></td>
                  <td className="cell-intake">
                    <span
                      className={
                        (appt.intakeStatus ?? 'Pending').toLowerCase() === 'done'
                          ? 'staff-intake-badge staff-intake-badge-done'
                          : 'staff-intake-badge staff-intake-badge-pending'
                      }
                    >
                      {(appt.intakeStatus ?? 'Pending').toLowerCase() === 'done' ? 'Done' : 'Pending'}
                    </span>
                  </td>
                  <td className="cell-actions">
                    <button
                      type="button"
                      className="slot-button-secondary"
                      onClick={() => navigate(`/staff/appointments/${encodeURIComponent(appt.appointmentId)}`)}
                      aria-label={`View appointment detail for ${appt.patientName}`}
                    >
                      View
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
