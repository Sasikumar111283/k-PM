import { useCallback, useEffect, useMemo, useState } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import BookingConflictBanner from '../../components/booking/BookingConflictBanner'
import SlotLoadingSkeleton from '../../components/booking/SlotLoadingSkeleton'
import SlotResultsGrid from '../../components/booking/SlotResultsGrid'
import SlotSearchForm from '../../components/booking/SlotSearchForm'
import WaitlistEnrollModal from '../../components/booking/WaitlistEnrollModal'
import ToastHost, { type ToastItem } from '../../components/feedback/ToastHost'
import { useAuthSession } from '../../context/AuthSessionContext'
import { useBookingContext } from '../../context/BookingContext'
import { useMinimumSkeletonDisplay } from '../../hooks/useMinimumSkeletonDisplay'
import { searchSlots } from '../../services/slotSearchApi'
import { enrollWaitlist } from '../../services/waitlistApi'
import type { SlotSearchFilters, SlotSearchResponse } from '../../types/slotSearch'
import '../../styles/accessibility.css'
import '../../components/booking/slot-search.css'

type FormErrors = {
  fromDate?: string
  toDate?: string
  general?: string
}

type SlotSearchLocationState = {
  conflictMessage?: string
  forceRefresh?: boolean
}

function addDays(date: Date, days: number): Date {
  const next = new Date(date)
  next.setDate(next.getDate() + days)
  return next
}

function toDateInputValue(date: Date): string {
  return date.toISOString().slice(0, 10)
}

function validateFilters(filters: SlotSearchFilters): FormErrors {
  const errors: FormErrors = {}

  if (!filters.fromDate) {
    errors.fromDate = 'From date is required.'
  }

  if (!filters.toDate) {
    errors.toDate = 'To date is required.'
  }

  if (errors.fromDate || errors.toDate) {
    return errors
  }

  const fromDate = new Date(`${filters.fromDate}T00:00:00Z`)
  const toDate = new Date(`${filters.toDate}T00:00:00Z`)
  const today = new Date()
  today.setUTCHours(0, 0, 0, 0)

  if (Number.isNaN(fromDate.valueOf()) || Number.isNaN(toDate.valueOf())) {
    errors.general = 'Please enter valid date values.'
    return errors
  }

  if (toDate < fromDate) {
    errors.toDate = 'To date must be the same as or after from date.'
  }

  if (fromDate < today) {
    errors.fromDate = 'From date cannot be in the past.'
  }

  const maxDate = addDays(today, 90)
  if (toDate > maxDate) {
    errors.toDate = 'Date range must be within the next 90 days.'
  }

  if (addDays(fromDate, 90) < toDate) {
    errors.toDate = 'Date range cannot exceed 90 days.'
  }

  return errors
}

