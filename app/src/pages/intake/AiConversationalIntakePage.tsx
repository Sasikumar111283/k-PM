import { useCallback, useEffect, useRef, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import AiChatThread from '../../components/intake/AiChatThread'
import ConfirmedItemCard from '../../components/intake/ConfirmedItemCard'
import ManualSwitchBanner from '../../components/intake/ManualSwitchBanner'
import { IntakeProvider, useIntakeContext } from '../../context/IntakeContext'
import { useAuthSession } from '../../context/AuthSessionContext'
import {
  applyIntakeDecisions,
  extractConversation,
  submitIntake,
  switchIntakeToManual,
} from '../../services/conversationalIntakeApi'
import { getManualIntakeAvailability } from '../../services/manualIntakeApi'
import { useSystemHealth } from '../../state/systemHealthStore'
import type { ConfirmedIntakeItem, IntakeItemCategory } from '../../types/conversationalIntake'
import '../../styles/accessibility.css'
import '../../components/intake/ai-intake.css'

// â”€â”€ Confirmation section â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

function CategorySection({
  label,
  items,
  category,
}: {
  label: string
  items: ConfirmedIntakeItem[]
  category: IntakeItemCategory
}) {
  const { updateItemDecision } = useIntakeContext()

  if (items.length === 0) return null

  return (
    <div className="ai-confirmation-category">
      <div className="ai-confirmation-category-label">{label}</div>
      <div role="list">
        {items.map((item) => (
          <ConfirmedItemCard
            key={item.itemKey}
            item={item}
            category={category}
            onDecision={updateItemDecision}
          />
        ))}
      </div>
    </div>
  )
}

// â”€â”€ Inner page (requires IntakeContext) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

function AiConversationalIntakeInner() {
  const navigate = useNavigate()
  const { session: authSession } = useAuthSession()
  const { showAiUnavailableBanner } = useSystemHealth()
  const {
    phase,
    chatMessages,
    session,
    showManualCta,
    extractionStatus,
    isSubmitting,
    submitError,
    appointmentId,
    addPatientMessage,
    beginExtraction,
    setExtractionResult,
    setSession,
    beginSubmit,
    setSubmitSuccess,
    setSubmitError,
    setManualFallback,
    setIntakeMode,
  } = useIntakeContext()

  const [inputText, setInputText] = useState('')
  const [isSwitchingManual, setIsSwitchingManual] = useState(false)
  const [patientMessages, setPatientMessages] = useState<string[]>([])
  const isTyping = phase === 'extracting'
  const textareaRef = useRef<HTMLTextAreaElement>(null)

  // Auto-resize textarea on input
  useEffect(() => {
    const el = textareaRef.current
    if (!el) return
    el.style.height = 'auto'
    el.style.height = `${Math.min(el.scrollHeight, 120)}px`
  }, [inputText])

  const handleSend = useCallback(() => {
    const text = inputText.trim()
    if (!text) return
    addPatientMessage(text)
    setPatientMessages((prev) => [...prev, text])
    setInputText('')
  }, [inputText, addPatientMessage])

  const handleKeyDown = useCallback(
    (e: React.KeyboardEvent<HTMLTextAreaElement>) => {
      if (e.key === 'Enter' && !e.shiftKey) {
        e.preventDefault()
        handleSend()
      }
    },
    [handleSend],
  )

  const handleExtract = useCallback(async () => {
    if (!authSession?.accessToken || !appointmentId || patientMessages.length === 0) return

    beginExtraction()

    const result = await extractConversation(authSession.accessToken, appointmentId, {
      patientMessages,
      conversationId: `conv-${appointmentId}`,
    })

    if (!result.ok) {
      setExtractionResult('ai_unavailable', result.error.message, null, true)
      return
    }

    setExtractionResult(
      result.data.status,
      result.data.message,
      result.data.session,
      result.data.showManualFormCta,
    )
  }, [
    authSession?.accessToken,
    appointmentId,
    patientMessages,
    beginExtraction,
    setExtractionResult,
  ])

  const handleApplyDecisions = useCallback(async () => {
    if (!authSession?.accessToken || !appointmentId || !session) return

    const allItems = [
      ...session.symptoms.map((i) => ({ ...i, category: 'symptoms' as IntakeItemCategory })),
      ...session.medications.map((i) => ({ ...i, category: 'medications' as IntakeItemCategory })),
      ...session.allergies.map((i) => ({ ...i, category: 'allergies' as IntakeItemCategory })),
      ...session.history.map((i) => ({ ...i, category: 'history' as IntakeItemCategory })),
    ]

    const result = await applyIntakeDecisions(authSession.accessToken, appointmentId, {
      decisions: allItems.map((item) => ({
        itemKey: item.itemKey,
        category: item.category,
        isAccepted: item.isAccepted,
        correctedValue: item.correctedValue,
      })),
    })

    if (result.ok) {
      setSession(result.data)
    }
  }, [authSession?.accessToken, appointmentId, session, setSession])

  const handleSubmit = useCallback(async () => {
    if (!authSession?.accessToken || !appointmentId) return

    // Sync decisions to backend first, then submit
    await handleApplyDecisions()

    beginSubmit()

    const result = await submitIntake(authSession.accessToken, appointmentId)

    if (!result.ok) {
      setSubmitError(result.error.message)
      return
    }

    setSubmitSuccess()
  }, [
    authSession?.accessToken,
    appointmentId,
    handleApplyDecisions,
    beginSubmit,
    setSubmitSuccess,
    setSubmitError,
  ])

  const handleSwitchToManual = useCallback(async () => {
    if (!authSession?.accessToken || !appointmentId) {
      navigate(`/patient/intake/${appointmentId}/manual`)
      return
    }

    setIsSwitchingManual(true)
    setIntakeMode('manual')

    await switchIntakeToManual(authSession.accessToken, appointmentId)
    // Navigate regardless of API result â€” preserving already-confirmed data (AC-5)
    navigate(`/patient/intake/${appointmentId}/manual`)
  }, [authSession?.accessToken, appointmentId, navigate, setIntakeMode])

  useEffect(() => {
    if (!appointmentId || !showAiUnavailableBanner || phase === 'submitted') {
      return
    }

    setManualFallback('AI features temporarily unavailable. Redirecting to manual intake.')
    setIntakeMode('manual')
    navigate(`/patient/intake/${appointmentId}/manual`, { replace: true })
  }, [appointmentId, navigate, phase, setIntakeMode, setManualFallback, showAiUnavailableBanner])

  useEffect(() => {
    if (!authSession?.accessToken || !appointmentId) {
      return
    }

    let isMounted = true

    async function checkAvailability() {
      const result = await getManualIntakeAvailability(authSession.accessToken, appointmentId)
      if (!isMounted || !result.ok) {
        return
      }

      if (!result.data.isAiAvailable || result.data.activeMode === 'manual') {
        setIntakeMode('manual')
        navigate(`/patient/intake/${appointmentId}/manual`, { replace: true })
      }
    }

    void checkAvailability()

    return () => {
      isMounted = false
    }
  }, [authSession?.accessToken, appointmentId, navigate, setIntakeMode])

  const hasPatientMessages = patientMessages.length > 0
  const canExtract = hasPatientMessages && phase === 'chat'

  const acceptedCount = session
    ? [...session.symptoms, ...session.medications, ...session.allergies, ...session.history].filter(
        (i) => i.isAccepted,
      ).length
    : 0

  const totalItems = session
    ? session.symptoms.length +
      session.medications.length +
      session.allergies.length +
      session.history.length
    : 0

  // â”€â”€â”€ Success state â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

  if (phase === 'submitted') {
    return (
      <div className="ai-intake-page">
        <div className="ai-intake-success" role="status">
          <div style={{ fontSize: '3rem' }}>âœ…</div>
          <h2>Intake submitted</h2>
          <p>Your health information has been saved for your upcoming appointment.</p>
          <button
            type="button"
            className="ai-intake-submit-btn"
            onClick={() => navigate('/patient/appointments')}
          >
            Return to My Appointments
          </button>
        </div>
      </div>
    )
  }

  return (
    <div className="ai-intake-page">
      {/* â”€â”€â”€ Header with AI/Manual toggle (UXR-102) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€ */}
      <header className="ai-intake-header">
        <div className="ai-intake-header-info">
          <h1>Health Intake</h1>
          <p>AI Conversational Mode â€” SCR-008</p>
        </div>
        <div
          role="group"
          aria-label="Intake method"
          className="intake-mode-toggle"
        >
          <button
            type="button"
            className="intake-mode-btn active"
            aria-pressed={true}
          >
            ðŸ¤– AI Chat
          </button>
          <button
            type="button"
            className="intake-mode-btn"
            aria-pressed={false}
            onClick={handleSwitchToManual}
          >
            ðŸ“ Manual Form
          </button>
        </div>
      </header>

      {/* â”€â”€â”€ Persistent manual switch banner (UXR-102) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€ */}
      {phase !== 'submitted' && phase !== 'fallback' && (
        <ManualSwitchBanner
          appointmentId={appointmentId ?? ''}
          onSwitch={handleSwitchToManual}
          isLoading={isSwitchingManual}
          variant="persistent"
        />
      )}

      {/* â”€â”€â”€ Fallback banner (AC-5, UXR-603) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€ */}
      {phase === 'fallback' && (
        <ManualSwitchBanner
          appointmentId={appointmentId ?? ''}
          onSwitch={handleSwitchToManual}
          isLoading={isSwitchingManual}
          variant="fallback"
        />
      )}

      {/* â”€â”€â”€ Chat thread â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€ */}
      <div className="ai-chat-container">
        <AiChatThread messages={chatMessages} isTyping={isTyping} />

        {/* â”€â”€â”€ Confirmation cards (shown alongside chat after extraction) â”€â”€â”€â”€â”€â”€ */}
        {phase === 'confirming' && session && (
          <section
            className="ai-confirmation-section"
            aria-label="Confirm extracted health information"
          >
            <h2>
              Review AI suggestions ({acceptedCount}/{totalItems} confirmed)
            </h2>
            <CategorySection label="Symptoms" items={session.symptoms} category="symptoms" />
            <CategorySection label="Medications" items={session.medications} category="medications" />
            <CategorySection label="Allergies" items={session.allergies} category="allergies" />
            <CategorySection label="Medical History" items={session.history} category="history" />
          </section>
        )}

        {/* â”€â”€â”€ Chat input bar (hidden after extraction) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€ */}
        {(phase === 'chat' || phase === 'fallback') && (
          <div className="ai-chat-input-bar">
            <label htmlFor="ai-chat-input" className="sr-only">
              Type your response
            </label>
            <textarea
              id="ai-chat-input"
              ref={textareaRef}
              className="ai-chat-textarea"
              placeholder="Type your responseâ€¦ (Enter to send)"
              rows={1}
              value={inputText}
              onChange={(e) => setInputText(e.target.value)}
              onKeyDown={handleKeyDown}
              disabled={phase === 'fallback'}
              aria-label="Type your response"
              autoComplete="off"
            />
            <button
              type="button"
              className="ai-chat-send-btn"
              onClick={handleSend}
              disabled={!inputText.trim() || phase === 'fallback'}
              aria-label="Send message"
            >
              âž¤
            </button>
          </div>
        )}

        {/* â”€â”€â”€ Extract CTA â€” appears once patient has sent messages (AC-6) â”€â”€â”€ */}
        {canExtract && (
          <div className="ai-extract-cta-bar">
            <p>
              {patientMessages.length} message{patientMessages.length !== 1 ? 's' : ''} entered.
              Ready to extract your health information?
            </p>
            <button
              type="button"
              className="ai-extract-btn"
              onClick={handleExtract}
              disabled={phase === 'extracting'}
              aria-busy={phase === 'extracting'}
            >
              {phase === 'extracting' ? 'Analyzingâ€¦' : 'ðŸ¤– Get AI Suggestions'}
            </button>
          </div>
        )}
      </div>

      {/* â”€â”€â”€ Footer submit bar (AC-4) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€ */}
      {phase === 'confirming' && (
        <footer className="ai-intake-footer">
          {submitError && (
            <p className="ai-intake-submit-error" role="alert">
              {submitError}
            </p>
          )}
          <div style={{ marginLeft: 'auto', display: 'flex', gap: '0.75rem', alignItems: 'center' }}>
            {acceptedCount === 0 && (
              <span style={{ fontSize: '0.875rem', color: 'var(--color-neutral-500)' }}>
                Accept at least one item to submit
              </span>
            )}
            <button
              type="button"
              className="ai-intake-submit-btn"
              onClick={handleSubmit}
              disabled={isSubmitting || acceptedCount === 0}
              aria-busy={isSubmitting}
            >
              {isSubmitting ? 'Savingâ€¦' : 'Save intake & return to appointments'}
            </button>
          </div>
        </footer>
      )}
    </div>
  )
}

// â”€â”€ Page wrapper with context provider â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

/**
 * SCR-008 â€” AI Conversational Intake Page
 *
 * Default intake experience for UC-004. Consumes AI extraction (task_001)
 * and confirmation persistence APIs (task_002).
 */
export default function AiConversationalIntakePage() {
  const { appointmentId } = useParams<{ appointmentId: string }>()

  if (!appointmentId) {
    return (
      <div style={{ padding: '2rem', color: 'var(--color-semantic-critical)' }} role="alert">
        Appointment ID is required to start intake.
      </div>
    )
  }

  return (
    <IntakeProvider appointmentId={appointmentId}>
      <AiConversationalIntakeInner />
    </IntakeProvider>
  )
}

