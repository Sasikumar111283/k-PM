import ConflictAlertBanner from './ConflictAlertBanner'
import type { ClinicalConflictRecord } from '../../types/clinicalConflict'

interface ConflictHistoryPanelProps {
  conflicts: ClinicalConflictRecord[]
}

export default function ConflictHistoryPanel({ conflicts }: ConflictHistoryPanelProps) {
  if (conflicts.length === 0) {
    return (
      <section className="patient360-conflict-history" aria-labelledby="conflict-history-title">
        <div className="patient360-conflict-history-header">
          <h2 id="conflict-history-title">Conflict history</h2>
          <p>No acknowledged conflicts yet.</p>
        </div>
      </section>
    )
  }

  return (
    <section className="patient360-conflict-history" aria-labelledby="conflict-history-title">
      <div className="patient360-conflict-history-header">
        <h2 id="conflict-history-title">Conflict history</h2>
        <p>{conflicts.length} acknowledged conflict{conflicts.length === 1 ? '' : 's'} retained for review.</p>
      </div>

      <div className="patient360-conflict-history-list">
        {conflicts.map((conflict) => (
          <ConflictAlertBanner key={conflict.conflictId} conflict={conflict} acknowledged />
        ))}
      </div>
    </section>
  )
}
