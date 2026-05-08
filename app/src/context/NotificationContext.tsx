import { createContext, useCallback, useContext, useMemo, useState } from 'react'
import { useAuthSession } from './AuthSessionContext'
import { useBookingContext } from './BookingContext'
import { useRealtimeFeed } from '../hooks/useRealtimeFeed'
import { getSwapNotificationFeed } from '../services/swapNotificationApi'
import {
  appointmentTypeLabelFromCode,
  type PatientAppointmentItem,
} from '../types/patientAppointments'
import type { SwapNotificationItem } from '../types/swapNotification'

interface NotificationContextValue {
  swapNotifications: SwapNotificationItem[]
  unreadCount: number
  latestUnreadSwap: SwapNotificationItem | null
  isLoading: boolean
  isRefreshing: boolean
  lastSyncAtUtc: string | null
  errorMessage: string | null
  markSwapAsRead: (notificationId: string) => void
  markAllSwapsAsRead: () => void
  refreshSwapNotifications: () => Promise<void>
}

interface StoredNotificationState {
  swapNotifications: SwapNotificationItem[]
}

const STORAGE_KEY = 'propeliq.notifications.swap.v1'
const MAX_STORED_ITEMS = 30

const NotificationContext = createContext<NotificationContextValue | undefined>(undefined)

function isObject(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null
}

function isValidSwapNotification(value: unknown): value is SwapNotificationItem {
  if (!isObject(value)) {
    return false
  }

  return (
    typeof value.notificationId === 'string' &&
    typeof value.appointmentId === 'string' &&
    typeof value.message === 'string' &&
    typeof value.newSlotStartDateTimeUtc === 'string' &&
    typeof value.newSlotEndDateTimeUtc === 'string' &&
    typeof value.createdAtUtc === 'string' &&
    typeof value.originalSlotReleased === 'boolean' &&
    (typeof value.previousSlotStartDateTimeUtc === 'string' ||
      value.previousSlotStartDateTimeUtc === null) &&
    (typeof value.readAtUtc === 'string' || value.readAtUtc === null)
  )
}

function readStoredState(): StoredNotificationState {
  const raw = localStorage.getItem(STORAGE_KEY)
  if (!raw) {
    return { swapNotifications: [] }
  }

  try {
    const parsed = JSON.parse(raw) as {
      swapNotifications?: unknown
    }

    if (!Array.isArray(parsed.swapNotifications)) {
      return { swapNotifications: [] }
    }

    return {
      swapNotifications: parsed.swapNotifications.filter(isValidSwapNotification),
    }
  } catch {
    return { swapNotifications: [] }
  }
}

function sortByCreatedAtDesc(items: SwapNotificationItem[]): SwapNotificationItem[] {
  return items
    .slice()
    .sort((left, right) => Date.parse(right.createdAtUtc) - Date.parse(left.createdAtUtc))
}

function mergeNotifications(
  previous: SwapNotificationItem[],
  incoming: SwapNotificationItem[],
): SwapNotificationItem[] {
  const byId = new Map<string, SwapNotificationItem>()

  previous.forEach((item) => {
    byId.set(item.notificationId, item)
  })

  incoming.forEach((item) => {
    const existing = byId.get(item.notificationId)

    if (!existing) {
      byId.set(item.notificationId, item)
      return
    }

    byId.set(item.notificationId, {
      ...existing,
      ...item,
      readAtUtc: existing.readAtUtc ?? item.readAtUtc,
    })
  })

  return sortByCreatedAtDesc(Array.from(byId.values())).slice(0, MAX_STORED_ITEMS)
}

function toUpdatedAppointment(
  existing: PatientAppointmentItem,
  notification: SwapNotificationItem,
): PatientAppointmentItem {
  return {
    ...existing,
    appointmentTypeLabel: appointmentTypeLabelFromCode(existing.appointmentType),
    slotStartDateTimeUtc: notification.newSlotStartDateTimeUtc,
    slotEndDateTimeUtc: notification.newSlotEndDateTimeUtc,
    status: 'Confirmed',
  }
}

