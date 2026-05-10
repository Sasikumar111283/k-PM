import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import ErrorBanner from '../../components/common/ErrorBanner'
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
  type WalkInLinkMode,
  type WalkInPatientMatchResponse,
} from '../../types/walkInBooking'
import '../../styles/accessibility.css'
import '../booking/slot-search.css'
import './walkin-booking.css'

interface OutcomeState {
  type: 'success' | 'error'
  title: string
  message: string
  accountWarning?: string
  queuePosition?: number | null
  noSlot?: boolean
}

const initialAccountValues: OptionalPatientAccountValues = {
  email: '',
  password: '',
  firstName: '',
  lastName: '',
  dateOfBirth: '',
}

function validateForm(values: {
  fullName: string
  phoneNumber: string
  linkMode: WalkInLinkMode
  selectedPatientId: string | null
  createPatientAccount: boolean
  accountValues: OptionalPatientAccountValues
}): Record<string, string> {
  const errors: Record<string, string> = {}

  if (!values.fullName.trim()) {
    errors.fullName = 'Patient full name is required.'
  }

  if (!values.phoneNumber.trim()) {
    errors.phoneNumber = 'Phone number is required.'
  }

  if (values.linkMode === 'link-existing' && !values.selectedPatientId) {
    errors.linkMode = 'Choose a matched patient or switch to create-new mode.'
  }

  if (values.createPatientAccount) {
    if (!values.accountValues.email.trim()) {
      errors.accountEmail = 'Email is required when creating an account.'
    }

    if (!values.accountValues.password.trim()) {
      errors.accountPassword = 'Password is required when creating an account.'
    }

    if (values.accountValues.password.trim() && values.accountValues.password.trim().length < 8) {
      errors.accountPassword = 'Password must be at least 8 characters.'
    }
  }

  return errors
}

