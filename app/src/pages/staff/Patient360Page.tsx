import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import InlineAlert from '../../components/common/InlineAlert'
import ConflictAlertBanner from '../../components/patient360/ConflictAlertBanner'
import ConflictHistoryPanel from '../../components/patient360/ConflictHistoryPanel'
import DataPointCard from '../../components/patient360/DataPointCard'
import { Patient360Provider, usePatient360Context } from '../../context/Patient360Context'
import { useAuthSession } from '../../context/AuthSessionContext'
import { useMinimumSkeletonDisplay } from '../../hooks/useMinimumSkeletonDisplay'
import { patient360TabOrder, type Patient360Category } from '../../types/patient360Tabbed'
import '../../styles/accessibility.css'
import '../../components/booking/slot-search.css'
import './patient-360.css'

const patient360Tabs: Patient360Category[] = [...patient360TabOrder]

function Patient360Content() {
  const {
    profile,
    isLoading,
    errorMessage,
    activeTab,
    setActiveTab,
    expandedSourceByDataPointId,
    toggleSourcePanel,
    tabDataPoints,
    activeConflicts,
    acknowledgedConflicts,
    conflictWarningMessage,
    isAcknowledgingConflictId,
    acknowledgeConflict,
    refresh,
  } = usePatient360Context()

  const [conflictActionMessage, setConflictActionMessage] = useState<string | null>(null)
  const showLoadingSkeleton = useMinimumSkeletonDisplay(isLoading)

  const currentTab = profile?.tabs[activeTab]

  return (
    <section className="slot-search-page patient360-page" aria-labelledby="patient-360-title">
      <header className="slot-search-header">
        <div>
          <h1 id="patient-360-title">Patient 360</h1>
          <p>SCR-017 tabbed projection, review-state chips, and citation expansion.</p>
        </div>
        <div className="slot-banner-actions">
          <button type="button" className="slot-button-secondary" onClick={() => void refresh()}>
            Refresh
          </button>
          <Link to="/staff/dashboard" className="slot-button-ghost">
            Back to dashboard
          </Link>
        </div>
      </header>

      {profile?.processingInProgress && (
        <div className="slot-banner slot-banner-info" role="status" aria-live="polite">
          Processing in progress. Currently available data is shown below and will refresh automatically.
        </div>
      )}

      <div className="patient360-mobile-warning" role="status" aria-live="polite">
        Desktop-first view: use a wider screen for full SCR-017 density.
      </div>

      {profile?.sourceMessage && (
        <InlineAlert tone="warning" title="Fallback preview" message={profile.sourceMessage} />
      )}

      {conflictWarningMessage && (
        <InlineAlert
          tone="warning"
          title="Conflict checks delayed"
          message={conflictWarningMessage}
          className="patient360-conflict-warning"
        />
      )}

      {conflictActionMessage && (
        <InlineAlert
          tone="critical"
          title="Could not acknowledge conflict"
          message={conflictActionMessage}
        />
      )}

      {errorMessage && (
        <InlineAlert tone="critical" title="Could not load patient profile" message={errorMessage} />
      )}

      {activeConflicts.length > 0 && (
        <section className="patient360-conflict-region" aria-labelledby="patient360-conflict-region-title">
          <div className="patient360-conflict-region-header">
            <div>
              <p className="patient360-conflict-region-kicker">Clinical conflict review</p>
              <h2 id="patient360-conflict-region-title">Active alerts</h2>
            </div>
            <span className="patient360-conflict-region-count">{activeConflicts.length} open</span>
          </div>

          <div className="patient360-conflict-list">
            {activeConflicts.map((conflict) => (
              <ConflictAlertBanner
                key={conflict.conflictId}
                conflict={conflict}
                isAcknowledging={isAcknowledgingConflictId === conflict.conflictId}
                onAcknowledge={async (conflictId) => {
                  setConflictActionMessage(null)
                  const result = await acknowledgeConflict(conflictId)
                  if (!result.ok) {
                    setConflictActionMessage(result.error.message)
                  }
                }}
              />
            ))}
          </div>
        </section>
      )}

      {acknowledgedConflicts.length > 0 && <ConflictHistoryPanel conflicts={acknowledgedConflicts} />}

      {showLoadingSkeleton && (
        <div className="slot-skeleton-grid" aria-busy="true" aria-live="polite">
          <div className="slot-skeleton-card" />
          <div className="slot-skeleton-card" />
          <div className="slot-skeleton-card" />
        </div>
      )}

      {!showLoadingSkeleton && profile && (
        <>
          <div className="patient360-category-strip" aria-label="Category summary">
            {profile.categories.map((summary) => (
              <article key={summary.category} className="patient360-summary-card">
                <h2>{summary.category}</h2>
                <p>{summary.totalCount}</p>
                <span>{summary.duplicateCount} duplicates filtered</span>
              </article>
            ))}
          </div>

          <div className="patient360-summary-strip" role="list" aria-label="Deduplication summary">
            <article className="patient360-summary-card" role="listitem">
              <h2>Total data points</h2>
              <p>{profile.totalDataPointCount}</p>
            </article>
            <article className="patient360-summary-card" role="listitem">
              <h2>Duplicate links</h2>
              <p>{profile.duplicateLinksApplied}</p>
            </article>
            <article className="patient360-summary-card" role="listitem">
              <h2>Pending dedup</h2>
              <p>{profile.pendingDedupCount}</p>
            </article>
            <article className="patient360-summary-card" role="listitem">
              <h2>Chain depth</h2>
              <p>{profile.maxDedupChainDepth}</p>
            </article>
          </div>

          <p className="patient360-chain-note">
            Duplicate-derived records are presented as contributors to canonical entries, preventing nested chain confusion.
          </p>

          <div className="patient360-tabs" role="tablist" aria-label="Patient 360 sections">
            {patient360Tabs.map((tab) => {
              const tabId = `patient360-tab-${tab.toLowerCase()}`
              const panelId = `patient360-panel-${tab.toLowerCase()}`

              return (
                <button
                  key={tab}
                  id={tabId}
                  type="button"
                  className="patient360-tab-button"
                  role="tab"
                  aria-selected={activeTab === tab}
                  aria-controls={panelId}
                  onClick={() => setActiveTab(tab)}
                >
                  {tab}
                </button>
              )
            })}
          </div>

          <div
            id={`patient360-panel-${activeTab.toLowerCase()}`}
            className="patient360-tab-panel"
            role="tabpanel"
            aria-labelledby={`patient360-tab-${activeTab.toLowerCase()}`}
          >
            {(currentTab?.items.length ?? 0) === 0 ? (
              <div className="slot-empty-state" role="status" aria-live="polite">
                <h3>{currentTab?.emptyStateMessage || 'No clinical data extracted yet — upload PDF documents to populate this view'}</h3>
                <p>Use Refresh after new processing completes to review the latest tabbed projection.</p>
              </div>
            ) : (
              <div className="patient360-data-grid">
                {tabDataPoints.map((item) => (
                  <DataPointCard
                    key={item.dataPointId}
                    item={item}
                    isSourcePanelExpanded={Boolean(expandedSourceByDataPointId[item.dataPointId])}
                    onToggleSourcePanel={toggleSourcePanel}
                  />
                ))}
              </div>
            )}
          </div>
        </>
      )}
    </section>
  )
}

export default function Patient360Page() {
  const navigate = useNavigate()
  const { patientId } = useParams<{ patientId: string }>()
  const { session } = useAuthSession()

  useEffect(() => {
    document.title = 'Patient 360 | PatientAccess'
  }, [])

  useEffect(() => {
    if (!session?.accessToken) {
      navigate('/login', { replace: true })
    }
  }, [navigate, session?.accessToken])

  if (!session?.accessToken) {
    return null
  }

  if (!patientId) {
    return (
      <section className="slot-search-page" aria-labelledby="patient-360-missing-id-title">
        <h1 id="patient-360-missing-id-title">Patient 360</h1>
        <InlineAlert
          tone="critical"
          title="Patient context missing"
          message="Open this screen from a staff appointment detail or provide a patient id route parameter."
        />
      </section>
    )
  }

  return (
    <Patient360Provider accessToken={session.accessToken} patientId={patientId}>
      <Patient360Content />
    </Patient360Provider>
  )
}
