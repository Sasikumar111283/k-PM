import { useCallback, useEffect, useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import WaitlistEntryCard from '../../components/booking/WaitlistEntryCard'
import RemoveWaitlistConfirmModal from '../../components/booking/RemoveWaitlistConfirmModal'
import { LoadingCardList } from '../../components/loading'
import ToastHost, { type ToastItem } from '../../components/feedback/ToastHost'
import { useAuthSession } from '../../context/AuthSessionContext'
import { useMinimumSkeletonDisplay } from '../../hooks/useMinimumSkeletonDisplay'
import { listWaitlistEntries, removeWaitlistEntry } from '../../services/waitlistApi'
import type { WaitlistEntry } from '../../types/waitlist'
import '../../styles/accessibility.css'
import '../../components/booking/slot-search.css'

type WaitlistLocationState = {
  toastMessage?: string
}

export default function WaitlistStatusPage() {
  const location = useLocation()
  const navigate = useNavigate()
  const { session } = useAuthSession()
  const [entries, setEntries] = useState<WaitlistEntry[]>([])
  const [isLoading, setIsLoading] = useState(true)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)
  const [toasts, setToasts] = useState<ToastItem[]>([])
  const [entryPendingRemoval, setEntryPendingRemoval] = useState<WaitlistEntry | null>(null)
  const [isRemoving, setIsRemoving] = useState(false)
  const showLoadingSkeleton = useMinimumSkeletonDisplay(isLoading)

  const handleDismissToast = useCallback((id: string) => {
    setToasts((previous) => previous.filter((item) => item.id !== id))
  }, [])

  const pushToast = useCallback((message: string, tone: ToastItem['tone'] = 'success') => {
    setToasts((previous) => [
      ...previous,
      {
        id: `${Date.now()}-${Math.random().toString(16).slice(2)}`,
        message,
        tone,
        durationMs: 4000,
      },
    ])
  }, [])

  const loadEntries = useCallback(async () => {
    if (!session?.accessToken) {
      setErrorMessage('You are not authenticated. Please sign in again.')
      setIsLoading(false)
      return
    }

    setIsLoading(true)
    setErrorMessage(null)

    const result = await listWaitlistEntries(session.accessToken)

    if (!result.ok) {
      setEntries([])
      setErrorMessage(result.error.message)
      setIsLoading(false)
      return
    }

    setEntries(result.data)
    setIsLoading(false)
  }, [session?.accessToken])

  useEffect(() => {
    document.title = 'Waitlist Status | PatientAccess'
  }, [])

  useEffect(() => {
    void loadEntries()
  }, [loadEntries])

  useEffect(() => {
    const state = (location.state as WaitlistLocationState | null) ?? null
    if (!state?.toastMessage) {
      return
    }

    pushToast(state.toastMessage, 'success')
    navigate(location.pathname, { replace: true, state: null })
  }, [location.pathname, location.state, navigate, pushToast])

  async function handleConfirmRemoval(entry: WaitlistEntry): Promise<void> {
    if (!session?.accessToken || isRemoving) {
      return
    }

    setIsRemoving(true)
    const result = await removeWaitlistEntry(session.accessToken, entry.waitlistEntryId)
    setIsRemoving(false)

    if (!result.ok) {
      pushToast(result.error.message, 'error')
      return
    }

    setEntries((previous) => previous.filter((item) => item.waitlistEntryId !== entry.waitlistEntryId))
    setEntryPendingRemoval(null)
    pushToast('Waitlist entry removed successfully.', 'success')
  }

  return (
    <section className="waitlist-page" aria-labelledby="waitlist-page-title">
      <header className="waitlist-page-header">
        <div>
          <h1 id="waitlist-page-title">Waitlist status</h1>
          <p>
            We will notify you when a matching slot opens. If multiple patients are alerted at once,
            booking remains first-come-first-served.
          </p>
        </div>
        <Link to="/patient/appointments/slots" className="slot-button-primary waitlist-book-link">
          Book without waitlist
        </Link>
      </header>

      {showLoadingSkeleton && <LoadingCardList count={3} />}

      {!showLoadingSkeleton && errorMessage && (
        <div className="slot-banner slot-banner-critical" role="alert" aria-live="assertive">
          {errorMessage}
        </div>
      )}

      {!showLoadingSkeleton && !errorMessage && entries.length === 0 && (
        <div className="waitlist-empty-state" role="status" aria-live="polite">
          <h2>No active waitlist entries</h2>
          <p>
            You are not currently waiting on an opening. Search for another slot or join the waitlist the next time a date range is fully booked.
          </p>
          <Link to="/patient/appointments/slots" className="slot-button-secondary">
            Return to slot search
          </Link>
        </div>
      )}

      {!showLoadingSkeleton && !errorMessage && entries.length > 0 && (
        <div className="waitlist-entry-list">
          {entries.map((entry) => (
            <WaitlistEntryCard
              key={entry.waitlistEntryId}
              entry={entry}
              isRemoving={isRemoving && entryPendingRemoval?.waitlistEntryId === entry.waitlistEntryId}
              onRemove={setEntryPendingRemoval}
            />
          ))}
        </div>
      )}

      <RemoveWaitlistConfirmModal
        entry={entryPendingRemoval}
        isSubmitting={isRemoving}
        onCancel={() => setEntryPendingRemoval(null)}
        onConfirm={handleConfirmRemoval}
      />

      <ToastHost items={toasts} onDismiss={handleDismissToast} />
    </section>
  )
}