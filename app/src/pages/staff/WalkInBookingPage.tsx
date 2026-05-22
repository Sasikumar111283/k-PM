import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import ErrorBanner from '../../components/common/ErrorBanner'
import DesktopRecommendedNotice from '../../components/responsive/DesktopRecommendedNotice'
import OptionalPatientAccountFields, {
  type OptionalPatientAccountValues,
} from '../../components/walkin/OptionalPatientAccountFields'
import WalkInBookingForm from '../../components/walkin/WalkInBookingForm'
import WalkInPatientMatchPicker from '../../components/walkin/WalkInPatientMatchPicker'
import { useAuthSession } from '../../context/AuthSessionContext'
import { useStaffQueue } from '../../context/StaffQueueContext'
import { createWalkInBooking, searchWalkInPatientMatches } from '../../services/walkInBookingApi'
import {
  toApiLinkMode,
  type CreateWalkInBookingRequest,
  type WalkInAppointmentTypeCode,
  type WalkInPatientMatchResponse,
} from '../../types/walkInBooking'
import '../../styles/accessibility.css'
import '../../components/booking/slot-search.css'
import './walkin-booking.css'

interface OutcomeState {
  type: 'success' | 'error'
  title: string
  message: string
  accountWarning?: string
  queuePosition?: number | null
  noSlot?: boolean
}

interface MissingRequirement {
  key: string
  label: string
  targetId: string
}

interface StaffDashboardWalkInPayload {
  appointmentId: string | null
  patientId: string | null
  patientName: string
  patientReference: string
  appointmentType: string
  providerName: string
  slotStartDateTimeUtc: string
  status: string
  intakeStatus: 'Pending' | 'Done'
  createdAtUtc: string
}

const missingRequirementConfig: Record<string, { label: string; targetId: string }> = {
  selectedPatientId: {
    label: 'select an existing patient or enable new patient fields',
    targetId: 'walkin-account-toggle',
  },
  accountFirstName: {
    label: 'first name',
    targetId: 'walkin-account-first-name',
  },
  accountLastName: {
    label: 'last name',
    targetId: 'walkin-account-last-name',
  },
  accountDateOfBirth: {
    label: 'date of birth',
    targetId: 'walkin-account-dob',
  },
  accountPhoneNumber: {
    label: 'phone number',
    targetId: 'walkin-account-phone',
  },
  provider: {
    label: 'provider',
    targetId: 'walkin-provider',
  },
  appointmentDate: {
    label: 'appointment date',
    targetId: 'walkin-appointment-date',
  },
  appointmentTime: {
    label: 'time slot',
    targetId: 'walkin-appointment-time',
  },
}

const authSessionStorageKey = 'propeliq.auth.session.v1'
const staffDashboardRefreshSignalStorageKey = 'propeliq.staff.dashboard.refresh.v1'
const staffDashboardLatestWalkInStorageKey = 'propeliq.staff.dashboard.latest-walkin.v1'

const initialAccountValues: OptionalPatientAccountValues = {
  email: '',
  firstName: '',
  lastName: '',
  dateOfBirth: '',
  phoneNumber: '',
}

export function generateCompliantTemporaryPassword(): string {
  const entropy = typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function'
    ? crypto.randomUUID().replace(/-/g, '').slice(0, 10)
    : `${Date.now()}${Math.random().toString(36).slice(2, 8)}`

  // Matches backend Identity requirements: upper/lower/digit/non-alphanumeric and length >= 8.
  return `W!${entropy}a1`
}

function toAppointmentTypeLabel(value: WalkInAppointmentTypeCode): string {
  return value === 1 ? 'Urgent Care' : 'General Check-up'
}