export default function SlotSearchPage() {
  const navigate = useNavigate()
  const location = useLocation()
  const { session } = useAuthSession()
  const {
    draftFilters,
    submittedFilters,
    selectedSlot,
    rescheduleIntent,
    refreshIntervalMs,
    latestConflictMessage,
    setDraftFilters,
    setSubmittedFilters,
    setSelectedSlot,
    setLatestSlotOptions,
    setLatestConflictMessage,
    clearRescheduleIntent,
  } = useBookingContext()

  const [result, setResult] = useState<SlotSearchResponse | null>(null)
  const [errors, setErrors] = useState<FormErrors>({})
  const [pageError, setPageError] = useState<string | null>(null)
  const [conflictMessage, setConflictMessage] = useState<string | null>(latestConflictMessage)
  const [isLoading, setIsLoading] = useState(false)
  const showLoadingSkeleton = useMinimumSkeletonDisplay(isLoading)
  const [isRefreshing, setIsRefreshing] = useState(false)
  const [isWaitlistModalOpen, setIsWaitlistModalOpen] = useState(false)
  const [isWaitlistSubmitting, setIsWaitlistSubmitting] = useState(false)
  const [waitlistError, setWaitlistError] = useState<string | null>(null)
  const [toasts, setToasts] = useState<ToastItem[]>([])
  const [rescheduleMessage, setRescheduleMessage] = useState<string | null>(null)

  const handleDismissToast = useCallback((id: string) => {
    setToasts((previous) => previous.filter((item) => item.id !== id))
  }, [])

  useEffect(() => {
    if (!rescheduleIntent) {
      return
    }

    const startDate = new Date(rescheduleIntent.currentSlotStartDateTimeUtc)
    const fromDate = toDateInputValue(startDate)
    const toDate = toDateInputValue(addDays(startDate, 7))

    setDraftFilters({
      ...draftFilters,
      fromDate,
      toDate,
      appointmentType: rescheduleIntent.appointmentType,
    })
    setSubmittedFilters(null)
    setSelectedSlot(null)
    setRescheduleMessage('Reschedule mode is active. Choose a replacement slot to continue.')
    clearRescheduleIntent()
  }, [
    clearRescheduleIntent,
    draftFilters,
    rescheduleIntent,
    setDraftFilters,
    setSelectedSlot,
    setSubmittedFilters,
  ])

  useEffect(() => {
    if (draftFilters.fromDate && draftFilters.toDate) {
      return
    }

    const today = new Date()
    setDraftFilters({
      ...draftFilters,
      fromDate: toDateInputValue(today),
      toDate: toDateInputValue(addDays(today, 7)),
    })
  }, [draftFilters, setDraftFilters])

  const executeSearch = useCallback(
    async (filters: SlotSearchFilters, options: { silent: boolean }) => {
      if (!session?.accessToken) {
        setPageError('You are not authenticated. Please sign in again.')
        return
      }

      setPageError(null)
      if (options.silent) {
        setIsRefreshing(true)
      } else {
        setIsLoading(true)
      }

      const searchResult = await searchSlots(session.accessToken, filters)

      if (!searchResult.ok) {
        if (searchResult.error.status === 409) {
          const conflictMsg =
            'A slot changed while you were viewing results. The calendar was refreshed with current availability.'
          setConflictMessage(conflictMsg)
          setLatestConflictMessage(conflictMsg)

          const retryResult = await searchSlots(session.accessToken, filters)
          if (retryResult.ok) {
            setResult(retryResult.data)
            setLatestSlotOptions(retryResult.data.slots)
            setPageError(null)
          } else {
            const retryFailMsg =
              'Slot availability could not be refreshed automatically. Use the Refresh button below to try again.'
            setConflictMessage(retryFailMsg)
            setLatestConflictMessage(retryFailMsg)
          }
        } else if (searchResult.error.status === 422 && searchResult.error.errors) {
          setErrors({
            fromDate: searchResult.error.errors.FromDate?.[0],
            toDate: searchResult.error.errors.ToDate?.[0],
            general: searchResult.error.message,
          })
        } else {
          setPageError(searchResult.error.message)
        }
      } else {
        setResult(searchResult.data)
        setLatestSlotOptions(searchResult.data.slots)
        setConflictMessage((previous) => (searchResult.data.slots.length > 0 ? previous : null))

        if (selectedSlot && !searchResult.data.slots.some((slot) => slot.slotId === selectedSlot.slotId)) {
          setSelectedSlot(null)
        }
      }

      setIsLoading(false)
      setIsRefreshing(false)
    },
    [session?.accessToken, selectedSlot, setLatestConflictMessage, setLatestSlotOptions, setSelectedSlot],
  )

  useEffect(() => {
    if (!submittedFilters) {
      return
    }

    const intervalId = setInterval(() => {
      void executeSearch(submittedFilters, { silent: true })
    }, refreshIntervalMs)

    return () => {
      clearInterval(intervalId)
    }
  }, [executeSearch, refreshIntervalMs, submittedFilters])

  useEffect(() => {
    const state = (location.state as SlotSearchLocationState | null) ?? null
    if (!state) {
      return
    }

    if (state.conflictMessage) {
      setConflictMessage(state.conflictMessage)
      setLatestConflictMessage(state.conflictMessage)
    }

    if (state.forceRefresh && submittedFilters) {
      void executeSearch(submittedFilters, { silent: false })
    }

    navigate(location.pathname, { replace: true, state: null })
  }, [
    executeSearch,
    location.pathname,
    location.state,
    navigate,
    setLatestConflictMessage,
    submittedFilters,
  ])

  const handleSearchSubmit = async () => {
    const validationErrors = validateFilters(draftFilters)
    setErrors(validationErrors)

    if (Object.keys(validationErrors).length > 0) {
      return
    }

    setSubmittedFilters(draftFilters)
    await executeSearch(draftFilters, { silent: false })
  }

  const waitlistPrefill = submittedFilters ?? draftFilters

  async function handleWaitlistSubmit(payload: {
    fromDate: string
    toDate: string
    appointmentType: 0 | 1
  }): Promise<void> {
    if (!session?.accessToken) {
      setWaitlistError('You are not authenticated. Please sign in again.')
      return
    }

    setIsWaitlistSubmitting(true)
    setWaitlistError(null)

    const result = await enrollWaitlist(session.accessToken, payload)

    setIsWaitlistSubmitting(false)

    if (!result.ok) {
      setWaitlistError(result.error.message)
      return
    }

    setIsWaitlistModalOpen(false)
    setToasts((previous) => previous.filter((item) => item.tone !== 'success'))
    navigate('/patient/waitlist', {
      state: {
        toastMessage: `You joined the waitlist successfully. Your current position is #${result.data.position}.`,
      },
    })
  }

  const refreshLabel = useMemo(() => `Auto-refreshes every ${refreshIntervalMs / 1000}s`, [refreshIntervalMs])

  const selectedSlotSummary = useMemo(() => {
    if (!selectedSlot) {
      return null
    }

    return new Date(selectedSlot.startDateTimeUtc).toLocaleString([], {
      dateStyle: 'medium',
      timeStyle: 'short',
    })
  }, [selectedSlot])

  return (
    <div className="slot-search-page">
      <header className="slot-search-header">
        <div>
          <h1>Find appointment slots</h1>
          <p>Search available slots by date range and appointment type.</p>
        </div>
        <span className="slot-refresh-text">{refreshLabel}</span>
      </header>

      <div className="slot-step-indicator" aria-label="Booking step indicator">
        Step 1 of 5: Choose date range and slot
      </div>

      {conflictMessage && (
        <BookingConflictBanner
          message={conflictMessage}
          onRefresh={() => {
            if (submittedFilters) {
              void executeSearch(submittedFilters, { silent: false })
            }
          }}
          onDismiss={() => {
            setConflictMessage(null)
            setLatestConflictMessage(null)
          }}
        />
      )}

      {rescheduleMessage && (
        <div className="slot-banner slot-banner-info slot-banner-action" role="status" aria-live="polite">
          <p>{rescheduleMessage}</p>
          <div className="slot-banner-actions">
            <button type="button" className="slot-button-ghost" onClick={() => setRescheduleMessage(null)}>
              Dismiss
            </button>
          </div>
        </div>
      )}

      {pageError && (
        <div className="slot-banner slot-banner-critical" role="alert" aria-live="assertive">
          {pageError}
        </div>
      )}

      <SlotSearchForm
        filters={draftFilters}
        errors={errors}
        isSubmitting={isLoading}
        onFiltersChange={(next) => {
          setDraftFilters(next)
          setErrors({})
          setPageError(null)
        }}
        onSubmit={() => {
          void handleSearchSubmit()
        }}
      />

      {showLoadingSkeleton && <SlotLoadingSkeleton />}

      {!showLoadingSkeleton && result && (
        <SlotResultsGrid
          result={result}
          isRefreshing={isRefreshing}
          selectedSlotId={selectedSlot?.slotId ?? null}
          onSelectSlot={(slotId) => {
            const nextSlot = result.slots.find((slot) => slot.slotId === slotId) ?? null
            setSelectedSlot(nextSlot)
          }}
          onJoinWaitlist={() => {
            setWaitlistError(null)
            setIsWaitlistModalOpen(true)
          }}
        />
      )}

      <div className="booking-next-row">
        <p className="slot-refresh-text" aria-live="polite">
          {selectedSlotSummary ? `Selected slot: ${selectedSlotSummary}` : 'Select one slot to continue.'}
        </p>
        <button
          type="button"
          className="slot-button-primary"
          disabled={!selectedSlot}
          onClick={() => navigate('/patient/appointments/confirm')}
        >
          Continue to review
        </button>
      </div>

      <WaitlistEnrollModal
        isOpen={isWaitlistModalOpen}
        initialFromDate={waitlistPrefill.fromDate}
        initialToDate={waitlistPrefill.toDate}
        appointmentType={waitlistPrefill.appointmentType}
        isSubmitting={isWaitlistSubmitting}
        errorMessage={waitlistError}
        onClose={() => {
          if (isWaitlistSubmitting) {
            return
          }

          setIsWaitlistModalOpen(false)
        }}
        onSubmit={handleWaitlistSubmit}
      />

      <ToastHost items={toasts} onDismiss={handleDismissToast} />
    </div>
  )
}
