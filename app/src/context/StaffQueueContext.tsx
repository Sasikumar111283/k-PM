import { createContext, useCallback, useContext, useMemo, useState } from 'react'
import { getSameDayQueue, removeSameDayQueueItem, reorderSameDayQueueItem } from '../services/staffQueueApi'
import { markStaffAppointmentArrived } from '../services/staffAppointmentsApi'
import type { QueueMoveDirection, SameDayQueueItem, StaffQueueApiError } from '../types/staffQueue'
import { isArrivedStatus } from '../types/staffAppointments'

function mergeArrivedQueueState(
  nextItems: SameDayQueueItem[],
  previousItems: SameDayQueueItem[],
): SameDayQueueItem[] {
  const arrivedByAppointmentId = new Map(
    previousItems
      .filter((item) => isArrivedStatus(item.status))
      .map((item) => [item.appointmentId, item] as const),
  )

  return nextItems.map((item) => {
    const previousArrived = arrivedByAppointmentId.get(item.appointmentId)
    if (!previousArrived) {
      return item
    }

    return {
      ...item,
      status: previousArrived.status,
      arrivedAtUtc: previousArrived.arrivedAtUtc,
      lateArrivalNote: previousArrived.lateArrivalNote,
    }
  })
}

interface StaffQueueContextValue {
  queueRefreshVersion: number
  queueItems: SameDayQueueItem[]
  isQueueLoading: boolean
  isQueueMutating: boolean
  queueError: StaffQueueApiError | null
  queueAnnouncement: string
  requestQueueRefresh: () => void
  clearQueueError: () => void
  clearQueueAnnouncement: () => void
  loadQueue: (accessToken: string, queueDate?: string) => Promise<boolean>
  reorderQueueItem: (
    accessToken: string,
    queueEntryId: string,
    direction: QueueMoveDirection,
  ) => Promise<{ ok: boolean; message: string; noOp: boolean }>
  removeQueueItem: (
    accessToken: string,
    queueEntryId: string,
    reasonCode?: string,
  ) => Promise<{ ok: boolean; message: string; noOp: boolean }>
  markQueueItemArrived: (
    accessToken: string,
    item: SameDayQueueItem,
    lateArrivalNote?: string,
  ) => Promise<{ ok: boolean; message: string; noOp: boolean }>
}

const StaffQueueContext = createContext<StaffQueueContextValue | undefined>(undefined)

