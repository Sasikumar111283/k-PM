import type {
  ConfirmItemsRequest,
  ConversationalIntakeSession,
  ExtractConversationRequest,
  ExtractConversationResponse,
  IntakeApiResult,
  IntakeSubmitResult,
} from '../types/conversationalIntake'
import { notifyUnauthorized } from './httpClient'

interface ErrorPayload {
  code?: string
  message?: string
  error?: string
}

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')

function getApiUrl(path: string): string {
  return apiBaseUrl ? `${apiBaseUrl}${path}` : path
}

async function readJsonBody<T>(response: Response): Promise<T | null> {
  const text = await response.text()
  if (!text) return null

  try {
    return JSON.parse(text) as T
  } catch {
    return null
  }
}

function toApiError(status: number, payload: ErrorPayload | null, fallback: string) {
  return {
    status,
    code: payload?.code ?? null,
    message: payload?.message ?? payload?.error ?? fallback,
  }
}

function intakeUrl(appointmentId: string, path: string): string {
  return getApiUrl(`/api/v1/intake/${appointmentId}/${path}`)
}

// ─── Extract conversation via AI sidecar proxy ───────────────────────────────

export async function extractConversation(
  accessToken: string,
  appointmentId: string,
  request: ExtractConversationRequest,
): Promise<IntakeApiResult<ExtractConversationResponse>> {
  try {
    const response = await fetch(intakeUrl(appointmentId, 'extract'), {
      method: 'POST',
      headers: { Authorization: `Bearer ${accessToken}`, 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    })
    const payload = await readJsonBody<ExtractConversationResponse & ErrorPayload>(response)
    if (!response.ok) {
      if (response.status === 401) {
        notifyUnauthorized()
      }

      return { ok: false, error: toApiError(response.status, payload, 'AI extraction failed.') }
    }
    return { ok: true, data: payload as ExtractConversationResponse }
  } catch {
    return { ok: false, error: { status: 0, code: 'NETWORK_ERROR', message: 'Unable to reach server.' } }
  }
}

// ─── Get current session state ────────────────────────────────────────────────

export async function getIntakeSession(
  accessToken: string,
  appointmentId: string,
): Promise<IntakeApiResult<ConversationalIntakeSession>> {
  try {
    const response = await fetch(intakeUrl(appointmentId, 'session'), {
      headers: { Authorization: `Bearer ${accessToken}` },
    })
    const payload = await readJsonBody<ConversationalIntakeSession & ErrorPayload>(response)
    if (!response.ok) {
      if (response.status === 401) {
        notifyUnauthorized()
      }

      return { ok: false, error: toApiError(response.status, payload, 'Could not load intake session.') }
    }
    return { ok: true, data: payload as ConversationalIntakeSession }
  } catch {
    return { ok: false, error: { status: 0, code: 'NETWORK_ERROR', message: 'Unable to reach server.' } }
  }
}

// ─── Apply patient decisions (accept / correct / reject) ──────────────────────

export async function applyIntakeDecisions(
  accessToken: string,
  appointmentId: string,
  request: ConfirmItemsRequest,
): Promise<IntakeApiResult<ConversationalIntakeSession>> {
  try {
    const response = await fetch(intakeUrl(appointmentId, 'items'), {
      method: 'PUT',
      headers: { Authorization: `Bearer ${accessToken}`, 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    })
    const payload = await readJsonBody<ConversationalIntakeSession & ErrorPayload>(response)
    if (!response.ok) {
      if (response.status === 401) {
        notifyUnauthorized()
      }

      return { ok: false, error: toApiError(response.status, payload, 'Could not save decisions.') }
    }
    return { ok: true, data: payload as ConversationalIntakeSession }
  } catch {
    return { ok: false, error: { status: 0, code: 'NETWORK_ERROR', message: 'Unable to reach server.' } }
  }
}

// ─── Final submit ────────────────────────────────────────────────────────────

export async function submitIntake(
  accessToken: string,
  appointmentId: string,
): Promise<IntakeApiResult<IntakeSubmitResult>> {
  try {
    const response = await fetch(intakeUrl(appointmentId, 'submit'), {
      method: 'POST',
      headers: { Authorization: `Bearer ${accessToken}` },
    })
    const payload = await readJsonBody<IntakeSubmitResult & ErrorPayload>(response)
    if (!response.ok) {
      if (response.status === 401) {
        notifyUnauthorized()
      }

      return { ok: false, error: toApiError(response.status, payload, 'Intake submission failed.') }
    }
    return { ok: true, data: payload as IntakeSubmitResult }
  } catch {
    return { ok: false, error: { status: 0, code: 'NETWORK_ERROR', message: 'Unable to reach server.' } }
  }
}

// ─── Switch to manual form (AC-5) ────────────────────────────────────────────

export async function switchIntakeToManual(
  accessToken: string,
  appointmentId: string,
): Promise<IntakeApiResult<ConversationalIntakeSession>> {
  try {
    const response = await fetch(intakeUrl(appointmentId, 'switch-to-manual'), {
      method: 'POST',
      headers: { Authorization: `Bearer ${accessToken}` },
    })
    const payload = await readJsonBody<ConversationalIntakeSession & ErrorPayload>(response)
    if (!response.ok) {
      if (response.status === 401) {
        notifyUnauthorized()
      }

      return { ok: false, error: toApiError(response.status, payload, 'Could not switch to manual mode.') }
    }
    return { ok: true, data: payload as ConversationalIntakeSession }
  } catch {
    return { ok: false, error: { status: 0, code: 'NETWORK_ERROR', message: 'Unable to reach server.' } }
  }
}
