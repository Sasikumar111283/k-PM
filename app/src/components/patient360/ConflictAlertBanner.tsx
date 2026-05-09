import DataPointCitationPanel from './DataPointCitationPanel'
import type { ClinicalConflictRecord } from '../../types/clinicalConflict'
import { formatConflictSeverityLabel, formatConflictTypeLabel, getConflictSeverityTone } from '../../types/clinicalConflict'

interface ConflictAlertBannerProps {
  conflict: ClinicalConflictRecord
  onAcknowledge?: (conflictId: string) => void | Promise<void>
  isAcknowledging?: boolean
  acknowledged?: boolean
}

function formatObservedAt(value: string): string {
  return new Date(value).toLocaleString([], {
    dateStyle: 'medium',
    timeStyle: 'short',
  })
}

export default function ConflictAlertBanner({
  conflict,
  onAcknowledge,
  isAcknowledging = false,
  acknowledged = false,
}: ConflictAlertBannerProps) {
  const tone = getConflictSeverityTone(conflict.severity)
  const active = !acknowledged && !conflict.isAcknowledged

  return (
    <article
      className={`patient360-conflict-banner patient360-conflict-banner-${tone} ${acknowledged || conflict.isAcknowledged ? 'is-dismissed' : ''}`}
      aria-labelledby={`conflict-title-${conflict.conflictId}`}
    >
      <header className="patient360-conflict-header">
        <div className="patient360-conflict-header-copy">
          <p className="patient360-conflict-kicker">High-priority conflict</p>
          <h3 id={`conflict-title-${conflict.conflictId}`}>
            {formatConflictTypeLabel(conflict.conflictType)}
          </h3>
          <p className="patient360-conflict-summary">{conflict.summary}</p>
        </div>

        <div className="patient360-conflict-header-actions">
          <span className={`patient360-conflict-severity patient360-conflict-severity-${tone}`}>
            {formatConflictSeverityLabel(conflict.severity)}
          </span>
          {active ? (
            <button
              type="button"
              className="slot-button-secondary"
              onClick={() => {
                void onAcknowledge?.(conflict.conflictId)
              }}
              disabled={isAcknowledging}
            >
              {isAcknowledging ? 'Acknowledging...' : 'Acknowledge'}
            </button>
          ) : (
            <span className="patient360-conflict-acknowledged-pill">Acknowledged</span>
          )}
        </div>
      </header>

      <p className="patient360-conflict-meta">
        Detected {formatObservedAt(conflict.detectedAtUtc)}
        {conflict.acknowledgedBy ? ` · acknowledged by ${conflict.acknowledgedBy}` : ''}
      </p>

      <div className="patient360-conflict-points">
        {([conflict.dataPointA, conflict.dataPointB] as const).map((point, index) => (
          <section key={point.dataPointId} className="patient360-conflict-point" aria-label={`Implicated data point ${index + 1}`}>
            <div className="patient360-conflict-point-header">
              <p className="patient360-conflict-point-label">Data point {index + 1}</p>
              <span className="patient360-conflict-point-category">{point.category}</span>
            </div>
            <p className="patient360-conflict-point-field">{point.fieldName}</p>
            <p className="patient360-conflict-point-value">{point.fieldValue || 'No value provided'}</p>
            <DataPointCitationPanel
              dataPointId={point.dataPointId}
              citation={point.citation}
              isExpanded={true}
              onToggle={() => undefined}
              conflictContextLabel="Conflict-linked citation"
              hideToggle
            />
          </section>
        ))}
      </div>
    </article>
  )
}
