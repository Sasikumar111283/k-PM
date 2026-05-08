import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react'
import type {
  BookingConfirmationState,
  InsuranceResultSnapshot,
  InsuranceDraft,
} from '../types/bookingConfirm'
import type { PatientAppointmentItem, RescheduleIntent } from '../types/patientAppointments'
import type { SlotSearchFilters, SlotSearchItem } from '../types/slotSearch'

interface BookingContextValue {
  draftFilters: SlotSearchFilters
  submittedFilters: SlotSearchFilters | null
  selectedSlot: SlotSearchItem | null
  preferredSlotId: string | null
  insuranceDraft: InsuranceDraft
  insuranceResult: InsuranceResultSnapshot | null
  latestSlotOptions: SlotSearchItem[]
  latestConflictMessage: string | null
  latestConfirmation: BookingConfirmationState | null
  appointmentSummaries: PatientAppointmentItem[]
  rescheduleIntent: RescheduleIntent | null
  refreshIntervalMs: number
  setDraftFilters: (next: SlotSearchFilters) => void
  setSubmittedFilters: (next: SlotSearchFilters | null) => void
  setSelectedSlot: (next: SlotSearchItem | null) => void
  setPreferredSlotId: (next: string | null) => void
  setInsuranceDraft: (next: InsuranceDraft) => void
  setInsuranceResult: (next: InsuranceResultSnapshot | null) => void
  setLatestSlotOptions: (next: SlotSearchItem[]) => void
  setLatestConflictMessage: (next: string | null) => void
  setLatestConfirmation: (next: BookingConfirmationState | null) => void
  upsertAppointmentSummary: (next: PatientAppointmentItem) => void
  updateAppointmentStatus: (appointmentId: string, nextStatus: string) => void
  setRescheduleIntent: (next: RescheduleIntent) => void
  clearRescheduleIntent: () => void
}

const STORAGE_KEY = 'propeliq.booking.slot-search.v1'

const DEFAULT_FILTERS: SlotSearchFilters = {
  fromDate: '',
  toDate: '',
  appointmentType: 0,
}

const DEFAULT_INSURANCE_DRAFT: InsuranceDraft = {
  patientName: '',
  providerName: '',
  memberId: '',
}

const BookingContext = createContext<BookingContextValue | undefined>(undefined)

function isValidFilters(value: unknown): value is SlotSearchFilters {
  if (!value || typeof value !== 'object') {
    return false
  }

  const maybe = value as Partial<SlotSearchFilters>
  return (
    typeof maybe.fromDate === 'string' &&
    typeof maybe.toDate === 'string' &&
    (maybe.appointmentType === 0 || maybe.appointmentType === 1)
  )
}

