import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { useLocation, useNavigate, useParams } from 'react-router-dom'
import AiChatThread from '../../components/intake/AiChatThread'
import ManualSwitchBanner from '../../components/intake/ManualSwitchBanner'
import { IntakeProvider, useIntakeContext } from '../../context/IntakeContext'
import { useAuthSession } from '../../context/AuthSessionContext'
import { useBookingContext } from '../../context/BookingContext'
import {
  extractConversation,
  submitIntake,
  switchIntakeToManual,
} from '../../services/conversationalIntakeApi'
import { getManualIntakeAvailability } from '../../services/manualIntakeApi'
import { useSystemHealth } from '../../state/systemHealthStore'
import type { ConversationalIntakeSession } from '../../types/conversationalIntake'
import '../../styles/accessibility.css'
import '../../components/intake/ai-intake.css'

function formatAppointmentMetadata(value: string | undefined, fallbackLabel: string): string {
  if (!value) {
    return fallbackLabel
  }

  return new Date(value).toLocaleDateString([], {
    month: 'short',
    day: 'numeric',
    year: 'numeric',
  })
}

function formatPatientDisplayName(firstName?: string, lastName?: string): string {
  const fullName = [firstName, lastName].filter(Boolean).join(' ').trim()
  return fullName || 'Patient'
}

function formatPatientInitials(firstName?: string, lastName?: string): string {
  const initials = `${firstName?.[0] ?? ''}${lastName?.[0] ?? ''}`.trim()
  return initials || 'PT'
}

function createConversationId(): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return `conv-${crypto.randomUUID()}`
  }

  return `conv-${Date.now()}-${Math.random().toString(16).slice(2, 10)}`
}

function buildInitialMessages(patientName: string, appointmentLabel: string, appointmentDateLabel: string): string[] {
  return [
    `👋 Hi ${patientName}! I'm your health intake assistant. I'll help you prepare for your ${appointmentLabel} on ${appointmentDateLabel}.`,
    'What is your primary reason for this visit today?',
  ]
}

function buildExtractionSummaryMessage(session: ConversationalIntakeSession): string {
  const extractedItems = [
    session.symptoms[0]?.originalValue ? `Chief complaint: ${session.symptoms[0].originalValue}` : null,
    session.history[0]?.originalValue ? `Medical history: ${session.history[0].originalValue}` : null,
    session.medications[0]?.originalValue ? `Medication: ${session.medications[0].originalValue}` : null,
    session.allergies[0]?.originalValue ? `Allergy: ${session.allergies[0].originalValue}` : null,
  ].filter((item): item is string => Boolean(item))

  const summaryItems = extractedItems.length > 0
    ? extractedItems
    : ['Health details captured from the conversation and ready for review.']

  return [
    `<p>Got it. Here's what I've captured so far:</p>`,
    '<p><strong>Extracted clinical data:</strong></p>',
    `<ul>${summaryItems.map((item) => `<li>${item}</li>`).join('')}</ul>`,
    '<p>Are you currently taking any medications or supplements?</p>',
  ].join('')
}

// â”€â”€ Inner page (requires IntakeContext) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