export function StaffQueueProvider({ children }: { children: React.ReactNode }) {
  const [queueRefreshVersion, setQueueRefreshVersion] = useState(0)
  const [queueItems, setQueueItems] = useState<SameDayQueueItem[]>([])
  const [isQueueLoading, setIsQueueLoading] = useState(false)
  const [isQueueMutating, setIsQueueMutating] = useState(false)
  const [queueError, setQueueError] = useState<StaffQueueApiError | null>(null)
  const [queueAnnouncement, setQueueAnnouncement] = useState('')

  const normalizeQueue = useCallback((items: SameDayQueueItem[]): SameDayQueueItem[] => {
    return [...items]
      .sort((left, right) => left.queuePosition - right.queuePosition)
      .map((item, index) => ({
        ...item,
        queuePosition: index + 1,
      }))
  }, [])

  const clearQueueError = useCallback(() => {
    setQueueError(null)
  }, [])

  const clearQueueAnnouncement = useCallback(() => {
    setQueueAnnouncement('')
  }, [])

  const loadQueue = useCallback(
    async (accessToken: string, queueDate?: string): Promise<boolean> => {
      setIsQueueLoading(true)
      setQueueError(null)

      const result = await getSameDayQueue(accessToken, queueDate)
      setIsQueueLoading(false)

      if (!result.ok) {
        setQueueError(result.error)
        return false
      }

      setQueueItems((previous) => normalizeQueue(mergeArrivedQueueState(result.data, previous)))
      return true
    },
    [normalizeQueue],
  )

  const requestQueueRefresh = useCallback(() => {
    setQueueRefreshVersion((previous) => previous + 1)
  }, [])

  const reorderQueueItem = useCallback(
    async (
      accessToken: string,
      queueEntryId: string,
      direction: QueueMoveDirection,
    ): Promise<{ ok: boolean; message: string; noOp: boolean }> => {
      const beforeMutation = queueItems
      const currentIndex = beforeMutation.findIndex((item) => item.queueEntryId === queueEntryId)

      if (currentIndex < 0) {
        return {
          ok: false,
          noOp: true,
          message: 'Selected queue item could not be found.',
        }
      }

      const targetIndex = direction === 'up' ? currentIndex - 1 : currentIndex + 1

      if (targetIndex < 0 || targetIndex >= beforeMutation.length) {
        const boundaryMessage =
          direction === 'up'
            ? 'Item is already at the top of the queue.'
            : 'Item is already at the bottom of the queue.'

        setQueueAnnouncement(boundaryMessage)
        return {
          ok: true,
          noOp: true,
          message: boundaryMessage,
        }
      }

      const optimistic = [...beforeMutation]
      ;[optimistic[currentIndex], optimistic[targetIndex]] = [optimistic[targetIndex], optimistic[currentIndex]]
      setQueueItems(normalizeQueue(optimistic))

      setIsQueueMutating(true)
      setQueueError(null)

      const result = await reorderSameDayQueueItem(accessToken, queueEntryId, direction)

      setIsQueueMutating(false)

      if (!result.ok) {
        setQueueItems(beforeMutation)
        setQueueError(result.error)
        return {
          ok: false,
          noOp: false,
          message: result.error.message,
        }
      }

      if (result.data.noOp) {
        setQueueItems(beforeMutation)
      }

      setQueueAnnouncement(result.data.message)
      requestQueueRefresh()

      return {
        ok: true,
        noOp: result.data.noOp,
        message: result.data.message,
      }
    },
    [normalizeQueue, queueItems, requestQueueRefresh],
  )

  const removeQueueItem = useCallback(
    async (
      accessToken: string,
      queueEntryId: string,
      reasonCode?: string,
    ): Promise<{ ok: boolean; message: string; noOp: boolean }> => {
      const beforeMutation = queueItems
      const currentIndex = beforeMutation.findIndex((item) => item.queueEntryId === queueEntryId)

      if (currentIndex < 0) {
        return {
          ok: false,
          noOp: true,
          message: 'Selected queue item could not be found.',
        }
      }

      setQueueItems(
        normalizeQueue(beforeMutation.filter((item) => item.queueEntryId !== queueEntryId)),
      )

      setIsQueueMutating(true)
      setQueueError(null)

      const result = await removeSameDayQueueItem(accessToken, queueEntryId, reasonCode)

      setIsQueueMutating(false)

      if (!result.ok) {
        setQueueItems(beforeMutation)
        setQueueError(result.error)
        return {
          ok: false,
          noOp: false,
          message: result.error.message,
        }
      }

      if (result.data.noOp) {
        setQueueItems(beforeMutation)
      }

      setQueueAnnouncement(result.data.message)
      requestQueueRefresh()

      return {
        ok: true,
        noOp: result.data.noOp,
        message: result.data.message,
      }
    },
    [normalizeQueue, queueItems, requestQueueRefresh],
  )

  const markQueueItemArrived = useCallback(
    async (
      accessToken: string,
      item: SameDayQueueItem,
      lateArrivalNote?: string,
    ): Promise<{ ok: boolean; message: string; noOp: boolean }> => {
      const beforeMutation = queueItems

      setIsQueueMutating(true)
      setQueueError(null)

      const result = await markStaffAppointmentArrived(accessToken, item.appointmentId, {
        lateArrivalNote,
      })

      setIsQueueMutating(false)

      if (!result.ok) {
        setQueueError(result.error)
        return {
          ok: false,
          noOp: false,
          message: result.error.message,
        }
      }

      setQueueItems(
        normalizeQueue(
          beforeMutation.map((candidate) => {
            if (candidate.queueEntryId !== item.queueEntryId) {
              return candidate
            }

            return {
              ...candidate,
              status: result.data.appointmentStatus ?? candidate.status,
              arrivedAtUtc: result.data.arrivedAtUtc,
              lateArrivalNote: result.data.lateArrivalNote,
            }
          }),
        ),
      )

      setQueueAnnouncement(result.data.message)

      return {
        ok: true,
        noOp: result.data.idempotent,
        message: result.data.message,
      }
    },
    [normalizeQueue, queueItems],
  )

  const value = useMemo(
    () => ({
      queueRefreshVersion,
      queueItems,
      isQueueLoading,
      isQueueMutating,
      queueError,
      queueAnnouncement,
      requestQueueRefresh,
      clearQueueError,
      clearQueueAnnouncement,
      loadQueue,
      reorderQueueItem,
      removeQueueItem,
      markQueueItemArrived,
    }),
    [
      queueRefreshVersion,
      queueItems,
      isQueueLoading,
      isQueueMutating,
      queueError,
      queueAnnouncement,
      requestQueueRefresh,
      clearQueueError,
      clearQueueAnnouncement,
      loadQueue,
      reorderQueueItem,
      removeQueueItem,
      markQueueItemArrived,
    ],
  )

  return <StaffQueueContext.Provider value={value}>{children}</StaffQueueContext.Provider>
}

export function useStaffQueue(): StaffQueueContextValue {
  const context = useContext(StaffQueueContext)

  if (!context) {
    throw new Error('useStaffQueue must be used within StaffQueueProvider')
  }

  return context
}
