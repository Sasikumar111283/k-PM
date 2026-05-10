import { useCallback, useEffect, useMemo, useState } from 'react'
import ToastHost, { type ToastItem } from '../../components/common/ToastHost'
import ErrorBanner from '../../components/common/ErrorBanner'
import DesktopRecommendedNotice from '../../components/responsive/DesktopRecommendedNotice'
import { KeyboardReorderListbox } from '../../components/queue/KeyboardReorderListbox'
import { QueueRemoveConfirmModal } from '../../components/queue/QueueRemoveConfirmModal'
import AppointmentStatusBadge from '../../components/appointments/AppointmentStatusBadge'
import { useAuthSession } from '../../context/AuthSessionContext'
import { useStaffQueue } from '../../context/StaffQueueContext'
import { useMinimumSkeletonDisplay } from '../../hooks/useMinimumSkeletonDisplay'
import '../../styles/accessibility.css'
import '../../components/booking/slot-search.css'
import '../../components/queue/queue-manager.css'
import './same-day-queue.css'
import type { QueueMoveDirection, SameDayQueueItem } from '../../types/staffQueue'

const desktopMediaQuery = '(min-width: 1024px)'

function formatRefreshTime(value: Date): string {
  return value.toLocaleTimeString([], {
    hour: '2-digit',
    minute: '2-digit',
  })
}