function readStoredState(): {
  draftFilters: SlotSearchFilters
  submittedFilters: SlotSearchFilters | null
  selectedSlot: SlotSearchItem | null
  preferredSlotId: string | null
  insuranceDraft: InsuranceDraft
  insuranceResult: InsuranceResultSnapshot | null
  latestSlotOptions: SlotSearchItem[]
  latestConflictMessage: string | null
  latestConfirmation: BookingConfirmationState | null
  appointmentSummaries: PatientAppointmentItem[]
  rescheduleIntent: RescheduleIntent | null
} {
  const raw = localStorage.getItem(STORAGE_KEY)
  if (!raw) {
    return {
      draftFilters: DEFAULT_FILTERS,
      submittedFilters: null,
      selectedSlot: null,
      preferredSlotId: null,
      insuranceDraft: DEFAULT_INSURANCE_DRAFT,
      insuranceResult: null,
      latestSlotOptions: [],
      latestConflictMessage: null,
      latestConfirmation: null,
      appointmentSummaries: [],
      rescheduleIntent: null,
    }
  }

  try {
    const parsed = JSON.parse(raw) as {
      draftFilters?: unknown
      submittedFilters?: unknown
      selectedSlot?: unknown
      preferredSlotId?: unknown
      insuranceDraft?: unknown
      insuranceResult?: unknown
      latestSlotOptions?: unknown
      latestConflictMessage?: unknown
      latestConfirmation?: unknown
      appointmentSummaries?: unknown
      rescheduleIntent?: unknown
    }

    const insuranceDraft =
      parsed.insuranceDraft && typeof parsed.insuranceDraft === 'object'
        ? (parsed.insuranceDraft as Partial<InsuranceDraft>)
        : null

    const selectedSlot =
      parsed.selectedSlot && typeof parsed.selectedSlot === 'object'
        ? (parsed.selectedSlot as Partial<SlotSearchItem>)
        : null

    const confirmation =
      parsed.latestConfirmation && typeof parsed.latestConfirmation === 'object'
        ? (parsed.latestConfirmation as Partial<BookingConfirmationState>)
        : null

    const insuranceResult =
      parsed.insuranceResult && typeof parsed.insuranceResult === 'object'
        ? (parsed.insuranceResult as Partial<InsuranceResultSnapshot>)
        : null

    const rescheduleIntentCandidate =
      parsed.rescheduleIntent && typeof parsed.rescheduleIntent === 'object'
        ? (parsed.rescheduleIntent as Partial<RescheduleIntent>)
        : null

    return {
      draftFilters: isValidFilters(parsed.draftFilters) ? parsed.draftFilters : DEFAULT_FILTERS,
      submittedFilters: isValidFilters(parsed.submittedFilters) ? parsed.submittedFilters : null,
      selectedSlot:
        selectedSlot &&
        typeof selectedSlot.slotId === 'string' &&
        typeof selectedSlot.startDateTimeUtc === 'string' &&
        typeof selectedSlot.endDateTimeUtc === 'string' &&
        (selectedSlot.appointmentType === 0 || selectedSlot.appointmentType === 1)
          ? {
              slotId: selectedSlot.slotId,
              startDateTimeUtc: selectedSlot.startDateTimeUtc,
              endDateTimeUtc: selectedSlot.endDateTimeUtc,
              appointmentType: selectedSlot.appointmentType,
            }
          : null,
      preferredSlotId: typeof parsed.preferredSlotId === 'string' ? parsed.preferredSlotId : null,
      insuranceDraft:
        insuranceDraft &&
        typeof insuranceDraft.patientName === 'string' &&
        typeof insuranceDraft.providerName === 'string' &&
        typeof insuranceDraft.memberId === 'string'
          ? {
              patientName: insuranceDraft.patientName,
              providerName: insuranceDraft.providerName,
              memberId: insuranceDraft.memberId,
            }
          : DEFAULT_INSURANCE_DRAFT,
        insuranceResult:
          insuranceResult &&
          typeof insuranceResult.status === 'string' &&
          typeof insuranceResult.disclaimer === 'string' &&
          typeof insuranceResult.isSoftCheckOnly === 'boolean' &&
          typeof insuranceResult.lookupTimedOut === 'boolean'
            ? {
                status: insuranceResult.status,
                disclaimer: insuranceResult.disclaimer,
                isSoftCheckOnly: insuranceResult.isSoftCheckOnly,
                lookupTimedOut: insuranceResult.lookupTimedOut,
              }
            : null,
      latestSlotOptions: Array.isArray(parsed.latestSlotOptions)
        ? parsed.latestSlotOptions.filter(
            (item): item is SlotSearchItem =>
              !!item &&
              typeof item === 'object' &&
              typeof (item as SlotSearchItem).slotId === 'string' &&
              typeof (item as SlotSearchItem).startDateTimeUtc === 'string' &&
              typeof (item as SlotSearchItem).endDateTimeUtc === 'string' &&
              ((item as SlotSearchItem).appointmentType === 0 ||
                (item as SlotSearchItem).appointmentType === 1),
          )
        : [],
      latestConflictMessage:
        typeof parsed.latestConflictMessage === 'string' ? parsed.latestConflictMessage : null,
      appointmentSummaries: Array.isArray(parsed.appointmentSummaries)
        ? parsed.appointmentSummaries.filter(
            (item): item is PatientAppointmentItem =>
              !!item &&
              typeof item === 'object' &&
              typeof (item as PatientAppointmentItem).appointmentId === 'string' &&
              ((item as PatientAppointmentItem).appointmentType === 0 ||
                (item as PatientAppointmentItem).appointmentType === 1) &&
              typeof (item as PatientAppointmentItem).appointmentTypeLabel === 'string' &&
              typeof (item as PatientAppointmentItem).slotStartDateTimeUtc === 'string' &&
              typeof (item as PatientAppointmentItem).slotEndDateTimeUtc === 'string' &&
              typeof (item as PatientAppointmentItem).status === 'string' &&
              typeof (item as PatientAppointmentItem).bookedAtUtc === 'string',
          )
        : [],
      rescheduleIntent:
        rescheduleIntentCandidate &&
        typeof rescheduleIntentCandidate.sourceAppointmentId === 'string' &&
        typeof rescheduleIntentCandidate.slotSearchPath === 'string' &&
        (rescheduleIntentCandidate.appointmentType === 0 ||
          rescheduleIntentCandidate.appointmentType === 1) &&
        typeof rescheduleIntentCandidate.currentSlotStartDateTimeUtc === 'string' &&
        typeof rescheduleIntentCandidate.currentSlotEndDateTimeUtc === 'string' &&
        typeof rescheduleIntentCandidate.createdAtUtc === 'string'
          ? {
              sourceAppointmentId: rescheduleIntentCandidate.sourceAppointmentId,
              slotSearchPath: rescheduleIntentCandidate.slotSearchPath,
              appointmentType: rescheduleIntentCandidate.appointmentType,
              currentSlotStartDateTimeUtc: rescheduleIntentCandidate.currentSlotStartDateTimeUtc,
              currentSlotEndDateTimeUtc: rescheduleIntentCandidate.currentSlotEndDateTimeUtc,
              createdAtUtc: rescheduleIntentCandidate.createdAtUtc,
            }
          : null,
      latestConfirmation:
        confirmation &&
        typeof confirmation.appointmentId === 'string' &&
        typeof confirmation.slotId === 'string' &&
        typeof confirmation.status === 'string' &&
        typeof confirmation.confirmationMessage === 'string' &&
        typeof confirmation.insuranceSummary === 'string' &&
        typeof confirmation.submittedAtUtc === 'string'
          ? {
              appointmentId: confirmation.appointmentId,
              slotId: confirmation.slotId,
              preferredSlotId:
                typeof confirmation.preferredSlotId === 'string' ? confirmation.preferredSlotId : null,
              status: confirmation.status,
              confirmationMessage: confirmation.confirmationMessage,
              insuranceSummary: confirmation.insuranceSummary,
              insuranceResult:
                confirmation.insuranceResult &&
                typeof confirmation.insuranceResult.status === 'string' &&
                typeof confirmation.insuranceResult.disclaimer === 'string' &&
                typeof confirmation.insuranceResult.isSoftCheckOnly === 'boolean' &&
                typeof confirmation.insuranceResult.lookupTimedOut === 'boolean'
                  ? {
                      status: confirmation.insuranceResult.status,
                      disclaimer: confirmation.insuranceResult.disclaimer,
                      isSoftCheckOnly: confirmation.insuranceResult.isSoftCheckOnly,
                      lookupTimedOut: confirmation.insuranceResult.lookupTimedOut,
                    }
                  : {
                      status: 'Not Provided',
                      disclaimer:
                        'This is a soft check only and does not constitute real-time eligibility verification.',
                      isSoftCheckOnly: true,
                      lookupTimedOut: false,
                    },
              submittedAtUtc: confirmation.submittedAtUtc,
            }
          : null,
    }
  } catch {
    return {
      draftFilters: DEFAULT_FILTERS,
      submittedFilters: null,
      selectedSlot: null,
      preferredSlotId: null,
      insuranceDraft: DEFAULT_INSURANCE_DRAFT,
      insuranceResult: null,
      latestSlotOptions: [],
      latestConflictMessage: null,
      latestConfirmation: null,
      appointmentSummaries: [],
      rescheduleIntent: null,
    }
  }
}

