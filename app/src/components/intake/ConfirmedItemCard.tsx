import { useState } from 'react'
import type { ConfirmedIntakeItem, IntakeItemCategory } from '../../types/conversationalIntake'

interface ConfirmedItemCardProps {
  item: ConfirmedIntakeItem
  category: IntakeItemCategory
  onDecision: (
    category: IntakeItemCategory,
    itemKey: string,
    isAccepted: boolean,
    correctedValue: string | null,
  ) => void
}

function confidenceLabel(confidence: number): string {
  const pct = Math.round(confidence * 100)
  if (pct >= 85) return `${pct}% confidence`
  if (pct >= 70) return `${pct}% confidence`
  return `${pct}% â€“ low confidence`
}

function confidenceClass(confidence: number): string {
  if (confidence >= 0.85) return 'confidence-high'
  if (confidence >= 0.7) return 'confidence-medium'
  return 'confidence-low'
}

/**
 * Renders a single AI-extracted intake item with accept / correct / reject controls.
 *
 * AC-2: Patient must explicitly accept or correct before the item is counted.
 * AC-3: Correction replaces original value; rejected items are marked IsAccepted=false
 *       and excluded from persistence.
 */
export default function ConfirmedItemCard({ item, category, onDecision }: ConfirmedItemCardProps) {
  const [correctionText, setCorrectionText] = useState(item.correctedValue ?? '')
  const [showCorrectionField, setShowCorrectionField] = useState(
    item.isAccepted && item.correctedValue !== null,
  )

  function handleAccept() {
    setShowCorrectionField(false)
    onDecision(category, item.itemKey, true, null)
  }

  function handleStartCorrection() {
    setShowCorrectionField(true)
    onDecision(category, item.itemKey, true, correctionText.trim() || null)
  }

  function handleCorrectionChange(value: string) {
    setCorrectionText(value)
    // Keep item accepted; update corrected value live so parent state stays in sync
    onDecision(category, item.itemKey, true, value.trim() || null)
  }

  function handleReject() {
    setShowCorrectionField(false)
    onDecision(category, item.itemKey, false, null)
  }

  const displayedState = item.isAccepted ? (item.correctedValue ? 'corrected' : 'accepted') : 'pending'
  const cardClass = `intake-item-card ${item.isAccepted ? 'accepted' : ''} ${!item.isAccepted && displayedState !== 'pending' ? 'rejected' : ''}`.trim()

  return (
    <div className={cardClass} role="listitem">
      <div className="intake-item-top">
        {/* Show corrected value if supplied, otherwise original (AC-3) */}
        <span className="intake-item-value">
          {item.correctedValue ? (
            <>
              <span style={{ textDecoration: 'line-through', color: 'var(--color-neutral-500)', marginRight: '0.375rem' }}>
                {item.originalValue}
              </span>
              <span style={{ color: 'var(--color-semantic-info)', fontWeight: 600 }}>{item.correctedValue}</span>
            </>
          ) : (
            item.originalValue
          )}
        </span>
        <span className={`intake-item-confidence ${confidenceClass(item.confidence)}`}>
          {confidenceLabel(item.confidence)}
        </span>
      </div>

      {item.sourceExcerpt && (
        <p style={{ margin: '0.25rem 0 0', fontSize: '0.8125rem', color: 'var(--color-neutral-500)', fontStyle: 'italic' }}>
          "{item.sourceExcerpt}"
        </p>
      )}

      {/* Action row â€” always visible until accepted (AC-2) */}
      <div className="intake-item-actions" role="group" aria-label={`Review: ${item.originalValue}`}>
        <button
          type="button"
          className={`intake-btn-accept ${item.isAccepted && !item.correctedValue ? 'active' : ''}`}
          onClick={handleAccept}
          aria-pressed={item.isAccepted && !item.correctedValue}
        >
          âœ“ Accept
        </button>
        <button
          type="button"
          className={`intake-btn-accept ${item.isAccepted && item.correctedValue !== null ? 'active' : ''}`}
          onClick={handleStartCorrection}
          aria-expanded={showCorrectionField}
        >
          âœ Correct
        </button>
        <button
          type="button"
          className={`intake-btn-reject ${!item.isAccepted ? 'active' : ''}`}
          onClick={handleReject}
          aria-pressed={!item.isAccepted}
        >
          âœ• Reject
        </button>
      </div>

      {/* Inline correction field â€” shown when patient chooses "Correct" */}
      {showCorrectionField && (
        <div className="intake-item-correct-field">
          <label htmlFor={`correct-${item.itemKey}`} className="sr-only">
            Corrected value for {item.originalValue}
          </label>
          <input
            id={`correct-${item.itemKey}`}
            type="text"
            className="intake-item-correct-input"
            value={correctionText}
            onChange={(e) => handleCorrectionChange(e.target.value)}
            placeholder="Enter corrected valueâ€¦"
            maxLength={500}
            aria-label={`Corrected value for ${item.originalValue}`}
          />
        </div>
      )}

      {/* Confirmation badge once accepted/corrected */}
      {item.isAccepted && (
        <div className="intake-item-corrected-badge" aria-live="polite">
          {item.correctedValue ? 'âœ“ Saved with your correction' : 'âœ“ Accepted'}
        </div>
      )}
    </div>
  )
}

