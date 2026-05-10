import { useState } from 'react'
import type { CodeSuggestionCitationBlock as CitationData } from '../../types/clinicalCodeSuggestion'
import SafeRichText from '../common/SafeRichText'
import styles from './CodeSuggestionCitationBlock.module.css'

interface CodeSuggestionCitationBlockProps {
  citation: CitationData
  suggestionId: string
  onExpandSnippet: (suggestionId: string) => Promise<string | null>
}

/**
 * Trust-first citation block for SCR-018 (UXR-103).
 * Renders source reference and extracted text snippet ABOVE action controls.
 * Handles:
 *  - Missing source document: shows "Source document no longer available" fallback.
 *  - Long snippets (>500 chars): truncated preview with "Show more" expand control.
 *  - Accessible blockquote with proper aria-label.
 */
export default function CodeSuggestionCitationBlock({
  citation,
  suggestionId,
  onExpandSnippet,
}: CodeSuggestionCitationBlockProps) {
  const [isExpanded, setIsExpanded] = useState(false)
  const [fullSnippet, setFullSnippet] = useState<string | null>(null)
  const [isLoadingFull, setIsLoadingFull] = useState(false)
  const [expandError, setExpandError] = useState<string | null>(null)

  const displayedSnippet = isExpanded && fullSnippet !== null ? fullSnippet : citation.snippetPreview

  async function handleShowMore() {
    if (fullSnippet !== null) {
      setIsExpanded(true)
      return
    }

    setIsLoadingFull(true)
    setExpandError(null)

    const result = await onExpandSnippet(suggestionId)

    setIsLoadingFull(false)

    if (result !== null) {
      setFullSnippet(result)
      setIsExpanded(true)
    } else {
      setExpandError('Unable to load full text. Please try again.')
    }
  }

  function handleShowLess() {
    setIsExpanded(false)
  }

  return (
    <blockquote
      className={`${styles['citation-block']} ${!citation.isSourceAvailable ? styles['source-unavailable'] : ''}`}
      aria-label="Source evidence for code suggestion"
    >
      {/* Source reference line */}
      <div className={styles['source-meta']}>
        {citation.isSourceAvailable ? (
          <>
            <span className={styles['source-icon']} aria-hidden="true">📄</span>
            <span className={styles['source-label']}>Source:</span>
            <span className={styles['source-filename']}>{citation.sourceReference}</span>
          </>
        ) : (
          <span className={styles['source-unavailable-text']}>
            <span aria-hidden="true">⚠️</span> {citation.sourceReference}
          </span>
        )}
      </div>

      {/* Extracted text snippet */}
      {citation.snippetPreview && (
        <div className={styles['snippet-wrap']}>
          <p className={styles['snippet-text']}>
            <SafeRichText value={displayedSnippet} />
            {citation.snippetHasMore && !isExpanded && (
              <span className={styles['snippet-ellipsis']} aria-hidden="true">…</span>
            )}
          </p>

          {/* Snippet expand / collapse controls */}
          {citation.snippetHasMore && !isExpanded && (
            <button
              type="button"
              className={styles['snippet-expand-btn']}
              onClick={() => void handleShowMore()}
              disabled={isLoadingFull}
              aria-label={`Show full text snippet (${citation.fullSnippetLength.toLocaleString()} characters)`}
            >
              {isLoadingFull ? 'Loading…' : 'Show more'}
            </button>
          )}

          {citation.snippetHasMore && isExpanded && (
            <button
              type="button"
              className={styles['snippet-expand-btn']}
              onClick={handleShowLess}
              aria-label="Collapse text snippet to preview"
            >
              Show less
            </button>
          )}

          {expandError && (
            <p className={styles['snippet-error']} role="alert">
              {expandError}
            </p>
          )}
        </div>
      )}
    </blockquote>
  )
}