function AiConversationalIntakeInner() {
  const location = useLocation()
  const navigate = useNavigate()
  const { session: authSession, profileSnapshot } = useAuthSession()
  const { appointmentSummaries } = useBookingContext()
  const { showAiUnavailableBanner } = useSystemHealth()
  const {
    phase,
    chatMessages,
    session,
    isSubmitting,
    submitError,
    appointmentId,
    addPatientMessage,
    beginExtraction,
    setExtractionResult,
    beginSubmit,
    setSubmitSuccess,
    setSubmitError,
    setIntakeMode,
  } = useIntakeContext()

  const [inputText, setInputText] = useState('')
  const [isSwitchingManual, setIsSwitchingManual] = useState(false)
  const [patientMessages, setPatientMessages] = useState<string[]>([])
  const conversationIdRef = useRef<string>(createConversationId())
  const [availabilityWarning, setAvailabilityWarning] = useState<string | null>(
    (location.state as { availabilityWarning?: string } | null)?.availabilityWarning ?? null,
  )
  const isTyping = phase === 'extracting'
  const textareaRef = useRef<HTMLTextAreaElement>(null)
  const appointmentSummary = useMemo(
    () => appointmentSummaries.find((item) => item.appointmentId === appointmentId) ?? null,
    [appointmentId, appointmentSummaries],
  )
  const appointmentLabel = appointmentSummary?.appointmentTypeLabel ?? 'General Check-up'
  const appointmentDateLabel = formatAppointmentMetadata(
    appointmentSummary?.slotStartDateTimeUtc,
    'Jan 22, 2026',
  )
  const patientName = formatPatientDisplayName(profileSnapshot?.firstName, profileSnapshot?.lastName)
  const patientInitials = formatPatientInitials(profileSnapshot?.firstName, profileSnapshot?.lastName)

  // Auto-resize textarea on input
  useEffect(() => {
    if (!appointmentId) {
      return
    }

    // Keep a stable conversation correlation id per appointment during this page session.
    conversationIdRef.current = createConversationId()
    setPatientMessages([])
  }, [appointmentId])

  useEffect(() => {
    const el = textareaRef.current
    if (!el) return
    el.style.height = 'auto'
    el.style.height = `${Math.min(el.scrollHeight, 120)}px`
  }, [inputText])

  const handleSend = useCallback(async () => {
    const text = inputText.trim()
    if (!text) return

    const nextPatientMessages = [...patientMessages, text]

    addPatientMessage(text)
    setPatientMessages(nextPatientMessages)
    setInputText('')

    if (!authSession?.accessToken || !appointmentId) {
      return
    }

    beginExtraction()

    const result = await extractConversation(authSession.accessToken, appointmentId, {
      patientMessages: nextPatientMessages,
      conversationId: conversationIdRef.current,
    })

    if (!result.ok) {
      setExtractionResult('ai_unavailable', result.error.message, null, true)
      return
    }

    const nextMessage =
      result.data.status === 'ok' && result.data.session
        ? buildExtractionSummaryMessage(result.data.session)
        : result.data.message

    setExtractionResult(
      result.data.status,
      nextMessage,
      result.data.session,
      result.data.showManualFormCta,
    )
  }, [
    inputText,
    patientMessages,
    addPatientMessage,
    authSession?.accessToken,
    appointmentId,
    beginExtraction,
    setExtractionResult,
  ])

  const handleKeyDown = useCallback(
    (e: React.KeyboardEvent<HTMLTextAreaElement>) => {
      if (e.key === 'Enter' && !e.shiftKey) {
        e.preventDefault()
        handleSend()
      }
    },
    [handleSend],
  )

  const handleSubmit = useCallback(async () => {
    if (!authSession?.accessToken || !appointmentId) return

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
    beginSubmit,
    setSubmitSuccess,
    setSubmitError,
  ])

  const handleSwitchToManual = useCallback(async () => {
    if (!appointmentId) {
      navigate('/patient/intake')
      return
    }

    if (!authSession?.accessToken) {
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
      if (!showAiUnavailableBanner) {
        setAvailabilityWarning(null)
      }
      return
    }

    setAvailabilityWarning('AI features are currently degraded. You can continue in AI Chat and switch to manual anytime.')
  }, [
    appointmentId,
    phase,
    showAiUnavailableBanner,
  ])

  useEffect(() => {
    if (!authSession?.accessToken || !appointmentId) {
      return
    }

    let isMounted = true

    async function checkAvailability() {
      const result = await getManualIntakeAvailability(authSession.accessToken, appointmentId)
      if (!isMounted) {
        return
      }

      if (!result.ok) {
        setAvailabilityWarning('Could not verify AI availability right now. Continuing in AI Chat mode.')
        return
      }

      if (!result.data.isAiAvailable || result.data.activeMode === 'manual') {
        setAvailabilityWarning(
          result.data.message ??
            'AI assistant may be limited right now. You can continue in AI Chat or switch to manual form.',
        )
        return
      }

      setAvailabilityWarning(null)
    }

    void checkAvailability()

    return () => {
      isMounted = false
    }
  }, [authSession?.accessToken, appointmentId])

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
          <p>{`${appointmentLabel} · ${appointmentDateLabel}`}</p>
        </div>
        <div className="ai-intake-header-actions">
          <div role="group" aria-label="Intake method" className="intake-mode-toggle">
          <button
            type="button"
            className="intake-mode-btn active"
            aria-pressed={true}
          >
            AI Chat
          </button>
          <button
            type="button"
            className="intake-mode-btn"
            aria-pressed={false}
            onClick={handleSwitchToManual}
          >
            Manual Form
          </button>
          </div>
          <span className="ai-intake-role-badge">Patient</span>
          <div className="ai-intake-avatar" aria-hidden={true}>{patientInitials}</div>
        </div>
      </header>

      {/* â”€â”€â”€ Fallback banner (AC-5, UXR-603) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€ */}
      {availabilityWarning && phase !== 'fallback' && (
        <div className="manual-switch-banner auto-activated" role="status" aria-live="polite">
          <div className="manual-switch-banner-copy">
            <strong>AI availability warning</strong>
            <p>{availabilityWarning}</p>
          </div>
        </div>
      )}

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

        {/* â”€â”€â”€ Chat input bar (hidden after extraction) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€ */}
        {phase !== 'submitted' && phase !== 'fallback' && (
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
              onClick={() => {
                void handleSend()
              }}
              disabled={!inputText.trim() || phase === 'extracting'}
              aria-label="Send message"
            >
              ➤
            </button>
          </div>
        )}
      </div>

      {/* â”€â”€â”€ Footer submit bar (AC-4) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€ */}
      {phase !== 'submitted' && (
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
              onClick={() => {
                void handleSubmit()
              }}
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
  const { appointmentSummaries } = useBookingContext()
  const { profileSnapshot } = useAuthSession()

  const appointmentSummary = useMemo(
    () => appointmentSummaries.find((item) => item.appointmentId === appointmentId) ?? null,
    [appointmentId, appointmentSummaries],
  )
  const appointmentLabel = appointmentSummary?.appointmentTypeLabel ?? 'General Check-up'
  const appointmentDateLabel = formatAppointmentMetadata(
    appointmentSummary?.slotStartDateTimeUtc,
    'January 22nd',
  )
  const patientName = formatPatientDisplayName(profileSnapshot?.firstName, profileSnapshot?.lastName)
  const initialMessages = useMemo(
    () => buildInitialMessages(patientName, appointmentLabel, appointmentDateLabel),
    [appointmentDateLabel, appointmentLabel, patientName],
  )

  if (!appointmentId) {
    return (
      <div style={{ padding: '2rem', color: 'var(--color-semantic-critical)' }} role="alert">
        Appointment ID is required to start intake.
      </div>
    )
  }

  return (
    <IntakeProvider appointmentId={appointmentId} initialMessages={initialMessages}>
      <AiConversationalIntakeInner />
    </IntakeProvider>
  )
}

