import type {
  QueueMoveDirection,
  QueueRemovalResponse,
  QueueReorderResponse,
  SameDayQueueItem,
  StaffQueueApiError,
  StaffQueueApiResult,
} from '../types/staffQueue'

interface ErrorPayload {
  code?: string
  message?: string
  error?: string
  errors?: Record<string, string[]>
}

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')
export const QUEUE_REMOVE_CONFIRMATION_TOKEN = 'CONFIRM_REMOVE'

function getApiUrl(path: string): string {
  if (!apiBaseUrl) {
    return path
  }

  return `${apiBaseUrl}${path}`
}

function toApiDirection(direction: QueueMoveDirection): 0 | 1 {
  return direction === 'up' ? 0 : 1
}

async function readJsonBody<T>(response: Response): Promise<T | null> {
  const text = await response.text()

  if (!text) {
    return null
  }

  return JSON.parse(text) as T
}

function toApiError(status: number, payload: ErrorPayload | null, fallback: string): StaffQueueApiError {
  return {
    status,
    code: payload?.code ?? null,
    message: payload?.message ?? payload?.error ?? fallback,
    errors: payload?.errors,
  }
}

export async function getSameDayQueue(
  accessToken: string,
  queueDate?: string,
): Promise<StaffQueueApiResult<SameDayQueueItem[]>> {
  try {
    const query = queueDate?.trim() ? `?queueDate=${encodeURIComponent(queueDate.trim())}` : ''

    const response = await fetch(getApiUrl(`/api/v1/queue/same-day${query}`), {
      method: 'GET',
      headers: {
        Authorization: `Bearer ${accessToken}`,
      },
    })

    const payload = await readJsonBody<SameDayQueueItem[] & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to load same-day queue.'),
      }
    }

    return {
      ok: true,
      data: Array.isArray(payload)
        ? payload.map((item) => ({
            ...item,
            status: 'Confirmed',
            arrivedAtUtc: null,
            lateArrivalNote: null,
          }))
        : [],
    }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error while loading same-day queue. Please try again.',
      },
    }
  }
}

export async function reorderSameDayQueueItem(
  accessToken: string,
  queueEntryId: string,
  direction: QueueMoveDirection,
): Promise<StaffQueueApiResult<QueueReorderResponse>> {
  try {
    const response = await fetch(
      getApiUrl(`/api/v1/queue/same-day/${encodeURIComponent(queueEntryId)}/position`),
      {
        method: 'PATCH',
        headers: {
          Authorization: `Bearer ${accessToken}`,
          'Content-Type': 'application/json',
        },
        body: JSON.stringify({ direction: toApiDirection(direction) }),
      },
    )

    const payload = await readJsonBody<QueueReorderResponse & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to reorder the queue item.'),
      }
    }

    if (!payload?.code || typeof payload.success !== 'boolean') {
      return {
        ok: false,
        error: {
          status: response.status,
          code: 'EMPTY_RESPONSE',
          message: 'Queue reorder response was incomplete.',
        },
      }
    }

    return {
      ok: true,
      data: payload,
    }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error while reordering queue item. Please try again.',
      },
    }
  }
}

export async function removeSameDayQueueItem(
  accessToken: string,
  queueEntryId: string,
  reasonCode?: string,
): Promise<StaffQueueApiResult<QueueRemovalResponse>> {
  try {
    const response = await fetch(getApiUrl(`/api/v1/queue/same-day/${encodeURIComponent(queueEntryId)}/remove`), {
      method: 'POST',
      headers: {
        Authorization: `Bearer ${accessToken}`,
        'Content-Type': 'application/json',
      },
      body: JSON.stringify({
        confirmRemoval: true,
        confirmationToken: QUEUE_REMOVE_CONFIRMATION_TOKEN,
        reasonCode: reasonCode?.trim() || undefined,
      }),
    })

    const payload = await readJsonBody<QueueRemovalResponse & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: toApiError(response.status, payload, 'Unable to remove queue item.'),
      }
    }

    if (!payload?.code || typeof payload.success !== 'boolean') {
      return {
        ok: false,
        error: {
          status: response.status,
          code: 'EMPTY_RESPONSE',
          message: 'Queue removal response was incomplete.',
        },
      }
    }

    return {
      ok: true,
      data: payload,
    }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error while removing queue item. Please try again.',
      },
    }
  }
}
