import type {
  ReminderConfigurationApiError,
  ReminderConfigurationApiResult,
  ReminderConfigurationCreateRequest,
  ReminderConfigurationDeleteResponse,
  ReminderConfigurationGroup,
  ReminderConfigurationMutationResponse,
  ReminderConfigurationUpdateRequest,
  ReminderTokenDefinition,
} from '../types/reminderConfiguration'

interface ErrorPayload {
  code?: string
  message?: string
  error?: string
  errors?: Record<string, string[]>
}

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')

function getApiUrl(path: string): string {
  if (!apiBaseUrl) {
    return path
  }

  return `${apiBaseUrl}${path}`
}

async function readJsonBody<T>(response: Response): Promise<T | null> {
  const text = await response.text()

  if (!text) {
    return null
  }

  return JSON.parse(text) as T
}

function toApiError(
  status: number,
  payload: ErrorPayload | null,
  fallback: string,
): ReminderConfigurationApiError {
  return {
    status,
    code: payload?.code ?? null,
    message: payload?.message ?? payload?.error ?? fallback,
    errors: payload?.errors,
  }
}

function createHeaders(accessToken: string, includeJson: boolean): HeadersInit {
  const headers: Record<string, string> = {
    Authorization: `Bearer ${accessToken}`,
  }

  if (includeJson) {
    headers['Content-Type'] = 'application/json'
  }

  return headers
}

export async function getReminderConfigurations(
  accessToken: string,
): Promise<ReminderConfigurationApiResult<ReminderConfigurationGroup[]>> {
  try {
    const response = await fetch(getApiUrl('/api/v1/reminder-configurations'), {
      method: 'GET',
      headers: createHeaders(accessToken, false),
    })

    const payload = await readJsonBody<ReminderConfigurationGroup[] & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to load reminder settings right now.'),
      }
    }

    return {
      ok: true,
      data: Array.isArray(payload) ? payload : [],
    }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error while loading reminder settings. Please try again.',
      },
    }
  }
}

export async function getReminderTokenCatalog(
  accessToken: string,
): Promise<ReminderConfigurationApiResult<ReminderTokenDefinition[]>> {
  try {
    const response = await fetch(getApiUrl('/api/v1/reminder-configurations/tokens'), {
      method: 'GET',
      headers: createHeaders(accessToken, false),
    })

    const payload = await readJsonBody<ReminderTokenDefinition[] & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to load supported reminder tokens.'),
      }
    }

    return {
      ok: true,
      data: Array.isArray(payload) ? payload : [],
    }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error while loading reminder tokens. Please try again.',
      },
    }
  }
}

export async function createReminderConfiguration(
  accessToken: string,
  request: ReminderConfigurationCreateRequest,
): Promise<ReminderConfigurationApiResult<ReminderConfigurationMutationResponse>> {
  try {
    const response = await fetch(getApiUrl('/api/v1/reminder-configurations'), {
      method: 'POST',
      headers: createHeaders(accessToken, true),
      body: JSON.stringify(request),
    })

    const payload = await readJsonBody<ReminderConfigurationMutationResponse & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to create reminder configuration.'),
      }
    }

    return {
      ok: true,
      data: {
        code: payload?.code ?? 'REMINDER_CONFIGURATION_CREATED',
        message: payload?.message ?? 'Reminder configuration saved.',
        configuration: payload?.configuration ?? null,
        usingSystemFallback: payload?.usingSystemFallback ?? false,
      },
    }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error while creating reminder configuration. Please try again.',
      },
    }
  }
}

export async function updateReminderConfiguration(
  accessToken: string,
  configId: string,
  request: ReminderConfigurationUpdateRequest,
): Promise<ReminderConfigurationApiResult<ReminderConfigurationMutationResponse>> {
  try {
    const response = await fetch(getApiUrl(`/api/v1/reminder-configurations/${encodeURIComponent(configId)}`), {
      method: 'PUT',
      headers: createHeaders(accessToken, true),
      body: JSON.stringify(request),
    })

    const payload = await readJsonBody<ReminderConfigurationMutationResponse & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to update reminder configuration.'),
      }
    }

    return {
      ok: true,
      data: {
        code: payload?.code ?? 'REMINDER_CONFIGURATION_UPDATED',
        message: payload?.message ?? 'Reminder configuration updated.',
        configuration: payload?.configuration ?? null,
        usingSystemFallback: payload?.usingSystemFallback ?? false,
      },
    }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error while updating reminder configuration. Please try again.',
      },
    }
  }
}

export async function deleteReminderConfiguration(
  accessToken: string,
  configId: string,
): Promise<ReminderConfigurationApiResult<ReminderConfigurationDeleteResponse>> {
  try {
    const response = await fetch(getApiUrl(`/api/v1/reminder-configurations/${encodeURIComponent(configId)}`), {
      method: 'DELETE',
      headers: createHeaders(accessToken, false),
    })

    const payload = await readJsonBody<ReminderConfigurationDeleteResponse & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to delete reminder configuration.'),
      }
    }

    return {
      ok: true,
      data: {
        code: payload?.code ?? 'REMINDER_CONFIGURATION_DELETED',
        message: payload?.message ?? 'Reminder configuration deleted.',
        appointmentType: payload?.appointmentType ?? 0,
        usingSystemFallback: payload?.usingSystemFallback ?? false,
      },
    }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error while deleting reminder configuration. Please try again.',
      },
    }
  }
}
