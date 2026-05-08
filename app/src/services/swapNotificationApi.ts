import type {
  SwapNotificationFeedResult,
  SwapNotificationItem,
} from '../types/swapNotification'

interface ErrorPayload {
  code?: string
  message?: string
  error?: string
}

type NotificationEnvelope = {
  notifications?: unknown
  items?: unknown
  data?: unknown
}

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')

function getApiUrl(path: string): string {
  if (!apiBaseUrl) {
    return path
  }

  return `${apiBaseUrl}${path}`
}

function isObject(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null
}

function readString(value: unknown): string | null {
  return typeof value === 'string' && value.trim().length > 0 ? value : null
}

function readBoolean(value: unknown, fallback: boolean): boolean {
  return typeof value === 'boolean' ? value : fallback
}

function readItem(value: unknown): SwapNotificationItem | null {
  if (!isObject(value)) {
    return null
  }

  const appointmentId =
    readString(value.appointmentId) ??
    readString(value.bookingId) ??
    readString(value.entityId)
  const newSlotStartDateTimeUtc =
    readString(value.newSlotStartDateTimeUtc) ??
    readString(value.preferredSlotStartDateTimeUtc) ??
    readString(value.startDateTimeUtc)
  const newSlotEndDateTimeUtc =
    readString(value.newSlotEndDateTimeUtc) ??
    readString(value.preferredSlotEndDateTimeUtc) ??
    readString(value.endDateTimeUtc)
  const createdAtUtc =
    readString(value.createdAtUtc) ??
    readString(value.occurredAtUtc) ??
    readString(value.timestampUtc)

  if (!appointmentId || !newSlotStartDateTimeUtc || !newSlotEndDateTimeUtc || !createdAtUtc) {
    return null
  }

  const notificationId =
    readString(value.notificationId) ??
    readString(value.id) ??
    `${appointmentId}:${newSlotStartDateTimeUtc}:${createdAtUtc}`

  return {
    notificationId,
    appointmentId,
    message:
      readString(value.message) ??
      'Your appointment has been upgraded to your preferred slot.',
    newSlotStartDateTimeUtc,
    newSlotEndDateTimeUtc,
    previousSlotStartDateTimeUtc:
      readString(value.previousSlotStartDateTimeUtc) ??
      readString(value.originalSlotStartDateTimeUtc),
    originalSlotReleased: readBoolean(value.originalSlotReleased, true),
    createdAtUtc,
    readAtUtc: readString(value.readAtUtc),
  }
}

function parseNotifications(payload: unknown): SwapNotificationItem[] {
  if (Array.isArray(payload)) {
    return payload
      .map((item) => readItem(item))
      .filter((item): item is SwapNotificationItem => item !== null)
  }

  if (!isObject(payload)) {
    return []
  }

  const envelope = payload as NotificationEnvelope
  const candidates = envelope.notifications ?? envelope.items ?? envelope.data

  if (!candidates) {
    return []
  }

  return parseNotifications(candidates)
}

async function readJsonBody<T>(response: Response): Promise<T | null> {
  const text = await response.text()

  if (!text) {
    return null
  }

  return JSON.parse(text) as T
}

export async function getSwapNotificationFeed(
  accessToken: string,
  options?: {
    sinceUtc?: string
  },
): Promise<SwapNotificationFeedResult> {
  try {
    const query = new URLSearchParams()
    if (options?.sinceUtc) {
      query.set('sinceUtc', options.sinceUtc)
    }

    const path = `/api/v1/patient/notifications/swap-upgrades${
      query.toString() ? `?${query.toString()}` : ''
    }`

    const response = await fetch(getApiUrl(path), {
      method: 'GET',
      headers: {
        Authorization: `Bearer ${accessToken}`,
      },
    })

    const payload = await readJsonBody<unknown & ErrorPayload>(response)

    if (!response.ok) {
      return {
        ok: false,
        error: {
          status: response.status,
          code: payload?.code ?? null,
          message:
            payload?.message ??
            payload?.error ??
            'Unable to load swap notifications right now.',
        },
      }
    }

    return {
      ok: true,
      data: {
        notifications: parseNotifications(payload),
        polledAtUtc: new Date().toISOString(),
      },
    }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error while loading swap notifications. Please try again.',
      },
    }
  }
}
