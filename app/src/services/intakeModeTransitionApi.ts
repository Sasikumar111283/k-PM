import type {
  IntakeModeSnapshot,
  IntakeModeTransitionApiResult,
  ManualToAiCarryoverRequest,
} from '../types/intakeModeTransition'

interface ErrorPayload {
  code?: string
  message?: string
  error?: string
}

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')

function getApiUrl(path: string): string {
  return apiBaseUrl ? `${apiBaseUrl}${path}` : path
}

function transitionUrl(appointmentId: string, path: string): string {
  return getApiUrl(`/api/v1/intake-transition/${appointmentId}/${path}`)
}

async function readJsonBody<T>(response: Response): Promise<T | null> {
  const text = await response.text()
  if (!text) return null
  return JSON.parse(text) as T
}

function toApiError(status: number, payload: ErrorPayload | null, fallback: string) {
  return {
    status,
    code: payload?.code ?? null,
    message: payload?.message ?? payload?.error ?? fallback,
  }
}

export async function exportAiToManualSnapshot(
  accessToken: string,
  appointmentId: string,
): Promise<IntakeModeTransitionApiResult<IntakeModeSnapshot>> {
  try {
    const response = await fetch(transitionUrl(appointmentId, 'ai-to-manual'), {
      method: 'POST',
      headers: { Authorization: `Bearer ${accessToken}` },
    })

    const payload = await readJsonBody<IntakeModeSnapshot & ErrorPayload>(response)
    if (!response.ok) {
      return { ok: false, error: toApiError(response.status, payload, 'Could not export AI handoff data.') }
    }

    return { ok: true, data: payload as IntakeModeSnapshot }
  } catch {
    return {
      ok: false,
      error: { status: 0, code: 'NETWORK_ERROR', message: 'Unable to reach server.' },
    }
  }
}

export async function exportManualToAiSnapshot(
  accessToken: string,
  appointmentId: string,
  request: ManualToAiCarryoverRequest,
): Promise<IntakeModeTransitionApiResult<IntakeModeSnapshot>> {
  try {
    const response = await fetch(transitionUrl(appointmentId, 'manual-to-ai'), {
      method: 'POST',
      headers: {
        Authorization: `Bearer ${accessToken}`,
        'Content-Type': 'application/json',
      },
      body: JSON.stringify(request),
    })

    const payload = await readJsonBody<IntakeModeSnapshot & ErrorPayload>(response)
    if (!response.ok) {
      return { ok: false, error: toApiError(response.status, payload, 'Could not export manual handoff data.') }
    }

    return { ok: true, data: payload as IntakeModeSnapshot }
  } catch {
    return {
      ok: false,
      error: { status: 0, code: 'NETWORK_ERROR', message: 'Unable to reach server.' },
    }
  }
}

export async function restoreIntakeSnapshot(
  accessToken: string,
  appointmentId: string,
): Promise<IntakeModeTransitionApiResult<IntakeModeSnapshot>> {
  try {
    const response = await fetch(transitionUrl(appointmentId, 'restore'), {
      method: 'GET',
      headers: { Authorization: `Bearer ${accessToken}` },
    })

    const payload = await readJsonBody<IntakeModeSnapshot & ErrorPayload>(response)
    if (!response.ok) {
      return { ok: false, error: toApiError(response.status, payload, 'Could not restore intake snapshot.') }
    }

    return { ok: true, data: payload as IntakeModeSnapshot }
  } catch {
    return {
      ok: false,
      error: { status: 0, code: 'NETWORK_ERROR', message: 'Unable to reach server.' },
    }
  }
}
