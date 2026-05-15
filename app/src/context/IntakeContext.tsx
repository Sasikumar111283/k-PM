import { createContext, useCallback, useContext, useState } from 'react'
import type { ReactNode } from 'react'
import type {
  AiExtractionStatus,
  ChatMessage,
  ConfirmedIntakeItem,
  ConversationalIntakeSession,
  IntakeItemCategory,
} from '../types/conversationalIntake'
import type { ManualIntakeFormData } from '../types/manualIntake'

// ─── State shape ──────────────────────────────────────────────────────────────

type IntakePhase =
  | 'chat'         // patient is typing in the chat
  | 'extracting'   // AI is processing the conversation (typing indicator visible)
  | 'confirming'   // confirmation cards are shown
  | 'submitting'   // final submit in progress
  | 'submitted'    // intake saved successfully
  | 'fallback'     // AI failure / timeout / manual_fallback

type IntakeMode = 'ai' | 'manual'

interface IntakeContextValue {
  phase: IntakePhase
  intakeMode: IntakeMode
  chatMessages: ChatMessage[]
  session: ConversationalIntakeSession | null
  manualDraft: ManualIntakeFormData
  extractionStatus: AiExtractionStatus | null
  fallbackMessage: string | null
  showManualCta: boolean
  isSubmitting: boolean
  submitError: string | null
  appointmentId: string | null

  // Chat
  addPatientMessage: (text: string) => void
  addAiMessage: (text: string) => void

  // Extraction
  beginExtraction: () => void
  setExtractionResult: (
    status: AiExtractionStatus,
    message: string,
    session: ConversationalIntakeSession | null,
    showManualCta: boolean,
  ) => void

  // Confirmation
  updateItemDecision: (
    category: IntakeItemCategory,
    itemKey: string,
    isAccepted: boolean,
    correctedValue: string | null,
  ) => void
  setSession: (session: ConversationalIntakeSession) => void

  // Submit
  beginSubmit: () => void
  setSubmitSuccess: () => void
  setSubmitError: (message: string) => void

  // Manual switch
  setManualFallback: (message?: string) => void
  setIntakeMode: (mode: IntakeMode) => void
  setManualDraftField: (field: keyof ManualIntakeFormData, value: string) => void
  setManualDraft: (next: ManualIntakeFormData) => void
  clearManualDraft: () => void
}

// ─── Context ──────────────────────────────────────────────────────────────────

const IntakeContext = createContext<IntakeContextValue | undefined>(undefined)

function makeId(): string {
  return `${Date.now()}-${Math.random().toString(16).slice(2, 8)}`
}

function makeAiMessage(text: string): ChatMessage {
  return { id: makeId(), role: 'ai', text, timestamp: new Date() }
}

function makePatientMessage(text: string): ChatMessage {
  return { id: makeId(), role: 'patient', text, timestamp: new Date() }
}

const emptyManualDraft: ManualIntakeFormData = {
  medicalHistory: '',
  medications: '',
  allergies: '',
  symptoms: '',
  vitals: '',
}

// ─── Provider ─────────────────────────────────────────────────────────────────

