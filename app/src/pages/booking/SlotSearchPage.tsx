import { useCallback, useEffect, useMemo, useState } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import BookingCalendar from '../../components/booking/BookingCalendar'
import BookingConflictBanner from '../../components/booking/BookingConflictBanner'
import BookingStepIndicator from '../../components/booking/BookingStepIndicator'
import BookingTimeSlotsPanel from '../../components/booking/BookingTimeSlotsPanel'
import WaitlistEnrollModal from '../../components/booking/WaitlistEnrollModal'
import ToastHost, { type ToastItem } from '../../components/feedback/ToastHost'
import { useAuthSession } from '../../context/AuthSessionContext'
import { useBookingContext } from '../../context/BookingContext'
import { searchSlots } from '../../services/slotSearchApi'
import { enrollWaitlist } from '../../services/waitlistApi'
import type { InsuranceDraft } from '../../types/bookingConfirm'
import type { SlotSearchFilters, SlotSearchItem, SlotSearchResponse } from '../../types/slotSearch'
import '../../styles/accessibility.css'
import '../../components/booking/slot-search.css'

type SlotSearchLocationState = {
  conflictMessage?: string
  forceRefresh?: boolean
}

function toIsoDate(year: number, month: number, day: number): string {
  return `${year}-${String(month + 1).padStart(2, '0')}-${String(day).padStart(2, '0')}`
}

function monthRangeFilters(
  year: number,
  month: number,
  appointmentType: 0 | 1,
  minimumStartDate: Date,
): SlotSearchFilters {
  const monthStart = new Date(year, month, 1)
  const fromDate = monthStart < minimumStartDate ? minimumStartDate : monthStart
  const lastDay = toIsoDate(year, month, new Date(year, month + 1, 0).getDate())
  return {
    fromDate: toIsoDate(fromDate.getFullYear(), fromDate.getMonth(), fromDate.getDate()),
    toDate: lastDay,
    appointmentType,
  }
}

const APPOINTMENT_TYPE_OPTIONS = [
  { value: 'general-checkup', label: 'General Check-up', apiType: 0 as const },
  { value: 'follow-up', label: 'Follow-up', apiType: 0 as const },
  { value: 'dermatology', label: 'Dermatology', apiType: 0 as const },
  { value: 'cardiology', label: 'Cardiology', apiType: 0 as const },
  { value: 'telehealth', label: 'Telehealth', apiType: 1 as const },
]

const PREFERRED_PROVIDER_OPTIONS = [
  'Any available provider',
  'Dr. Michael Chen',
  'Dr. Priya Patel',
]

const SEARCH_HORIZON_DAYS = 90

