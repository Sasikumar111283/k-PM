import { useState } from 'react'
import type { CodeSuggestionReviewActionState } from '../../types/clinicalCodeSuggestion'
import SubstituteCodeInput from './SubstituteCodeInput'
import RejectReasonInput from './RejectReasonInput'
import styles from './CodeSuggestionActionGroup.module.css'

type ActiveFlow = 'none' | 'substitute' | 'reject'

interface CodeSuggestionActionGroupProps {
  action: CodeSuggestionReviewActionState
  codeValue: string
  /** Must be true before action controls are rendered (UXR-103: citation-first gating). */
  citationLoaded: boolean
  /** Called when staff submits an action. Parent handles API call + state update. */
  onAction: (
    action: 'Accepted' | 'Rejected' | 'Substituted',
    substituteCode?: string,
    rejectReason?: string,
  ) => Promise<void>
}

/**
 * Accept / Reject / Substitute action controls for SCR-018 (UXR-103, UXR-504, UXR-205 / us_044).
 * Rendered ONLY after citationLoaded = true — prevents action buttons appearing
 * before staff has seen the trust-first citation evidence.
 *
 * States:
 * - pending + no flow open: shows 3 action buttons
 * - pending + reject flow:  shows RejectReasonInput inline
 * - pending + substitute:   shows SubstituteCodeInput inline
 * - isSubmitting:           buttons disabled, active button shows "Saving…"
 * - non-pending:            read-only ReviewedStatus chip (UXR-205 color semantics)
 */
export default function CodeSuggestionActionGroup({
  action,
  codeValue,
  citationLoaded,
  onAction,
}: CodeSuggestionActionGroupProps) {
  const [activeFlow, setActiveFlow] = useState<ActiveFlow>('none')
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [actionError, setActionError] = useState<string | null>(null)

  // Gate: action controls must not be visible until citation section is ready (UXR-103, AC-1).
  if (!citationLoaded) {
    return null
  }

  if (!action.isPending) {
    return <ReviewedStatus action={action} />
  }

  async function handleAccept() {
    setActionError(null)
    setIsSubmitting(true)
    try {
      await onAction('Accepted')
    } catch {
      setActionError('Accept failed. Please try again.')
    } finally {
      setIsSubmitting(false)
    }
  }

  async function handleRejectConfirm(reason: string | undefined) {
    setActionError(null)
    setIsSubmitting(true)
    try {
      await onAction('Rejected', undefined, reason)
      setActiveFlow('none')
    } catch {
      setActionError('Reject failed. Please try again.')
      setIsSubmitting(false)
    }
  }

  async function handleSubstituteConfirm(substituteCode: string) {
    setActionError(null)
    setIsSubmitting(true)
    try {
      await onAction('Substituted', substituteCode, undefined)
      setActiveFlow('none')
    } catch {
      setActionError('Substitute failed. Please try again.')
      setIsSubmitting(false)
    }
  }

  return (
    <div className={styles['action-section']}>
      {/* Primary action buttons — always visible in pending state unless a sub-flow is open */}
      {activeFlow === 'none' && (
        <div className={styles['action-group']} role="group" aria-label={`Review actions for ${codeValue}`}>
          <button
            type="button"
            className={`${styles['action-btn']} ${styles['btn-accept']}`}
            aria-label={`Accept code ${codeValue}`}
            disabled={isSubmitting}
            aria-busy={isSubmitting}
            onClick={handleAccept}
          >
            {isSubmitting ? 'Saving…' : '✓ Accept'}
          </button>
          <button
            type="button"
            className={`${styles['action-btn']} ${styles['btn-reject']}`}
            aria-label={`Reject code ${codeValue}`}
            disabled={isSubmitting}
            onClick={() => setActiveFlow('reject')}
          >
            ✕ Reject
          </button>
          <button
            type="button"
            className={`${styles['action-btn']} ${styles['btn-substitute']}`}
            aria-label={`Suggest alternative for ${codeValue}`}
            disabled={isSubmitting}
            onClick={() => setActiveFlow('substitute')}
          >
            ⇄ Substitute
          </button>
        </div>
      )}

      {/* Reject reason inline form */}
      {activeFlow === 'reject' && (
        <RejectReasonInput
          codeValue={codeValue}
          isSubmitting={isSubmitting}
          onConfirm={handleRejectConfirm}
          onCancel={() => { setActiveFlow('none'); setActionError(null) }}
        />
      )}

      {/* Substitute code inline form */}
      {activeFlow === 'substitute' && (
        <SubstituteCodeInput
          originalCode={codeValue}
          isSubmitting={isSubmitting}
          onConfirm={handleSubstituteConfirm}
          onCancel={() => { setActiveFlow('none'); setActionError(null) }}
        />
      )}

      {/* Persistent inline error banner (UXR-504: errors stay until dismissed) */}
      {actionError && (
        <div className={styles['action-error']} role="alert">
          <span>{actionError}</span>
          <button
            type="button"
            className={styles['error-dismiss']}
            aria-label="Dismiss error"
            onClick={() => setActionError(null)}
          >
            ×
          </button>
        </div>
      )}
    </div>
  )
}

function ReviewedStatus({ action }: { action: CodeSuggestionReviewActionState }) {
  const statusLabel: Record<string, string> = {
    Accepted: 'Accepted',
    Rejected: 'Rejected',
    Substituted: `Substituted → ${action.staffSubstituteCode ?? ''}`,
  }

  const label = statusLabel[action.staffAction] ?? action.staffAction

  return (
    <div className={styles['reviewed-status']}>
      <span className={`${styles['status-chip']} ${styles[`chip-${action.staffAction.toLowerCase()}`]}`}>
        {action.staffAction === 'Accepted' ? '✓' : action.staffAction === 'Rejected' ? '✕' : '⇄'} {label}
      </span>
      {action.reviewedBy && action.reviewedAt && (
        <span className={styles['reviewed-by']}>
          {action.staffAction === 'Accepted' ? 'Accepted by ' : 'Reviewed by '}
          {action.reviewedBy} ·{' '}
          {new Date(action.reviewedAt).toLocaleTimeString(undefined, {
            hour: 'numeric',
            minute: '2-digit',
          })}
        </span>
      )}
    </div>
  )
}
