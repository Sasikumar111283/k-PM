import { useId } from 'react'
import type { Patient360Citation } from '../../types/patient360Tabbed'

interface DataPointCitationPanelProps {
  dataPointId: string
  citation: Patient360Citation
  isExpanded: boolean
  onToggle: (dataPointId: string) => void
  conflictContextLabel?: string
  hideToggle?: boolean
}

export default function DataPointCitationPanel({
  dataPointId,
  citation,
  isExpanded,
  onToggle,
  conflictContextLabel,
  hideToggle = false,
}: DataPointCitationPanelProps) {
  const panelId = useId()

  return (
    <section className="source-reference-panel">
      {conflictContextLabel && <p className="source-reference-context">{conflictContextLabel}</p>}
      {!hideToggle && (
        <button
          type="button"
          className="source-reference-toggle"
          aria-expanded={isExpanded}
          aria-controls={panelId}
          onClick={() => onToggle(dataPointId)}
        >
          {isExpanded ? 'Hide source citation' : 'Show source citation'}
          <span className="source-reference-count">{citation.relatedSourceDocumentIds.length || 1}</span>
        </button>
      )}

      {isExpanded && (
        <div id={panelId} className="source-citation-body">
          <dl className="source-citation-details">
            <div>
              <dt>Source document</dt>
              <dd>{citation.sourceDocumentName}</dd>
            </div>
            <div>
              <dt>Document reference</dt>
              <dd>{citation.sourceDocumentId}</dd>
            </div>
            <div>
              <dt>Extracted snippet</dt>
              <dd>{citation.extractedTextSnippet}</dd>
            </div>
          </dl>

          {citation.relatedSourceDocumentIds.length > 0 && (
            <ul className="source-reference-list" aria-label="Related source documents">
              {citation.relatedSourceDocumentIds.map((sourceDocumentId, index) => (
                <li key={sourceDocumentId || `${dataPointId}-${index}`}>
                  Document {index + 1}: {sourceDocumentId}
                </li>
              ))}
            </ul>
          )}
        </div>
      )}
    </section>
  )
}