function toWalkInSlotStartIso(appointmentDate: string, appointmentTime: string): string {
  const timePart = appointmentTime.split('(')[0].trim()
  const parsed = /^([0-9]{1,2}):([0-9]{2})\s*(AM|PM)$/i.exec(timePart)

  if (!parsed) {
    return new Date(`${appointmentDate}T09:00:00`).toISOString()
  }

  const rawHour = Number(parsed[1])
  const minute = Number(parsed[2])
  const meridian = parsed[3].toUpperCase()
  let hour = rawHour % 12

  if (meridian === 'PM') {
    hour += 12
  }

  return new Date(
    `${appointmentDate}T${String(hour).padStart(2, '0')}:${String(minute).padStart(2, '0')}:00`,
  ).toISOString()
}

function validateForm(values: {
  selectedPatientId: string | null
  createPatientAccount: boolean
  accountValues: OptionalPatientAccountValues
  provider: string
  appointmentDate: string
  appointmentTime: string
}): Record<string, string> {
  const errors: Record<string, string> = {}

  if (!values.selectedPatientId && !values.createPatientAccount) {
    errors.selectedPatientId = 'Search and select an existing patient or enable new patient creation.'
  }

  if (values.createPatientAccount) {
    if (!values.accountValues.firstName.trim()) {
      errors.accountFirstName = 'First name is required.'
    }

    if (!values.accountValues.lastName.trim()) {
      errors.accountLastName = 'Last name is required.'
    }

    if (!values.accountValues.dateOfBirth.trim()) {
      errors.accountDateOfBirth = 'Date of birth is required.'
    }

    if (!values.accountValues.phoneNumber.trim()) {
      errors.accountPhoneNumber = 'Phone number is required.'
    }
  }

  if (!values.provider.trim()) {
    errors.provider = 'Provider is required.'
  }

  if (!values.appointmentDate.trim()) {
    errors.appointmentDate = 'Date is required.'
  }

  if (!values.appointmentTime.trim()) {
    errors.appointmentTime = 'Time slot is required.'
  }

  return errors
}