export function NotificationProvider({ children }: { children: React.ReactNode }) {
  const stored = useMemo(() => readStoredState(), [])
  const [swapNotifications, setSwapNotifications] = useState<SwapNotificationItem[]>(
    sortByCreatedAtDesc(stored.swapNotifications),
  )
  const [errorMessage, setErrorMessage] = useState<string | null>(null)

  const { session } = useAuthSession()
  const { appointmentSummaries, upsertAppointmentSummary } = useBookingContext()

  const lastSyncAtUtc = useMemo(() => {
    if (swapNotifications.length === 0) {
      return null
    }

    return swapNotifications[0].createdAtUtc
  }, [swapNotifications])

  const syncFromServer = useCallback(
    async (signal: AbortSignal) => {
      if (signal.aborted) {
        return
      }

      if (!session?.accessToken || session.role !== 'Patient') {
        return
      }

      const result = await getSwapNotificationFeed(session.accessToken, {
        sinceUtc: lastSyncAtUtc ?? undefined,
      })

      if (signal.aborted) {
        return
      }

      if (!result.ok) {
        setErrorMessage(result.error.message)
        return
      }

      setErrorMessage(null)

      if (result.data.notifications.length === 0) {
        return
      }

      setSwapNotifications((previous) => {
        const merged = mergeNotifications(previous, result.data.notifications)
        localStorage.setItem(STORAGE_KEY, JSON.stringify({ swapNotifications: merged }))
        return merged
      })

      result.data.notifications.forEach((notification) => {
        const existing = appointmentSummaries.find(
          (appointment) => appointment.appointmentId === notification.appointmentId,
        )

        if (!existing) {
          return
        }

        upsertAppointmentSummary(toUpdatedAppointment(existing, notification))
      })
    },
    [appointmentSummaries, lastSyncAtUtc, session?.accessToken, session?.role, upsertAppointmentSummary],
  )

  const realtime = useRealtimeFeed({
    enabled: Boolean(session?.accessToken && session.role === 'Patient'),
    intervalMs: 60000,
    poll: syncFromServer,
  })

  const markSwapAsRead = useCallback((notificationId: string) => {
    setSwapNotifications((previous) => {
      const nowUtc = new Date().toISOString()
      const next = previous.map((item) =>
        item.notificationId === notificationId
          ? {
              ...item,
              readAtUtc: item.readAtUtc ?? nowUtc,
            }
          : item,
      )

      localStorage.setItem(STORAGE_KEY, JSON.stringify({ swapNotifications: next }))
      return next
    })
  }, [])

  const markAllSwapsAsRead = useCallback(() => {
    setSwapNotifications((previous) => {
      if (previous.every((item) => item.readAtUtc !== null)) {
        return previous
      }

      const nowUtc = new Date().toISOString()
      const next = previous.map((item) => ({
        ...item,
        readAtUtc: item.readAtUtc ?? nowUtc,
      }))

      localStorage.setItem(STORAGE_KEY, JSON.stringify({ swapNotifications: next }))
      return next
    })
  }, [])

  const unreadNotifications = useMemo(
    () => swapNotifications.filter((item) => item.readAtUtc === null),
    [swapNotifications],
  )

  const value = useMemo<NotificationContextValue>(
    () => ({
      swapNotifications,
      unreadCount: unreadNotifications.length,
      latestUnreadSwap: unreadNotifications[0] ?? null,
      isLoading: realtime.state.isLoading,
      isRefreshing: realtime.state.isRefreshing,
      lastSyncAtUtc: realtime.state.lastSuccessAtUtc,
      errorMessage,
      markSwapAsRead,
      markAllSwapsAsRead,
      refreshSwapNotifications: realtime.refreshNow,
    }),
    [
      errorMessage,
      markAllSwapsAsRead,
      markSwapAsRead,
      realtime.refreshNow,
      realtime.state.isLoading,
      realtime.state.isRefreshing,
      realtime.state.lastSuccessAtUtc,
      swapNotifications,
      unreadNotifications,
    ],
  )

  return <NotificationContext.Provider value={value}>{children}</NotificationContext.Provider>
}

export function useNotificationContext(): NotificationContextValue {
  const context = useContext(NotificationContext)
  if (!context) {
    throw new Error('useNotificationContext must be used within NotificationProvider')
  }

  return context
}