export default function SlotSearchPage() {
  const navigate = useNavigate()
  const location = useLocation()
  const { session } = useAuthSession()
  const {
    draftFilters,
    selectedSlot,
    insuranceDraft,
    rescheduleIntent,
    latestConflictMessage,
    setDraftFilters,
    setSelectedSlot,
    setInsuranceDraft,
    setLatestSlotOptions,
    setLatestConflictMessage,
    clearRescheduleIntent,
  } = useBookingContext()

  const [result, setResult] = useState<SlotSearchResponse | null>(null)
  const [pageError, setPageError] = useState<string | null>(null)
  const [conflictMessage, setConflictMessage] = useState<string | null>(latestConflictMessage)
  const [isLoading, setIsLoading] = useState(false)
  const [appointmentTypeChoice, setAppointmentTypeChoice] = useState<string>(
    draftFilters.appointmentType === 1 ? 'telehealth' : 'general-checkup',
  )
  const today = new Date()
  const [calYear, setCalYear] = useState(today.getFullYear())
  const [calMonth, setCalMonth] = useState(today.getMonth())
  const [selectedDate, setSelectedDate] = useState<string | null>(null)
  const [preferredProvider, setPreferredProvider] = useState<string>(PREFERRED_PROVIDER_OPTIONS[0])
  const [isWaitlistModalOpen, setIsWaitlistModalOpen] = useState(false)
  const [isWaitlistSubmitting, setIsWaitlistSubmitting] = useState(false)
  const [waitlistError, setWaitlistError] = useState<string | null>(null)
  const [toasts, setToasts] = useState<ToastItem[]>([])
  const todayStart = useMemo(() => {
    const value = new Date()
    value.setHours(0, 0, 0, 0)
    return value
  }, [])

  const appointmentType = useMemo<0 | 1>(() => {
    const match = APPOINTMENT_TYPE_OPTIONS.find((option) => option.value === appointmentTypeChoice)
    return match?.apiType ?? 0
  }, [appointmentTypeChoice])

  const handleDismissToast = useCallback((id: string) => {
    setToasts((previous) => previous.filter((item) => item.id !== id))
  }, [])

  useEffect(() => {
    if (!rescheduleIntent) {
      return
    }

    const startDate = new Date(rescheduleIntent.currentSlotStartDateTimeUtc)
    setCalYear(startDate.getFullYear())
    setCalMonth(startDate.getMonth())
    setAppointmentTypeChoice(rescheduleIntent.appointmentType === 1 ? 'telehealth' : 'general-checkup')
    setSelectedDate(startDate.toISOString().slice(0, 10))
    setSelectedSlot(null)
    clearRescheduleIntent()
  }, [
    clearRescheduleIntent,
    rescheduleIntent,
    setSelectedSlot,
  ])

  useEffect(() => {
    setDraftFilters(monthRangeFilters(calYear, calMonth, appointmentType, todayStart))
  }, [appointmentType, calMonth, calYear, setDraftFilters, todayStart])

  const executeSearch = useCallback(
    async (filters: SlotSearchFilters) => {
      if (!session?.accessToken) {
        setPageError('You are not authenticated. Please sign in again.')
        return
      }

      setPageError(null)
      setIsLoading(true)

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
          setPageError(searchResult.error.message)
        } else {
          setPageError(searchResult.error.message)
        }
      } else {
        setResult(searchResult.data)
        setLatestSlotOptions(searchResult.data.slots)
        setConflictMessage((previous) => (searchResult.data.slots.length > 0 ? previous : null))
      }

      setIsLoading(false)
    },
    [session?.accessToken, setLatestConflictMessage, setLatestSlotOptions],
  )

  useEffect(() => {
    if (!result || result.slots.length > 0) {
      return
    }

    const nextMonth = new Date(calYear, calMonth + 1, 1)
    const searchHorizon = new Date(todayStart)
    searchHorizon.setDate(searchHorizon.getDate() + SEARCH_HORIZON_DAYS)

    if (nextMonth > searchHorizon) {
      return
    }

    setSelectedDate(null)
    setSelectedSlot(null)
    setCalYear(nextMonth.getFullYear())
    setCalMonth(nextMonth.getMonth())
  }, [calMonth, calYear, result, selectedDate, setSelectedSlot, todayStart])

  useEffect(() => {
    if (!selectedSlot || !result) {
      return
    }

    if (!result.slots.some((slot) => slot.slotId === selectedSlot.slotId)) {
      setSelectedSlot(null)
    }
  }, [result, selectedSlot, setSelectedSlot])

  // Auto-search whenever the visible calendar month or appointment type changes.
  useEffect(() => {
    void executeSearch(monthRangeFilters(calYear, calMonth, appointmentType, todayStart))
  }, [appointmentType, calMonth, calYear, executeSearch, todayStart])

  useEffect(() => {
    const state = (location.state as SlotSearchLocationState | null) ?? null
    if (!state) {
      return
    }

    if (state.conflictMessage) {
      setConflictMessage(state.conflictMessage)
      setLatestConflictMessage(state.conflictMessage)
    }

    navigate(location.pathname, { replace: true, state: null })
  }, [
    executeSearch,
    location.pathname,
    location.state,
    navigate,
    setLatestConflictMessage,
  ])

  const availableDays = useMemo<Set<string>>(() => {
    if (!result) return new Set()
    const days = new Set<string>()
    for (const slot of result.slots) {
      days.add(slot.startDateTimeUtc.slice(0, 10))
    }
    return days
  }, [result])

  useEffect(() => {
    if (!result || result.slots.length === 0) {
      return
    }

    if (selectedDate && availableDays.has(selectedDate)) {
      return
    }

    const firstAvailableDate = result.slots[0]?.startDateTimeUtc.slice(0, 10)
    if (!firstAvailableDate) {
      return
    }

    setSelectedDate(firstAvailableDate)

    const nextDate = new Date(`${firstAvailableDate}T00:00:00`)
    setCalYear(nextDate.getFullYear())
    setCalMonth(nextDate.getMonth())
  }, [availableDays, result, selectedDate])

  const waitlistPrefill: SlotSearchFilters = useMemo(
    () => monthRangeFilters(calYear, calMonth, appointmentType, todayStart),
    [appointmentType, calMonth, calYear, todayStart],
  )

  const allSlots: SlotSearchItem[] = result?.slots ?? []
  const insuranceMemberId = insuranceDraft.memberId

  const slotsForSelectedDate = useMemo(() => {
    if (!selectedDate) {
      return []
    }

    return allSlots.filter((slot) => slot.startDateTimeUtc.slice(0, 10) === selectedDate)
  }, [allSlots, selectedDate])

  useEffect(() => {
    if (!selectedDate) {
      return
    }

    if (slotsForSelectedDate.length === 0) {
      if (selectedSlot) {
        setSelectedSlot(null)
      }
      return
    }

    if (selectedSlot && slotsForSelectedDate.some((slot) => slot.slotId === selectedSlot.slotId)) {
      return
    }

    // Keep the booking flow moving: auto-pick the first available time for the selected date.
    setSelectedSlot(slotsForSelectedDate[0])
  }, [selectedDate, selectedSlot, setSelectedSlot, slotsForSelectedDate])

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

  const selectedDateHasAvailability = selectedDate ? availableDays.has(selectedDate) : false
  const requiredFieldsCompleted = Boolean(appointmentTypeChoice && selectedDate && insuranceMemberId.trim())
  const canContinue = Boolean(requiredFieldsCompleted && selectedDateHasAvailability && selectedSlot)

  function updateInsuranceDraft(next: Partial<InsuranceDraft>) {
    setInsuranceDraft({
      ...insuranceDraft,
      ...next,
    })
  }

  return (
    <div className="slot-search-page">
      <header className="slot-search-header">
        <h1>Book an Appointment</h1>
      </header>

      <BookingStepIndicator currentStep={1} />

      {conflictMessage && (
        <BookingConflictBanner
          message={conflictMessage}
          onRefresh={() => {
            void executeSearch(monthRangeFilters(calYear, calMonth, appointmentType, todayStart))
          }}
          onDismiss={() => {
            setConflictMessage(null)
            setLatestConflictMessage(null)
          }}
        />
      )}

      {pageError && (
        <div className="slot-banner slot-banner-critical" role="alert" aria-live="assertive">
          {pageError}
        </div>
      )}

      {/* Two-column layout: left = filters, right = calendar + time slots */}
      <div className="booking-two-col">
        {/* Left: Appointment details */}
        <div className="booking-details-card">
          <h2 className="booking-details-card-heading">Appointment details</h2>

          <div className="slot-search-form-group">
            <label htmlFor="booking-appt-type">Appointment type</label>
            <select
              id="booking-appt-type"
              value={appointmentTypeChoice}
              onChange={(e) => {
                setAppointmentTypeChoice(e.target.value)
                setSelectedSlot(null)
                setSelectedDate(null)
              }}
              disabled={isLoading}
            >
              {APPOINTMENT_TYPE_OPTIONS.map((option) => (
                <option key={option.value} value={option.value}>
                  {option.label}
                </option>
              ))}
            </select>
          </div>

          <div className="slot-search-form-group">
            <label htmlFor="booking-provider">Preferred provider (optional)</label>
            <select
              id="booking-provider"
              value={preferredProvider}
              onChange={(e) => {
                setPreferredProvider(e.target.value)
              }}
              disabled={isLoading}
            >
              {PREFERRED_PROVIDER_OPTIONS.map((option) => (
                <option key={option} value={option}>
                  {option}
                </option>
              ))}
            </select>
          </div>

          <div className="slot-search-form-group">
            <label htmlFor="booking-preferred-date">Preferred date</label>
            <input
              id="booking-preferred-date"
              type="date"
              value={selectedDate ?? ''}
              min={new Date().toISOString().slice(0, 10)}
              onChange={(e) => {
                const val = e.target.value
                if (!val) {
                  setSelectedDate(null)
                  setSelectedSlot(null)
                  return
                }
                const d = new Date(`${val}T00:00:00`)
                setCalYear(d.getFullYear())
                setCalMonth(d.getMonth())
                setSelectedDate(val)
                setSelectedSlot(null)
              }}
              disabled={isLoading}
            />
          </div>

          <div className="slot-search-form-group">
            <label htmlFor="booking-insurance-id">Insurance ID</label>
            <input
              id="booking-insurance-id"
              type="text"
              value={insuranceMemberId}
              placeholder="e.g. BCB123456789"
              onChange={(e) => {
                updateInsuranceDraft({ memberId: e.target.value })
              }}
              autoComplete="off"
              disabled={isLoading}
            />
          </div>

          {insuranceMemberId.trim() ? (
            <div className="booking-inline-status" aria-live="polite">
              <span className="booking-inline-status-badge">Verified</span>
              <span className="booking-inline-status-text">Insurance ID captured for review</span>
            </div>
          ) : null}

          {isLoading && (
            <p className="slot-helper-text" aria-live="polite">Loading availability…</p>
          )}

          {!isLoading && selectedDate && !selectedDateHasAvailability ? (
            <div className="slot-banner slot-banner-warning" role="alert">
              <strong>No slots available</strong> for this date. Try a different date or join the waitlist.
            </div>
          ) : null}

          {!isLoading && result?.meta.isEmpty && (
            <div className="slot-banner slot-banner-warning" role="alert">
              <strong>No slots available</strong> for this month.{' '}
              <button
                type="button"
                className="slot-button-ghost"
                style={{ display: 'inline', padding: '0 0.25rem', minHeight: 'unset', fontSize: '0.9rem' }}
                onClick={() => {
                  setWaitlistError(null)
                  setIsWaitlistModalOpen(true)
                }}
              >
                Join the waitlist
              </button>
            </div>
          )}
        </div>

        {/* Right: Calendar + time slots */}
        <div className="booking-calendar-col">
          <div className="booking-details-card">
            <BookingCalendar
              year={calYear}
              month={calMonth}
              availableDays={availableDays}
              selectedDate={selectedDate}
              onSelectDate={(date) => {
                setSelectedDate(date)
                setSelectedSlot(null)
              }}
              onMonthChange={(y, m) => {
                setCalYear(y)
                setCalMonth(m)
                setSelectedDate(null)
                setSelectedSlot(null)
              }}
            />
          </div>

          <div className="booking-details-card">
            <BookingTimeSlotsPanel
              selectedDate={selectedDate}
              slots={allSlots}
              selectedSlotId={selectedSlot?.slotId ?? null}
              onSelectSlot={(slotId) => {
                const next = allSlots.find((s) => s.slotId === slotId) ?? null
                setSelectedSlot(next)
              }}
            />
          </div>
        </div>
      </div>

      {/* Footer actions */}
      <div className="booking-next-row">
        <button
          type="button"
          className="slot-button-ghost"
          onClick={() => navigate('/patient/dashboard')}
        >
          ← Cancel
        </button>
        <button
          type="button"
          className="slot-button-primary"
          disabled={!canContinue}
          onClick={() => navigate('/patient/appointments/confirm')}
        >
          Continue to Review →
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