export function IntakeProvider({
  appointmentId,
  initialMessages,
  children,
}: {
  appointmentId: string
  initialMessages?: string[]
  children: ReactNode
}) {
  const seededMessages = initialMessages?.length
    ? initialMessages.map((message) => makeAiMessage(message))
    : [
        makeAiMessage(
          "👋 Hi! I'm your health intake assistant. I'll help you prepare for your upcoming appointment. " +
            'Please describe your main reason for this visit and any symptoms you have been experiencing.',
        ),
      ]

  const [phase, setPhase] = useState<IntakePhase>('chat')
  const [intakeMode, setIntakeModeState] = useState<IntakeMode>('ai')
  const [chatMessages, setChatMessages] = useState<ChatMessage[]>(seededMessages)
  const [session, setSessionState] = useState<ConversationalIntakeSession | null>(null)
  const [manualDraft, setManualDraftState] = useState<ManualIntakeFormData>(emptyManualDraft)
  const [extractionStatus, setExtractionStatus] = useState<AiExtractionStatus | null>(null)
  const [fallbackMessage, setFallbackMessage] = useState<string | null>(null)
  const [showManualCta, setShowManualCta] = useState(false)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [submitError, setSubmitErrorState] = useState<string | null>(null)

  const addPatientMessage = useCallback((text: string) => {
    setChatMessages((prev) => [...prev, makePatientMessage(text)])
  }, [])

  const addAiMessage = useCallback((text: string) => {
    setChatMessages((prev) => [...prev, makeAiMessage(text)])
  }, [])

  const beginExtraction = useCallback(() => {
    setPhase('extracting')
  }, [])

  const setExtractionResult = useCallback(
    (
      status: AiExtractionStatus,
      message: string,
      extractedSession: ConversationalIntakeSession | null,
      cta: boolean,
    ) => {
      setExtractionStatus(status)
      setShowManualCta(cta)

      if (status === 'ok' && extractedSession) {
        setSessionState(extractedSession)
        setPhase('confirming')
        addAiMessage(message)
      } else {
        setFallbackMessage(message)
        setPhase('fallback')
        addAiMessage(message)
      }
    },
    [addAiMessage],
  )

  const updateItemDecision = useCallback(
    (
      category: IntakeItemCategory,
      itemKey: string,
      isAccepted: boolean,
      correctedValue: string | null,
    ) => {
      setSessionState((prev) => {
        if (!prev) return prev
        const updated = { ...prev }
        const items = [...(updated[category] as ConfirmedIntakeItem[])]
        const idx = items.findIndex((i) => i.itemKey === itemKey)
        if (idx !== -1) {
          items[idx] = { ...items[idx], isAccepted, correctedValue }
          updated[category] = items as ConversationalIntakeSession[typeof category]
        }
        return updated
      })
    },
    [],
  )

  const setSession = useCallback((next: ConversationalIntakeSession) => {
    setSessionState(next)
  }, [])

  const beginSubmit = useCallback(() => {
    setIsSubmitting(true)
    setSubmitErrorState(null)
  }, [])

  const setSubmitSuccess = useCallback(() => {
    setIsSubmitting(false)
    setPhase('submitted')
  }, [])

  const setSubmitError = useCallback((message: string) => {
    setIsSubmitting(false)
    setSubmitErrorState(message)
  }, [])

  const setManualFallback = useCallback((message?: string) => {
    setIntakeModeState('manual')
    setShowManualCta(true)
    setFallbackMessage(message ?? null)
    setPhase('fallback')
  }, [])

  const setIntakeMode = useCallback((mode: IntakeMode) => {
    setIntakeModeState(mode)
  }, [])

  const setManualDraftField = useCallback((field: keyof ManualIntakeFormData, value: string) => {
    setManualDraftState((prev) => ({ ...prev, [field]: value }))
  }, [])

  const setManualDraft = useCallback((next: ManualIntakeFormData) => {
    setManualDraftState(next)
  }, [])

  const clearManualDraft = useCallback(() => {
    setManualDraftState(emptyManualDraft)
  }, [])

  const value: IntakeContextValue = {
    phase,
    intakeMode,
    chatMessages,
    session,
    manualDraft,
    extractionStatus,
    fallbackMessage,
    showManualCta,
    isSubmitting,
    submitError,
    appointmentId,
    addPatientMessage,
    addAiMessage,
    beginExtraction,
    setExtractionResult,
    updateItemDecision,
    setSession,
    beginSubmit,
    setSubmitSuccess,
    setSubmitError,
    setManualFallback,
    setIntakeMode,
    setManualDraftField,
    setManualDraft,
    clearManualDraft,
  }

  return <IntakeContext.Provider value={value}>{children}</IntakeContext.Provider>
}

// ─── Hook ─────────────────────────────────────────────────────────────────────

export function useIntakeContext(): IntakeContextValue {
  const ctx = useContext(IntakeContext)
  if (!ctx) {
    throw new Error('useIntakeContext must be used within an IntakeProvider')
  }
  return ctx
}
