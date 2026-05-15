import type {
  IntakeEditLoadResponse,
  IntakeEditRequest,
  IntakeEditResponse,
  IntakeEditErrorResponse,
} from '../types/intakeEdit'

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')

function getApiUrl(path: string): string {
  if (!apiBaseUrl) {
    return path
  }

  return `${apiBaseUrl}${path}`
}

/**
 * Load a submitted intake record for edit mode.
 * Returns existing data if available, or empty state if no record exists.
 * AC-1: Returns hasExistingRecord=true only if IntakeRecord exists and is confirmed.
 */
export async function loadIntakeForEdit(
  accessToken: string,
  appointmentId: string,
): Promise<{ ok: true; data: IntakeEditLoadResponse } | { ok: false; error: IntakeEditErrorResponse }> {
  try {
    const response = await fetch(getApiUrl(`/api/v1/intake-edit/${appointmentId}`), {
      method: 'GET',
      headers: {
        Authorization: `Bearer ${accessToken}`,
        'Content-Type': 'application/json',
      },
    })

    if (!response.ok) {
      const error = await response.json()
      return { ok: false, error }
    }

    const data = await response.json()
    return { ok: true, data }
  } catch (err) {
    return {
      ok: false,
      error: {
        code: 'NETWORK_ERROR',
        message: 'Failed to load intake for edit. Please check your connection and try again.',
      },
    }
  }
}

/**
 * Save updated intake values.
 * AC-2: Preserves Source and updates LastEditedAt.
 * AC-3: Returns field-level validation errors without blocking form.
 * AC-4: Backend logs audit entry on success.
 */
export async function saveIntakeEdit(
  accessToken: string,
  appointmentId: string,
  request: IntakeEditRequest,
): Promise<{ ok: true; data: IntakeEditResponse } | { ok: false; error: IntakeEditErrorResponse }> {
  try {
    const response = await fetch(getApiUrl(`/api/v1/intake-edit/${appointmentId}`), {
      method: 'PUT',
      headers: {
        Authorization: `Bearer ${accessToken}`,
        'Content-Type': 'application/json',
      },
      body: JSON.stringify(request),
    })

    if (!response.ok) {
      const error = await response.json()
      return { ok: false, error }
    }

    const data = await response.json()
    return { ok: true, data }
  } catch (err) {
    return {
      ok: false,
      error: {
        code: 'NETWORK_ERROR',
        message: 'Failed to save intake changes. Please check your connection and try again.',
      },
    }
  }
}
