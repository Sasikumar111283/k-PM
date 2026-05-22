import { useCallback, useEffect, useState } from 'react'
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
import { useMinimumSkeletonDisplay } from '../../hooks/useMinimumSkeletonDisplay'
import { useSystemHealth } from '../../state/systemHealthStore'
import '../../styles/accessibility.css'
import './code-verification.css'

let toastCounter = 0
function nextToastId() {
  toastCounter += 1
  return `toast-${toastCounter}`
}

const SCR018FallbackPanel: CodeSuggestionReviewPanelResponse = {
  patientId: 'figma-demo-patient',
  patientName: 'Sarah Johnson',
  totalCount: 5,
  pendingCount: 2,
  lowConfidenceCount: 1,
  manualCodingRequired: false,
  suggestionsLoadingInProgress: false,
  elapsedMs: 0,
  processingRunTimestamp: '2026-01-22T09:08:00Z',
  sourceDocumentCount: 3,
  cards: [
    {
      suggestionId: 'figma-e11-9',
      patientId: 'figma-demo-patient',
      codeType: 'ICD10',
      codeValue: 'E11.9',
      codeDescription: 'Type 2 diabetes mellitus without complications',
      confidenceScore: 0.91,
      isLowConfidence: false,
      citation: {
        sourceDocumentId: 'prior-visit-summary-pdf',
        sourceReference: 'prior_visit_summary.pdf · Page 2',
        isSourceAvailable: true,
        snippetPreview:
          '"Patient has a longstanding diagnosis of Type 2 diabetes, managed with Metformin 500mg twice daily. HbA1c 7.2% at last check (Q3 2025)."',
        snippetHasMore: false,
        fullSnippetLength: 0,
        fullSnippetEndpoint: null,
      },
      reviewAction: {
        staffAction: 'Pending',
        isPending: true,
        staffSubstituteCode: null,
        reviewedBy: null,
        reviewedAt: null,
      },
      suggestionsLoadingInProgress: false,
      suggestedAt: '2026-01-22T09:08:00Z',
      processingRunId: 'figma-demo-run',
    },
    {
      suggestionId: 'figma-r51-9',
      patientId: 'figma-demo-patient',
      codeType: 'ICD10',
      codeValue: 'R51.9',
      codeDescription: 'Headache, unspecified',
      confidenceScore: 0.87,
      isLowConfidence: false,
      citation: {
        sourceDocumentId: 'intake-chief-complaint',
        sourceReference: 'Intake form · Chief complaint',
        isSourceAvailable: true,
        snippetPreview:
          '"Patient reports occasional headaches for ~2 weeks, severity 6/10, worse in evenings."',
        snippetHasMore: false,
        fullSnippetLength: 0,
        fullSnippetEndpoint: null,
      },
      reviewAction: {
        staffAction: 'Accepted',
        isPending: false,
        staffSubstituteCode: null,
        reviewedBy: 'Dr. M. Chen',
        reviewedAt: '2026-01-22T09:12:00Z',
      },
      suggestionsLoadingInProgress: false,
      suggestedAt: '2026-01-22T09:08:00Z',
      processingRunId: 'figma-demo-run',
    },
    {
      suggestionId: 'figma-r53-83',
      patientId: 'figma-demo-patient',
      codeType: 'ICD10',
      codeValue: 'R53.83',
      codeDescription: 'Other fatigue',
      confidenceScore: 0.62,
      isLowConfidence: true,
      citation: {
        sourceDocumentId: 'intake-symptom-narrative',
        sourceReference: 'Intake form · Symptom narrative',
        isSourceAvailable: true,
        snippetPreview:
          '"Patient describes persistent tiredness throughout the day, not relieved by rest."',
        snippetHasMore: false,
        fullSnippetLength: 0,
        fullSnippetEndpoint: null,
      },
      reviewAction: {
        staffAction: 'Pending',
        isPending: true,
        staffSubstituteCode: null,
        reviewedBy: null,
        reviewedAt: null,
      },
      suggestionsLoadingInProgress: false,
      suggestedAt: '2026-01-22T09:08:00Z',
      processingRunId: 'figma-demo-run',
    },
  ],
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
  const [errorMessage, setErrorMessage] = useState<string | null>(null)
  const [agreementRatePct, setAgreementRatePct] = useState<number | null>(null)
  const [toasts, setToasts] = useState<ToastItem[]>([])
  const showSkeleton = useMinimumSkeletonDisplay(isLoading)

  function pushToast(message: string, tone: ToastItem['tone']) {
    setToasts((prev) => [...prev, { id: nextToastId(), message, tone }])
  }

  function dismissToast(id: string) {
    setToasts((prev) => prev.filter((t) => t.id !== id))
  }

  useEffect(() => {
    if (!session?.accessToken) {
      return
    }

    if (isAiUnavailable) {
      setIsLoading(false)
      setPanel(null)
      setErrorMessage(null)
      return
    }

    if (!patientId) {
      setIsLoading(false)
      setPanel(SCR018FallbackPanel)
      setAgreementRatePct(60)
      setErrorMessage(null)
      return
    }

    setIsLoading(true)
    setErrorMessage(null)

    void getCodeSuggestionReviewCards(session.accessToken, patientId).then((result) => {
      setIsLoading(false)

      if (result.ok) {
        setPanel(result.data)
      } else {
        setErrorMessage(result.error.message)
      }
    })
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
            to={patientId ? `/staff/patients/${patientId}/360` : '/staff/patient-360'}
            className="cv-back-link"
          >
            ← Back to 360°
          </Link>
          <h1 id="scr018-title" className="cv-title">
            Code Verification — {panel?.patientName || 'Patient'}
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
          {showSkeleton && !panel && (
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
                  <dt>Model</dt>
                  <dd>en_core_sci_lg</dd>
                </div>
                <div className="cv-attribution-row">
                  <dt>Run time</dt>
                  <dd>{panel?.processingRunTimestamp ? new Date(panel.processingRunTimestamp).toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' }) + ' · ' + new Date(panel.processingRunTimestamp).toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit' }) : 'Jan 22, 2026 · 9:08 AM'}</dd>
                </div>
                <div className="cv-attribution-row">
                  <dt>Document count</dt>
                  <dd>{panel?.sourceDocumentCount || 3} files processed</dd>
                </div>
              </dl>
              <p className="cv-advisory-note">
                ⚕️ All AI suggestions are advisory only. Clinical judgment of the licensed provider takes precedence.
              </p>
            </div>

            <div className="cv-sidebar-card">
              <h2 className="cv-sidebar-card-title">CPT codes</h2>
              <p className="cv-cpt-description">Procedure codes suggested based on appointment type.</p>
              <div className="cv-cpt-code-card">
                <div className="cv-cpt-header">
                  <div>
                    <code className="cv-cpt-code">99213</code>
                    <span className="cv-cpt-badge">✓ Accepted</span>
                  </div>
                  <div className="cv-cpt-description-text">Office/outpatient visit, established, moderate complexity</div>
                </div>
                <div className="cv-cpt-body">
                  <blockquote className="cv-source-citation">
                    <div className="cv-source-meta">Source: Appointment type — General Check-up, 45 min</div>
                    <div className="cv-source-snippet">"Moderate medical decision making; established patient."</div>
                  </blockquote>
                </div>
              </div>
            </div>
          </aside>
        )}
      </div>

      {/* UXR-504: success toasts (bottom-right, self-dismissing) */}
      <ToastHost toasts={toasts} onDismiss={dismissToast} />
    </section>
  )
}
