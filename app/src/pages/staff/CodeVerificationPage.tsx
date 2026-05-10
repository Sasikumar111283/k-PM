import { useCallback, useEffect, useRef, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { useAuthSession } from '../../context/AuthSessionContext'
import {
  getCodeSuggestionFullSnippet,
  getCodeSuggestionReviewCards,
  reviewCodeSuggestion,
} from '../../services/clinicalCodeSuggestionApi'
import type {
  CodeSuggestionReviewCard,
  CodeSuggestionReviewPanelResponse,
} from '../../types/clinicalCodeSuggestion'
import { CodeSuggestionPanelSkeleton } from '../../components/common/Skeleton'
import TrustFirstCodeSuggestionCard from '../../components/code-review/TrustFirstCodeSuggestionCard'
import InlineAlert from '../../components/common/InlineAlert'
import ToastHost, { type ToastItem } from '../../components/common/ToastHost'
import DesktopRecommendedNotice from '../../components/responsive/DesktopRecommendedNotice'
import { useSystemHealth } from '../../state/systemHealthStore'
import '../../styles/accessibility.css'
import './code-verification.css'

const SKELETON_DELAY_MS = 200 // UXR-501: skeleton within 200ms

let toastCounter = 0
function nextToastId() {
  toastCounter += 1
  return `toast-${toastCounter}`
}

/**
 * SCR-018 — Code Verification Panel
 * Trust-first layout: source evidence always precedes accept/reject controls.
 * Desktop-first; mobile renders read-only guidance (UXR-302).
 */
export default function CodeVerificationPage() {
  const { patientId } = useParams<{ patientId: string }>()
  const { session } = useAuthSession()
  const { showAiUnavailableBanner } = useSystemHealth()
  const isAiUnavailable = showAiUnavailableBanner

  const [panel, setPanel] = useState<CodeSuggestionReviewPanelResponse | null>(null)
  const [isLoading, setIsLoading] = useState(true)
  const [showSkeleton, setShowSkeleton] = useState(false)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)
  const [agreementRatePct, setAgreementRatePct] = useState<number | null>(null)
  const [toasts, setToasts] = useState<ToastItem[]>([])

  // UXR-501: show skeleton after 200ms to avoid flicker on fast loads
  const skeletonTimerRef = useRef<ReturnType<typeof setTimeout> | null>(null)

  function pushToast(message: string, tone: ToastItem['tone']) {
    setToasts((prev) => [...prev, { id: nextToastId(), message, tone }])
  }

  function dismissToast(id: string) {
    setToasts((prev) => prev.filter((t) => t.id !== id))
  }

  useEffect(() => {
    if (isAiUnavailable) {
      setIsLoading(false)
      setShowSkeleton(false)
      setPanel(null)
      setErrorMessage(null)
      return
    }

    if (!patientId || !session?.accessToken) {
      return
    }

    setIsLoading(true)
    setErrorMessage(null)

    // Schedule skeleton appearance after 200ms
    skeletonTimerRef.current = setTimeout(() => {
      setShowSkeleton(true)
    }, SKELETON_DELAY_MS)

    void getCodeSuggestionReviewCards(session.accessToken, patientId).then((result) => {
      if (skeletonTimerRef.current) {
        clearTimeout(skeletonTimerRef.current)
      }

      setIsLoading(false)
      setShowSkeleton(false)

      if (result.ok) {
        setPanel(result.data)
      } else {
        setErrorMessage(result.error.message)
      }
    })

    return () => {
      if (skeletonTimerRef.current) {
        clearTimeout(skeletonTimerRef.current)
      }
    }
  }, [isAiUnavailable, patientId, session?.accessToken])

  async function handleExpandSnippet(suggestionId: string): Promise<string | null> {
    if (!patientId || !session?.accessToken) {
      return null
    }

    const result = await getCodeSuggestionFullSnippet(session.accessToken, patientId, suggestionId)
    return result.ok ? result.fullSnippet : null
  }

  /**
   * Handle Accept / Reject / Substitute review action.
   * Updates the card state in-place optimistically after successful API response.
   * Updates agreement rate from backend response.
   * Idempotent accept (already accepted) is a no-op — no duplicate toast.
   */
  const handleReviewAction = useCallback(
    async (
      suggestionId: string,
      action: 'Accepted' | 'Rejected' | 'Substituted',
      substituteCode?: string,
      rejectReason?: string,
    ) => {
      if (!patientId || !session?.accessToken) {
        return
      }

      const result = await reviewCodeSuggestion(
        session.accessToken,
        patientId,
        suggestionId,
        action,
        substituteCode,
        rejectReason,
      )

      if (!result.ok) {
        // Throw so CodeSuggestionActionGroup can catch and show error inline
        throw new Error(result.error.message)
      }

      const { isNoOp, finalAction, agreementRatePercent } = result.data

      if (agreementRatePercent !== null) {
        setAgreementRatePct(agreementRatePercent)
      }

      // Update the specific card's reviewAction state without re-fetching all cards
      setPanel((prev) => {
        if (!prev) return prev
        const updatedCards: CodeSuggestionReviewCard[] = prev.cards.map((card) => {
          if (card.suggestionId !== suggestionId) return card
          return {
            ...card,
            reviewAction: {
              ...card.reviewAction,
              staffAction: finalAction as CodeSuggestionReviewCard['reviewAction']['staffAction'],
              isPending: false,
              staffSubstituteCode: substituteCode ?? card.reviewAction.staffSubstituteCode,
            },
          }
        })
        const newPendingCount = updatedCards.filter((c) => c.reviewAction.isPending).length
        return {
          ...prev,
          cards: updatedCards,
          pendingCount: newPendingCount,
        }
      })

      // UXR-504: success feedback — skip toast for silent no-ops
      if (!isNoOp) {
        const actionLabels: Record<string, string> = {
          Accepted: 'accepted',
          Rejected: 'rejected',
          Substituted: `substituted${substituteCode ? ` → ${substituteCode}` : ''}`,
        }
        pushToast(`Code ${actionLabels[finalAction] ?? finalAction}.`, 'success')
      }
    },
    [patientId, session?.accessToken],
  )

  const pendingCount = panel?.pendingCount ?? 0
  const totalCount = panel?.totalCount ?? 0
  const lowConfidenceCount = panel?.lowConfidenceCount ?? 0
  const loadingInProgress = panel?.suggestionsLoadingInProgress ?? false

  // Derive stats from current card state for the sidebar
  const acceptedCount = panel?.cards.filter((c) => c.reviewAction.staffAction === 'Accepted').length ?? 0
  const rejectedCount = panel?.cards.filter((c) => c.reviewAction.staffAction === 'Rejected').length ?? 0
  const reviewedCount = totalCount - pendingCount
  // Use backend-provided rate when available, else compute from local counts
  const displayAgreementPct =
    agreementRatePct !== null
      ? agreementRatePct
      : totalCount > 0
        ? Math.round((acceptedCount / totalCount) * 100)
        : 0

  return (
    <section className="code-verification-page" aria-labelledby="scr018-title">
      <DesktopRecommendedNotice
        heading="Desktop recommended."
        details="Code verification is desktop-optimized. Tablet mode supports limited review workflows."
      />

      <header className="cv-header">
        <div className="cv-header-left">
          <Link
            to={patientId ? `/staff/patients/${patientId}/360` : '/staff/dashboard'}
            className="cv-back-link"
          >
            ← Back to Patient 360°
          </Link>
          <h1 id="scr018-title" className="cv-title">
            AI Code Verification
          </h1>
        </div>
        <div className="cv-header-meta">
          <span className="cv-badge-ai" aria-label="AI model attribution">
            🤖 ClinicalNLP
          </span>
          {!isLoading && panel && (
            <span className="cv-review-progress" aria-live="polite">
              {reviewedCount} of {totalCount} reviewed
            </span>
          )}
        </div>
      </header>

      {/* Pipeline loading banner (AC-4) */}
      {loadingInProgress && (
        <div className="cv-banner cv-banner-info" role="status" aria-live="polite">
          AI pipeline is generating suggestions. Results appear as they complete.
        </div>
      )}

      {/* Error state */}
      {errorMessage && !isLoading && (
        <InlineAlert
          tone="critical"
          title="Unable to load code suggestions"
          message={errorMessage}
        />
      )}

      {isAiUnavailable && (
        <InlineAlert
          tone="warning"
          title="AI features temporarily unavailable"
          message="AI code suggestion panels are temporarily disabled. Continue with manual coding in Patient 360."
          ctaLabel="Open Patient 360"
          ctaHref={patientId ? `/staff/patients/${patientId}/360` : '/staff/dashboard'}
        />
      )}

      <div className="cv-layout staff-desktop-content">
        {/* Left: suggestion cards */}
        <div className="cv-cards-column">
          <div className="cv-cards-header">
            <h2 className="cv-cards-title">AI Code Suggestions</h2>
            {lowConfidenceCount > 0 && !isLoading && (
              <span className="cv-low-confidence-badge" role="status">
                ⚠ {lowConfidenceCount} low confidence
              </span>
            )}
          </div>

          {/* Skeleton loading state (UXR-501: within 200ms) */}
          {(isLoading || showSkeleton) && !panel && (
            <CodeSuggestionPanelSkeleton count={3} />
          )}

          {/* Manual coding required — no suggestions */}
          {!isLoading && panel?.manualCodingRequired && (
            <InlineAlert
              tone="warning"
              title="No code suggestions available"
              message="The AI pipeline did not produce suggestions for this patient. Manual coding is required."
            />
          )}

          {/* Trust-first card list (AC-1, AC-2, AC-3) */}
          {!isLoading && panel && !panel.manualCodingRequired && !isAiUnavailable && (
            <ul className="cv-card-list" aria-label="Code suggestion review cards">
              {panel.cards.map((card) => (
                <li key={card.suggestionId} className="cv-card-list-item">
                  <TrustFirstCodeSuggestionCard
                    card={card}
                    onExpandSnippet={handleExpandSnippet}
                    onAction={handleReviewAction}
                  />
                </li>
              ))}
            </ul>
          )}
        </div>

        {/* Right: session stats sidebar */}
        {panel && (
          <aside className="cv-sidebar" aria-label="Session statistics">
            <div className="cv-sidebar-card">
              <h2 className="cv-sidebar-card-title">Session agreement rate</h2>
              <div className="cv-agreement-meter">
                <span className="cv-agreement-value">
                  {displayAgreementPct}%
                </span>
                <span className="cv-agreement-label">Provider–AI agreement (this session)</span>
              </div>
              <div className="cv-stats-grid">
                <div className="cv-stat">
                  <span className="cv-stat-value cv-stat-accepted">{acceptedCount}</span>
                  <span className="cv-stat-label">Accepted</span>
                </div>
                <div className="cv-stat">
                  <span className="cv-stat-value cv-stat-rejected">{rejectedCount}</span>
                  <span className="cv-stat-label">Rejected</span>
                </div>
                <div className="cv-stat">
                  <span className="cv-stat-value cv-stat-pending">{pendingCount}</span>
                  <span className="cv-stat-label">Pending</span>
                </div>
              </div>
            </div>

            <div className="cv-sidebar-card">
              <h2 className="cv-sidebar-card-title">AI attribution</h2>
              <dl className="cv-attribution-list">
                <div className="cv-attribution-row">
                  <dt>NLP Engine</dt>
                  <dd>
                    <span className="cv-badge-ai">medspaCy + ClinicalBERT</span>
                  </dd>
                </div>
                <div className="cv-attribution-row">
                  <dt>Status</dt>
                  <dd>{loadingInProgress ? 'Processing…' : 'Complete'}</dd>
                </div>
              </dl>
              <p className="cv-advisory-note">
                ⚕️ All AI suggestions are advisory only. Clinical judgment of the licensed provider takes precedence.
              </p>
            </div>
          </aside>
        )}
      </div>

      {/* UXR-504: success toasts (bottom-right, self-dismissing) */}
      <ToastHost toasts={toasts} onDismiss={dismissToast} />
    </section>
  )
}
