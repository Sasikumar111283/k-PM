import { useState } from 'react'
import type { CodeSuggestionReviewCard } from '../../types/clinicalCodeSuggestion'
import ConfidenceBar from '../common/ConfidenceBar'
import CodeSuggestionCitationBlock from './CodeSuggestionCitationBlock'
import CodeSuggestionActionGroup from './CodeSuggestionActionGroup'
import styles from './TrustFirstCodeSuggestionCard.module.css'

interface TrustFirstCodeSuggestionCardProps {
  card: CodeSuggestionReviewCard
  onExpandSnippet: (suggestionId: string) => Promise<string | null>
  /** Called when staff submits Accept / Reject / Substitute. Parent manages API + state update. */
  onAction: (
    suggestionId: string,
    action: 'Accepted' | 'Rejected' | 'Substituted',
    substituteCode?: string,
    rejectReason?: string,
  ) => Promise<void>
}

/**
 * SCR-018 trust-first suggestion card (UXR-103, AC-1–AC-3).
 *
 * Enforced DOM rendering order:
 *   1. Code value + type badge          (code identity)
 *   2. Code description                 (code identity)
 *   3. Confidence bar + percentage      (confidence metadata)
 *   4. Citation block (source + snippet) ← ABOVE action controls
 *   5. Action controls                  ← gated on citationLoaded
 *
 * citationLoaded is set to true immediately after the citation block
 * renders, preventing action buttons from appearing in a flash before
 * the citation section is visible.
 */
export default function TrustFirstCodeSuggestionCard({
  card,
  onExpandSnippet,
  onAction,
}: TrustFirstCodeSuggestionCardProps) {
  // citationLoaded becomes true after the citation section has been committed to the DOM.
  // Action controls are gated behind this flag (AC-1, UXR-103).
  const [citationLoaded, setCitationLoaded] = useState(false)

  const cardBorderClass = card.isLowConfidence
    ? styles['card-border-low-confidence']
    : card.reviewAction.staffAction === 'Accepted'
      ? styles['card-border-accepted']
      : card.reviewAction.staffAction === 'Rejected'
        ? styles['card-border-rejected']
        : card.reviewAction.staffAction === 'Substituted'
          ? styles['card-border-substituted']
          : ''

  return (
    <article
      className={`${styles['code-card']} ${cardBorderClass}`}
      aria-label={`Code suggestion ${card.codeValue}`}
    >
      {/* ── Section 1 & 3: Card header — code identity + confidence ── */}
      <div className={styles['card-header']}>
        <div className={styles['code-identity']}>
          <div className={styles['code-title-row']}>
            <code className={styles['code-value']}>{card.codeValue}</code>
            <span className={`${styles['status-badge']} ${styles[`status-${card.reviewAction.staffAction.toLowerCase()}`]}`}>
              {card.reviewAction.isPending
                ? card.isLowConfidence
                  ? '⏳ Pending'
                  : '⏳ Pending Review'
                : card.reviewAction.staffAction === 'Accepted'
                  ? '✓ Accepted'
                  : card.reviewAction.staffAction}
            </span>
          </div>
          <p className={styles['code-description']}>{card.codeDescription}</p>
        </div>

        {/* Confidence bar + numeric % (AC-3: must appear before citation) */}
        <div className={styles['confidence-wrap']}>
          <ConfidenceBar score={card.confidenceScore} trackWidth="90px" />
          {!card.isLowConfidence && card.reviewAction.isPending && card.confidenceScore >= 0.8 && (
            <span className={styles['high-confidence-text']}>High confidence</span>
          )}
          {card.isLowConfidence && (
            <span className={styles['low-confidence-warning']} role="alert">
              ⚠ Low confidence — review carefully
            </span>
          )}
        </div>
      </div>

      {/* ── Card body ── */}
      <div className={styles['card-body']}>
        {/* Section 4: Citation block — MUST render before action controls (UXR-103) */}
        {/* ref callback fires once the block is in the DOM, unlocking the action group */}
        <div
          ref={(el) => {
            if (el && !citationLoaded) {
              setCitationLoaded(true)
            }
          }}
        >
          <CodeSuggestionCitationBlock
            citation={card.citation}
            suggestionId={card.suggestionId}
            onExpandSnippet={onExpandSnippet}
          />
        </div>

        {/* Section 5: Action controls — gated on citationLoaded (AC-1, UXR-103) */}
        <CodeSuggestionActionGroup
          action={card.reviewAction}
          codeValue={card.codeValue}
          citationLoaded={citationLoaded}
          onAction={(action, substituteCode, rejectReason) =>
            onAction(card.suggestionId, action, substituteCode, rejectReason)
          }
        />
      </div>
    </article>
  )
}
