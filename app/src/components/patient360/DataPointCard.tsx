import AiBadge from '../common/AiBadge'
import DataPointCitationPanel from './DataPointCitationPanel'
import type { Patient360TabItem } from '../../types/patient360Tabbed'

interface DataPointCardProps {
  item: Patient360TabItem
  isSourcePanelExpanded: boolean
  onToggleSourcePanel: (dataPointId: string) => void
}

function formatObservedAt(value: string | null): string {
  if (!value) {
    return 'Date unavailable'
  }

  return new Date(value).toLocaleString([], {
    dateStyle: 'medium',
    timeStyle: 'short',
  })
}

export default function DataPointCard({
  item,
  isSourcePanelExpanded,
  onToggleSourcePanel,
}: DataPointCardProps) {
  const badgeVariant =
    item.reviewStatus === 'confirmed'
      ? 'confirmed'
      : item.reviewStatus === 'unreviewed'
        ? 'unreviewed'
        : 'ai-unconfirmed'

  return (
    <article
      className={`patient360-data-point-card ${item.reviewStatus === 'unreviewed' ? 'is-pending' : ''}`}
      aria-labelledby={`patient360-field-${item.dataPointId}`}
    >
      <header className="patient360-card-header">
        <p id={`patient360-field-${item.dataPointId}`} className="patient360-field-name">
          {item.fieldName}
        </p>
        <AiBadge variant={badgeVariant} />
      </header>

      <p className="patient360-field-value">{item.fieldValue || 'No value provided'}</p>
      <p className="patient360-field-meta">Observed: {formatObservedAt(item.extractedAtUtc)}</p>

      {item.reviewStatus === 'unreviewed' && (
        <p className="patient360-pending-note" role="status" aria-live="polite">
          {item.reviewStatusLabel}
        </p>
      )}

      <DataPointCitationPanel
        dataPointId={item.dataPointId}
        citation={item.citation}
        isExpanded={isSourcePanelExpanded}
        onToggle={onToggleSourcePanel}
      />
    </article>
  )
}
