import { useMemo } from 'react'
import type { AiExtractionStatus, ChatMessage, ConversationalIntakeSession } from '../types/conversationalIntake'
import type { ManualIntakeFormData } from '../types/manualIntake'
import type { IntakeModeSnapshot, IntakeTransitionNote } from '../types/intakeModeTransition'

interface PersistedIntakeSessionState {
  phase: 'chat' | 'extracting' | 'confirming' | 'submitting' | 'submitted' | 'fallback'
  intakeMode: 'ai' | 'manual'
  chatMessages: Array<Omit<ChatMessage, 'timestamp'> & { timestamp: string }>
  session: ConversationalIntakeSession | null
  manualDraft: ManualIntakeFormData
  extractionStatus: AiExtractionStatus | null
  fallbackMessage: string | null
  showManualCta: boolean
  submitError: string | null
  transitionNotes: IntakeTransitionNote[]
  transitionSnapshot: IntakeModeSnapshot | null
}

interface IntakeSessionRestoreApi {
  load: () => PersistedIntakeSessionState | null
  save: (state: PersistedIntakeSessionState) => void
  clear: () => void
}

function isValidDraft(value: unknown): value is ManualIntakeFormData {
  if (!value || typeof value !== 'object') return false
  const maybe = value as Partial<ManualIntakeFormData>
  return [maybe.medicalHistory, maybe.medications, maybe.allergies, maybe.symptoms, maybe.vitals]
    .every((item) => typeof item === 'string')
}

function parseChatMessages(value: unknown): ChatMessage[] {
  if (!Array.isArray(value)) return []

  return value
    .map((entry) => {
      if (!entry || typeof entry !== 'object') return null
      const maybe = entry as { id?: unknown; role?: unknown; text?: unknown; timestamp?: unknown }
      if (typeof maybe.id !== 'string' || typeof maybe.role !== 'string' || typeof maybe.text !== 'string') {
        return null
      }

      const ts = typeof maybe.timestamp === 'string' ? new Date(maybe.timestamp) : new Date()
      return {
        id: maybe.id,
        role: maybe.role === 'patient' || maybe.role === 'system' ? maybe.role : 'ai',
        text: maybe.text,
        timestamp: Number.isNaN(ts.getTime()) ? new Date() : ts,
      } as ChatMessage
    })
    .filter((item): item is ChatMessage => item !== null)
}

export function useIntakeSessionRestore(appointmentId: string | null): IntakeSessionRestoreApi {
  const storageKey = useMemo(
    () => (appointmentId ? `propeliq:intake:session:${appointmentId}` : null),
    [appointmentId],
  )

  return useMemo(() => ({
    load: () => {
      if (!storageKey) return null

      try {
        const raw = sessionStorage.getItem(storageKey)
        if (!raw) return null

        const parsed = JSON.parse(raw) as Partial<PersistedIntakeSessionState>
        if (!parsed || typeof parsed !== 'object' || !isValidDraft(parsed.manualDraft)) {
          return null
        }

        return {
          phase: parsed.phase ?? 'chat',
          intakeMode: parsed.intakeMode ?? 'ai',
          chatMessages: parseChatMessages(parsed.chatMessages).map((msg) => ({
            id: msg.id,
            role: msg.role,
            text: msg.text,
            timestamp: msg.timestamp.toISOString(),
          })),
          session: parsed.session ?? null,
          manualDraft: parsed.manualDraft,
          extractionStatus: parsed.extractionStatus ?? null,
          fallbackMessage: parsed.fallbackMessage ?? null,
          showManualCta: Boolean(parsed.showManualCta),
          submitError: parsed.submitError ?? null,
          transitionNotes: Array.isArray(parsed.transitionNotes) ? parsed.transitionNotes : [],
          transitionSnapshot: parsed.transitionSnapshot ?? null,
        }
      } catch {
        return null
      }
    },
    save: (state: PersistedIntakeSessionState) => {
      if (!storageKey) return

      try {
        sessionStorage.setItem(storageKey, JSON.stringify(state))
      } catch {
        // Ignore storage write issues and continue with in-memory state.
      }
    },
    clear: () => {
      if (!storageKey) return
      sessionStorage.removeItem(storageKey)
    },
  }), [storageKey])
}