export default function WalkInBookingPage() {
  const navigate = useNavigate()
  const { session, sessionTimeout, signOut } = useAuthSession()
  const { requestQueueRefresh } = useStaffQueue()

  const [appointmentType, setAppointmentType] = useState<WalkInAppointmentTypeCode>(0)
  const [provider, setProvider] = useState('')
  const [appointmentDate, setAppointmentDate] = useState(() => new Date().toISOString().slice(0, 10))
  const [appointmentTime, setAppointmentTime] = useState('')
  const [staffNotes, setStaffNotes] = useState('')
  const [insuranceProvider, setInsuranceProvider] = useState('')
  const [memberId, setMemberId] = useState('')

  const [searchValue, setSearchValue] = useState('')
  const [isSearching, setIsSearching] = useState(false)
  const [matches, setMatches] = useState<WalkInPatientMatchResponse[]>([])
  const [selectedPatientId, setSelectedPatientId] = useState<string | null>(null)

  const [createPatientAccount, setCreatePatientAccount] = useState(false)
  const [accountValues, setAccountValues] = useState<OptionalPatientAccountValues>(initialAccountValues)

  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({})
  const [outcome, setOutcome] = useState<OutcomeState | null>(null)
  const [isSubmitting, setIsSubmitting] = useState(false)

  const missingRequirements = (() => {
    const validationErrors = validateForm({
      selectedPatientId,
      createPatientAccount,
      accountValues,
      provider,
      appointmentDate,
      appointmentTime,
    })

    return Object.keys(validationErrors).map((key) => {
      const config = missingRequirementConfig[key]

      return {
        key,
        label: config?.label ?? key,
        targetId: config?.targetId ?? 'walkin-page-title',
      }
    })
  })() as MissingRequirement[]

  function focusFieldById(fieldId: string): void {
    const target = document.getElementById(fieldId)

    if (!target) {
      return
    }

    target.scrollIntoView({ behavior: 'smooth', block: 'center' })

    if ('focus' in target && typeof target.focus === 'function') {
      target.focus()
    }
  }

  function clearFieldError(field: string): void {
    setFieldErrors((previous) => {
      if (!previous[field]) {
        return previous
      }

      const next = { ...previous }
      delete next[field]
      return next
    })
  }

  useEffect(() => {
    if (outcome?.type !== 'error') {
      return
    }

    window.scrollTo({ top: 0, behavior: 'smooth' })
  }, [outcome])

  async function getLatestAccessToken(): Promise<string | null> {
    if (!session?.accessToken) {
      return null
    }

    const expiresAtUtc = Date.parse(session.accessTokenExpiresAtUtc)
    const isExpiringSoon = Number.isFinite(expiresAtUtc) && expiresAtUtc <= Date.now() + 60_000

    if (isExpiringSoon) {
      await sessionTimeout.staySignedIn()
    }

    try {
      const rawValue = localStorage.getItem(authSessionStorageKey)
      if (!rawValue) {
        return session.accessToken
      }

      const parsed = JSON.parse(rawValue) as { accessToken?: string }
      return parsed.accessToken ?? session.accessToken
    } catch {
      return session.accessToken
    }
  }

  async function handleSearch(): Promise<void> {
    if (!searchValue.trim()) {
      return
    }

    let accessToken: string | null = null

    try {
      accessToken = await getLatestAccessToken()
    } catch {
      setOutcome({
        type: 'error',
        title: 'Session refresh failed',
        message: 'Unable to refresh your session. Please sign in again.',
      })
      signOut('session-expired')
      return
    }

    if (!accessToken) {
      setOutcome({
        type: 'error',
        title: 'Session required',
        message: 'Please sign in again to continue.',
      })
      return
    }

    setIsSearching(true)
    setFieldErrors((previous) => {
      const next = { ...previous }
      delete next.selectedPatientId
      return next
    })

    const result = await searchWalkInPatientMatches(accessToken, {
      name: searchValue,
      phone: searchValue,
    })

    setIsSearching(false)

    if (!result.ok) {
      setOutcome({
        type: 'error',
        title: 'Unable to search matches',
        message: result.error.message,
      })
      return
    }

    setMatches(result.data)

    if (result.data.length === 0) {
      setOutcome({
        type: 'error',
        title: 'No matches found',
        message: 'No existing patients matched the provided search. Enable new patient creation if needed.',
      })
    } else {
      setOutcome(null)
      if (result.data.length === 1) {
        setSelectedPatientId(result.data[0].patientId)
      }
    }
  }

  function handleAccountFieldChange(field: keyof OptionalPatientAccountValues, value: string): void {
    const accountFieldErrorMap: Record<keyof OptionalPatientAccountValues, string> = {
      email: 'accountEmail',
      firstName: 'accountFirstName',
      lastName: 'accountLastName',
      dateOfBirth: 'accountDateOfBirth',
      phoneNumber: 'accountPhoneNumber',
    }

    setAccountValues((previous) => ({
      ...previous,
      [field]: value,
    }))

    clearFieldError(accountFieldErrorMap[field])
  }

  function handleSelectPatient(patientId: string): void {
    setSelectedPatientId(patientId)
    setCreatePatientAccount(false)
    setFieldErrors((previous) => {
      const next = { ...previous }
      delete next.selectedPatientId
      return next
    })
  }

  async function handleSubmit(): Promise<void> {
    if (isSubmitting) {
      return
    }

    let accessToken: string | null = null

    try {
      accessToken = await getLatestAccessToken()
    } catch {
      setOutcome({
        type: 'error',
        title: 'Session refresh failed',
        message: 'Unable to refresh your session. Please sign in again.',
      })
      signOut('session-expired')
      return
    }

    if (!accessToken) {
      setOutcome({
        type: 'error',
        title: 'Session required',
        message: 'Please sign in again to continue.',
      })
      return
    }

    const validationErrors = validateForm({
      selectedPatientId,
      createPatientAccount,
      accountValues,
      provider,
      appointmentDate,
      appointmentTime,
    })

    setFieldErrors(validationErrors)

    if (Object.keys(validationErrors).length > 0) {
      setOutcome({
        type: 'error',
        title: 'Validation required',
        message: 'Review highlighted fields before submitting.',
      })

      const firstMissingKey = Object.keys(validationErrors)[0]
      const firstTargetId = missingRequirementConfig[firstMissingKey]?.targetId

      if (firstTargetId) {
        focusFieldById(firstTargetId)
      }

      return
    }

    const selectedPatient = selectedPatientId
      ? matches.find((match) => match.patientId === selectedPatientId) ?? null
      : null

    const patientFullName = selectedPatient
      ? selectedPatient.fullName
      : `${accountValues.firstName.trim()} ${accountValues.lastName.trim()}`.trim()

    const patientPhoneNumber = selectedPatient?.phoneNumber?.trim() || accountValues.phoneNumber.trim()
    const patientEmail = accountValues.email.trim()
      || `walkin-${patientPhoneNumber.replace(/\D/g, '') || Date.now()}@local.invalid`

    const request: CreateWalkInBookingRequest = {
      fullName: patientFullName,
      phoneNumber: patientPhoneNumber,
      // Use appointment mode so successful walk-ins appear on the staff dashboard feed.
      queueOnly: false,
      appointmentType,
      linkMode: toApiLinkMode(selectedPatientId ? 'link-existing' : 'create-new'),
      existingPatientId: selectedPatientId ?? undefined,
      createPatientAccount,
      account: createPatientAccount
        ? {
            email: patientEmail,
            password: generateCompliantTemporaryPassword(),
            firstName: accountValues.firstName.trim() || undefined,
            lastName: accountValues.lastName.trim() || undefined,
            dateOfBirth: accountValues.dateOfBirth || undefined,
          }
        : undefined,
    }

    setIsSubmitting(true)
    setOutcome(null)

    const result = await createWalkInBooking(accessToken, request)

    setIsSubmitting(false)

    if (!result.ok) {
      if (result.error.status === 401) {
        setOutcome({
          type: 'error',
          title: 'Session expired',
          message: 'Your session expired while submitting. Please sign in again.',
        })
        signOut('session-expired')
        return
      }

      setOutcome({
        type: 'error',
        title: 'Walk-in booking failed',
        message: result.error.message,
      })
      return
    }

    requestQueueRefresh()

    const latestWalkInPayload: StaffDashboardWalkInPayload = {
      appointmentId: result.data.appointmentId,
      patientId: result.data.patientId,
      patientName: patientFullName,
      patientReference: selectedPatientId ? 'PATIENT MATCH' : 'WALK-IN',
      appointmentType: toAppointmentTypeLabel(appointmentType),
      providerName: provider,
      slotStartDateTimeUtc: toWalkInSlotStartIso(appointmentDate, appointmentTime),
      status: result.data.appointmentStatus ?? 'WalkInConfirmed',
      intakeStatus: 'Pending',
      createdAtUtc: new Date().toISOString(),
    }

    localStorage.setItem(staffDashboardLatestWalkInStorageKey, JSON.stringify(latestWalkInPayload))
    localStorage.setItem(staffDashboardRefreshSignalStorageKey, new Date().toISOString())

    const accountWarning = result.data.accountFailureMessage
      ? `Booking succeeded, but account creation failed: ${result.data.accountFailureMessage}`
      : undefined

    setOutcome({
      type: 'success',
      title: 'Walk-in booking created',
      message: result.data.message,
      accountWarning,
      queuePosition: result.data.queuePosition,
      noSlot: result.data.assignedSlotId === null,
    })

    setFieldErrors({})
    navigate('/staff/dashboard')
  }

  return (
    <section className="slot-search-page walkin-page" aria-labelledby="walkin-page-title">
      <header className="slot-search-header walkin-header">
        <div>
          <h1 id="walkin-page-title">Walk-in Booking</h1>
          <p>Register a patient and book a same-day slot.</p>
        </div>
      </header>

      <DesktopRecommendedNotice
        heading="Desktop recommended."
        details="Use desktop for the full walk-in workflow with patient lookup, booking details, and insurance."
      />

      {fieldErrors.selectedPatientId && (
        <ErrorBanner
          title="Patient selection required"
          message={fieldErrors.selectedPatientId}
          onDismiss={() => {
            setFieldErrors((previous) => {
              const next = { ...previous }
              delete next.selectedPatientId
              return next
            })
          }}
        />
      )}

      {outcome?.type === 'error' && (
        <ErrorBanner
          title={outcome.title}
          message={outcome.message}
          onDismiss={() => setOutcome(null)}
        />
      )}

      {outcome?.type === 'success' && (
        <div className="slot-banner slot-banner-success" role="status" aria-live="polite">
          <p className="walkin-outcome-title">{outcome.title}</p>
          <p>{outcome.message}</p>
          {typeof outcome.queuePosition === 'number' && (
            <p>Queue position assigned: #{outcome.queuePosition}</p>
          )}
          {outcome.noSlot && (
            <p>No slot was assigned. Patient is queued in no-slot mode for same-day handling.</p>
          )}
          {outcome.accountWarning && <p className="walkin-account-warning">{outcome.accountWarning}</p>}
          <div className="walkin-success-actions">
            <Link to="/staff/dashboard" className="slot-button-secondary">
              Return to staff dashboard
            </Link>
          </div>
        </div>
      )}

      <WalkInBookingForm
        appointmentType={appointmentType}
        provider={provider}
        appointmentDate={appointmentDate}
        appointmentTime={appointmentTime}
        staffNotes={staffNotes}
        insuranceProvider={insuranceProvider}
        memberId={memberId}
        isSubmitting={isSubmitting}
        missingRequirements={missingRequirements}
        onMissingRequirementClick={focusFieldById}
        errors={fieldErrors}
        onAppointmentTypeChange={setAppointmentType}
        onProviderChange={(value) => {
          setProvider(value)
          clearFieldError('provider')
        }}
        onAppointmentDateChange={(value) => {
          setAppointmentDate(value)
          clearFieldError('appointmentDate')
        }}
        onAppointmentTimeChange={(value) => {
          setAppointmentTime(value)
          clearFieldError('appointmentTime')
        }}
        onStaffNotesChange={setStaffNotes}
        onInsuranceProviderChange={setInsuranceProvider}
        onMemberIdChange={setMemberId}
        onSubmit={handleSubmit}
      >
        <WalkInPatientMatchPicker
          searchValue={searchValue}
          onSearchValueChange={setSearchValue}
          onSearch={handleSearch}
          isSearching={isSearching}
          matches={matches}
          selectedPatientId={selectedPatientId}
          onSelectPatient={handleSelectPatient}
          disabled={isSubmitting}
        />

        <section className="walkin-card walkin-toggle-card" aria-labelledby="walkin-account-toggle-heading">
          <h2 id="walkin-account-toggle-heading">Create a new patient account for this walk-in</h2>
          <label htmlFor="walkin-account-toggle" className="walkin-account-toggle">
            <input
              id="walkin-account-toggle"
              type="checkbox"
              checked={createPatientAccount}
              onChange={(event) => {
                setCreatePatientAccount(event.target.checked)
                if (event.target.checked) {
                  setSelectedPatientId(null)
                  clearFieldError('selectedPatientId')
                } else {
                  clearFieldError('accountFirstName')
                  clearFieldError('accountLastName')
                  clearFieldError('accountDateOfBirth')
                  clearFieldError('accountPhoneNumber')
                }
              }}
              disabled={isSubmitting}
            />
            Show new patient fields
          </label>
          <p className="walkin-helper">Leave blank to create a new patient record.</p>
        </section>

        <OptionalPatientAccountFields
          enabled={createPatientAccount}
          values={accountValues}
          errors={fieldErrors}
          onChange={handleAccountFieldChange}
          disabled={isSubmitting}
        />
      </WalkInBookingForm>
    </section>
  )
}