export default function WalkInBookingPage() {
  const { session } = useAuthSession()
  const { requestQueueRefresh } = useStaffQueue()

  const [fullName, setFullName] = useState('')
  const [phoneNumber, setPhoneNumber] = useState('')
  const [appointmentType, setAppointmentType] = useState<WalkInAppointmentTypeCode>(0)
  const [queueOnly, setQueueOnly] = useState(false)

  const [linkMode, setLinkMode] = useState<WalkInLinkMode>('create-new')
  const [searchValue, setSearchValue] = useState('')
  const [isSearching, setIsSearching] = useState(false)
  const [matches, setMatches] = useState<WalkInPatientMatchResponse[]>([])
  const [selectedPatientId, setSelectedPatientId] = useState<string | null>(null)

  const [createPatientAccount, setCreatePatientAccount] = useState(false)
  const [accountValues, setAccountValues] = useState<OptionalPatientAccountValues>(initialAccountValues)

  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({})
  const [outcome, setOutcome] = useState<OutcomeState | null>(null)
  const [isSubmitting, setIsSubmitting] = useState(false)

  const mobileGuidanceVisible = useMemo(() => window.matchMedia('(max-width: 767px)').matches, [])

  async function handleSearch(): Promise<void> {
    if (!session?.accessToken || !searchValue.trim()) {
      return
    }

    setIsSearching(true)
    setFieldErrors((previous) => {
      const next = { ...previous }
      delete next.linkMode
      return next
    })

    const result = await searchWalkInPatientMatches(session.accessToken, {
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
        message: 'No existing patients matched the provided search. Continue with create-new mode if needed.',
      })
    } else {
      setOutcome(null)
    }
  }

  function handleAccountFieldChange(field: keyof OptionalPatientAccountValues, value: string): void {
    setAccountValues((previous) => ({
      ...previous,
      [field]: value,
    }))
  }

  function handleLinkModeChange(mode: WalkInLinkMode): void {
    setLinkMode(mode)
    setSelectedPatientId(null)
    setFieldErrors((previous) => {
      const next = { ...previous }
      delete next.linkMode
      return next
    })

    if (mode === 'link-existing') {
      setCreatePatientAccount(false)
    }
  }

  async function handleSubmit(): Promise<void> {
    if (!session?.accessToken) {
      setOutcome({
        type: 'error',
        title: 'Session required',
        message: 'Please sign in again to continue.',
      })
      return
    }

    const validationErrors = validateForm({
      fullName,
      phoneNumber,
      linkMode,
      selectedPatientId,
      createPatientAccount,
      accountValues,
    })

    setFieldErrors(validationErrors)

    if (Object.keys(validationErrors).length > 0) {
      setOutcome({
        type: 'error',
        title: 'Validation required',
        message: 'Review highlighted fields before submitting.',
      })
      return
    }

    const request: CreateWalkInBookingRequest = {
      fullName: fullName.trim(),
      phoneNumber: phoneNumber.trim(),
      queueOnly,
      appointmentType,
      linkMode: toApiLinkMode(linkMode),
      existingPatientId: linkMode === 'link-existing' ? selectedPatientId ?? undefined : undefined,
      createPatientAccount,
      account: createPatientAccount
        ? {
            email: accountValues.email.trim(),
            password: accountValues.password,
            firstName: accountValues.firstName.trim() || undefined,
            lastName: accountValues.lastName.trim() || undefined,
            dateOfBirth: accountValues.dateOfBirth || undefined,
          }
        : undefined,
    }

    setIsSubmitting(true)
    setOutcome(null)

    const result = await createWalkInBooking(session.accessToken, request)

    setIsSubmitting(false)

    if (!result.ok) {
      setOutcome({
        type: 'error',
        title: 'Walk-in booking failed',
        message: result.error.message,
      })
      return
    }

    requestQueueRefresh()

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
  }

  return (
    <section className="slot-search-page walkin-page" aria-labelledby="walkin-page-title">
      <header className="slot-search-header walkin-header">
        <div>
          <h1 id="walkin-page-title">Walk-in Booking</h1>
          <p>SCR-014: Create walk-in bookings with link-or-create patient handling.</p>
        </div>
      </header>

      {mobileGuidanceVisible && (
        <div className="slot-banner slot-banner-info" role="status" aria-live="polite">
          Mobile view shows a compact summary. Complete walk-in booking on desktop for full workflow controls.
        </div>
      )}

      {fieldErrors.linkMode && (
        <ErrorBanner
          title="Patient selection required"
          message={fieldErrors.linkMode}
          onDismiss={() => {
            setFieldErrors((previous) => {
              const next = { ...previous }
              delete next.linkMode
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
        fullName={fullName}
        phoneNumber={phoneNumber}
        appointmentType={appointmentType}
        queueOnly={queueOnly}
        noSlotMessageVisible={queueOnly}
        isSubmitting={isSubmitting}
        errors={fieldErrors}
        onFullNameChange={setFullName}
        onPhoneNumberChange={setPhoneNumber}
        onAppointmentTypeChange={setAppointmentType}
        onQueueOnlyChange={setQueueOnly}
        onSubmit={handleSubmit}
      >
        <WalkInPatientMatchPicker
          linkMode={linkMode}
          onLinkModeChange={handleLinkModeChange}
          searchValue={searchValue}
          onSearchValueChange={setSearchValue}
          onSearch={handleSearch}
          isSearching={isSearching}
          matches={matches}
          selectedPatientId={selectedPatientId}
          onSelectPatient={setSelectedPatientId}
          disabled={isSubmitting}
        />

        <section className="walkin-card walkin-toggle-card" aria-labelledby="walkin-account-toggle-heading">
          <h2 id="walkin-account-toggle-heading">Account option</h2>
          <label htmlFor="walkin-account-toggle" className="walkin-account-toggle">
            <input
              id="walkin-account-toggle"
              type="checkbox"
              checked={createPatientAccount}
              onChange={(event) => setCreatePatientAccount(event.target.checked)}
              disabled={isSubmitting || linkMode === 'link-existing'}
            />
            Create patient account during walk-in booking
          </label>
          {linkMode === 'link-existing' && (
            <p className="walkin-helper">Account creation is disabled while linking to an existing patient profile.</p>
          )}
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