export function BookingProvider({ children }: { children: React.ReactNode }) {
  const stored = useMemo(() => readStoredState(), [])
  const [draftFilters, setDraftFiltersState] = useState<SlotSearchFilters>(stored.draftFilters)
  const [submittedFilters, setSubmittedFiltersState] = useState<SlotSearchFilters | null>(
    stored.submittedFilters,
  )
  const [selectedSlot, setSelectedSlot] = useState<SlotSearchItem | null>(stored.selectedSlot)
  const [preferredSlotId, setPreferredSlotId] = useState<string | null>(stored.preferredSlotId)
  const [insuranceDraft, setInsuranceDraft] = useState<InsuranceDraft>(stored.insuranceDraft)
  const [insuranceResult, setInsuranceResult] = useState<InsuranceResultSnapshot | null>(
    stored.insuranceResult,
  )
  const [latestSlotOptions, setLatestSlotOptions] = useState<SlotSearchItem[]>(stored.latestSlotOptions)
  const [latestConflictMessage, setLatestConflictMessage] = useState<string | null>(
    stored.latestConflictMessage,
  )
  const [latestConfirmation, setLatestConfirmation] = useState<BookingConfirmationState | null>(
    stored.latestConfirmation,
  )
  const [appointmentSummaries, setAppointmentSummaries] = useState<PatientAppointmentItem[]>(
    stored.appointmentSummaries,
  )
  const [rescheduleIntent, setRescheduleIntentState] = useState<RescheduleIntent | null>(
    stored.rescheduleIntent,
  )

  useEffect(() => {
    localStorage.setItem(
      STORAGE_KEY,
      JSON.stringify({
        draftFilters,
        submittedFilters,
        selectedSlot,
        preferredSlotId,
        insuranceDraft,
        insuranceResult,
        latestSlotOptions,
        latestConflictMessage,
        latestConfirmation,
        appointmentSummaries,
        rescheduleIntent,
      }),
    )
  }, [
    appointmentSummaries,
    draftFilters,
    insuranceDraft,
    insuranceResult,
    latestConflictMessage,
    latestConfirmation,
    latestSlotOptions,
    preferredSlotId,
    rescheduleIntent,
    selectedSlot,
    submittedFilters,
  ])

  const setDraftFilters = useCallback(
    (next: SlotSearchFilters) => {
      setDraftFiltersState(next)
    },
    [],
  )

  const setSubmittedFilters = useCallback(
    (next: SlotSearchFilters | null) => {
      setSubmittedFiltersState(next)
    },
    [],
  )

  const upsertAppointmentSummary = useCallback((next: PatientAppointmentItem) => {
    setAppointmentSummaries((previous) => {
      const existingIndex = previous.findIndex((item) => item.appointmentId === next.appointmentId)

      if (existingIndex === -1) {
        return [...previous, next]
      }

      return previous.map((item, index) => (index === existingIndex ? { ...item, ...next } : item))
    })
  }, [])

  const updateAppointmentStatus = useCallback((appointmentId: string, nextStatus: string) => {
    setAppointmentSummaries((previous) =>
      previous.map((item) =>
        item.appointmentId === appointmentId
          ? {
              ...item,
              status: nextStatus,
            }
          : item,
      ),
    )
  }, [])

  const setRescheduleIntent = useCallback((next: RescheduleIntent) => {
    setRescheduleIntentState(next)
  }, [])

  const clearRescheduleIntent = useCallback(() => {
    setRescheduleIntentState(null)
  }, [])

  const value = useMemo<BookingContextValue>(
    () => ({
      draftFilters,
      submittedFilters,
      selectedSlot,
      preferredSlotId,
      insuranceDraft,
      insuranceResult,
      latestSlotOptions,
      latestConflictMessage,
      latestConfirmation,
      appointmentSummaries,
      rescheduleIntent,
      refreshIntervalMs: 30000,
      setDraftFilters,
      setSubmittedFilters,
      setSelectedSlot,
      setPreferredSlotId,
      setInsuranceDraft,
      setInsuranceResult,
      setLatestSlotOptions,
      setLatestConflictMessage,
      setLatestConfirmation,
      upsertAppointmentSummary,
      updateAppointmentStatus,
      setRescheduleIntent,
      clearRescheduleIntent,
    }),
    [
      appointmentSummaries,
      clearRescheduleIntent,
      draftFilters,
      insuranceDraft,
      insuranceResult,
      latestConflictMessage,
      latestConfirmation,
      latestSlotOptions,
      preferredSlotId,
      rescheduleIntent,
      selectedSlot,
      setDraftFilters,
      setInsuranceDraft,
      setInsuranceResult,
      setLatestConflictMessage,
      setLatestConfirmation,
      setLatestSlotOptions,
      setPreferredSlotId,
      setRescheduleIntent,
      setSelectedSlot,
      setSubmittedFilters,
      submittedFilters,
      updateAppointmentStatus,
      upsertAppointmentSummary,
    ],
  )

  return <BookingContext.Provider value={value}>{children}</BookingContext.Provider>
}

export function useBookingContext(): BookingContextValue {
  const context = useContext(BookingContext)
  if (!context) {
    throw new Error('useBookingContext must be used within BookingProvider')
  }

  return context
}