export default function SameDayQueuePage() {
  const { session } = useAuthSession()
  const {
    queueItems,
    queueError,
    queueAnnouncement,
    queueRefreshVersion,
    isQueueLoading,
    isQueueMutating,
    loadQueue,
    reorderQueueItem,
    removeQueueItem,
    markQueueItemArrived,
    clearQueueError,
    clearQueueAnnouncement,
  } = useStaffQueue()

  const [selectedQueueEntryId, setSelectedQueueEntryId] = useState<string | null>(null)
  const [pendingRemove, setPendingRemove] = useState<SameDayQueueItem | null>(null)
  const [toasts, setToasts] = useState<ToastItem[]>([])
  const [lastRefreshAt, setLastRefreshAt] = useState(() => new Date())
  const [isDesktopMode, setIsDesktopMode] = useState(() => window.matchMedia(desktopMediaQuery).matches)
  const showQueueSkeleton = useMinimumSkeletonDisplay(isQueueLoading)

  const accessToken = session?.accessToken

  useEffect(() => {
    const mediaQuery = window.matchMedia(desktopMediaQuery)

    const handleChange = () => {
      setIsDesktopMode(mediaQuery.matches)
    }

    handleChange()
    mediaQuery.addEventListener('change', handleChange)

    return () => {
      mediaQuery.removeEventListener('change', handleChange)
    }
  }, [])

  useEffect(() => {
    if (!accessToken) {
      return
    }

    void loadQueue(accessToken).then((loaded) => {
      if (loaded) {
        setLastRefreshAt(new Date())
      }
    })
  }, [accessToken, loadQueue, queueRefreshVersion])

  useEffect(() => {
    if (!queueItems.length) {
      setSelectedQueueEntryId(null)
      return
    }

    const hasSelected = selectedQueueEntryId
      ? queueItems.some((item) => item.queueEntryId === selectedQueueEntryId)
      : false

    if (!hasSelected) {
      setSelectedQueueEntryId(queueItems[0].queueEntryId)
    }
  }, [queueItems, selectedQueueEntryId])

  useEffect(() => {
    if (!queueAnnouncement) {
      return
    }

    const timeoutId = window.setTimeout(() => {
      clearQueueAnnouncement()
    }, 3000)

    return () => {
      window.clearTimeout(timeoutId)
    }
  }, [clearQueueAnnouncement, queueAnnouncement])

  const dismissToast = useCallback((id: string) => {
    setToasts((previous) => previous.filter((toast) => toast.id !== id))
  }, [])

  const pushToast = useCallback((tone: ToastItem['tone'], message: string) => {
    setToasts((previous) => [
      ...previous,
      {
        id: `${Date.now()}-${Math.random().toString(16).slice(2)}`,
        tone,
        message,
      },
    ])
  }, [])

  const handleMove = useCallback(
    async (queueEntryId: string, direction: QueueMoveDirection) => {
      if (!accessToken) {
        return
      }

      const result = await reorderQueueItem(accessToken, queueEntryId, direction)

      if (!result.ok) {
        pushToast('error', result.message)
        return
      }

      pushToast(result.noOp ? 'info' : 'success', result.message)
    },
    [accessToken, pushToast, reorderQueueItem],
  )

  const handleConfirmRemove = useCallback(
    async (item: SameDayQueueItem) => {
      if (!accessToken) {
        return
      }

      const result = await removeQueueItem(accessToken, item.queueEntryId, 'STAFF_REMOVE')

      if (!result.ok) {
        pushToast('error', result.message)
        return
      }

      pushToast(result.noOp ? 'info' : 'success', result.message)
      setPendingRemove(null)
    },
    [accessToken, pushToast, removeQueueItem],
  )

  const handleMarkArrived = useCallback(
    async (item: SameDayQueueItem, lateArrivalNote?: string) => {
      if (!accessToken) {
        return false
      }

      const result = await markQueueItemArrived(accessToken, item, lateArrivalNote)

      if (!result.ok) {
        return false
      }

      pushToast(result.noOp ? 'info' : 'success', result.message)
      return true
    },
    [accessToken, markQueueItemArrived, pushToast],
  )

  const emptyState = useMemo(() => {
    if (showQueueSkeleton) {
      return null
    }

    if (queueItems.length > 0) {
      return null
    }

    return (
      <div className="slot-empty-state" role="status" aria-live="polite">
        <h2>No patients in same-day queue</h2>
        <p>When walk-in or urgent visits are queued, they will appear here in priority order.</p>
      </div>
    )
  }, [showQueueSkeleton, queueItems.length])

  return (
    <section className="same-day-queue-page" aria-labelledby="same-day-queue-title">
      <header className="same-day-queue-header">
        <div>
          <h1 id="same-day-queue-title">Same-Day Queue</h1>
          <p>Use keyboard controls to reorder queue priority and confirm removals safely.</p>
        </div>
        <span className="same-day-queue-refresh" aria-live="polite">
          Refreshed {formatRefreshTime(lastRefreshAt)}
        </span>
      </header>

      <DesktopRecommendedNotice
        heading="Desktop recommended."
        details="Queue reordering and removal controls are optimized for desktop. Tablet mode supports read and monitor workflows."
      />

      {queueError && (
        <ErrorBanner
          title="Queue actions are temporarily unavailable"
          message={queueError.message}
          onDismiss={clearQueueError}
        />
      )}

      <div className="queue-sr-only" role="status" aria-live="polite" aria-atomic="true">
        {queueAnnouncement}
      </div>

      {!isDesktopMode && (
        <div className="same-day-queue-mobile-guidance" role="status" aria-live="polite">
          Mobile is read-only for queue safety. Open on desktop to reorder or remove queue items.
        </div>
      )}

      {showQueueSkeleton && (
        <div className="slot-skeleton-grid" aria-busy="true" aria-live="polite">
          {Array.from({ length: 4 }).map((_, index) => (
            <article key={index} className="slot-skeleton-card">
              <span className="slot-skeleton-line slot-skeleton-line-lg" />
              <span className="slot-skeleton-line" />
              <span className="slot-skeleton-line slot-skeleton-line-sm" />
            </article>
          ))}
        </div>
      )}

      {emptyState}

      {!showQueueSkeleton && queueItems.length > 0 && isDesktopMode && (
        <KeyboardReorderListbox
          items={queueItems}
          selectedQueueEntryId={selectedQueueEntryId}
          onSelect={setSelectedQueueEntryId}
          onMove={handleMove}
          onRequestRemove={(item) => setPendingRemove(item)}
          onMarkArrived={handleMarkArrived}
          currentUserRole={session?.role}
          disabled={isQueueMutating}
        />
      )}

      {!showQueueSkeleton && queueItems.length > 0 && !isDesktopMode && (
        <section className="same-day-queue-mobile-list" aria-labelledby="same-day-queue-mobile-title">
          <h2 id="same-day-queue-mobile-title">Queue summary</h2>
          <ul>
            {queueItems.map((item) => (
              <li key={item.queueEntryId}>
                <strong>
                  {item.queuePosition}. {item.patientName}
                </strong>
                <div className="same-day-queue-mobile-status">
                  <AppointmentStatusBadge status={item.status} />
                </div>
                <span>{item.appointmentType}</span>
              </li>
            ))}
          </ul>
        </section>
      )}

      <QueueRemoveConfirmModal
        open={Boolean(pendingRemove)}
        item={pendingRemove}
        busy={isQueueMutating}
        onCancel={() => setPendingRemove(null)}
        onConfirm={handleConfirmRemove}
      />

      <ToastHost toasts={toasts} onDismiss={dismissToast} />
    </section>
  )
}
