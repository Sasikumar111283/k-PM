import { useCallback, useEffect, useMemo, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import ManualIntakeForm from '../../components/intake/ManualIntakeForm'
import ManualSwitchBanner from '../../components/intake/ManualSwitchBanner'
import { IntakeProvider, useIntakeContext } from '../../context/IntakeContext'
import { useAuthSession } from '../../context/AuthSessionContext'
import { useBookingContext } from '../../context/BookingContext'
import {
  getManualIntakeAvailability,
  loadManualIntake,
  submitManualIntake,
} from '../../services/manualIntakeApi'
import { loadIntakeForEdit, saveIntakeEdit } from '../../services/intakeEditApi'
import {
  type ManualIntakeFormData,
  type ManualIntakeValidationError,
} from '../../types/manualIntake'
import '../../styles/accessibility.css'
import '../../components/intake/manual-intake.css'

function formatAppointmentMetadata(value: string | undefined, fallbackLabel: string): string {
  if (!value) {
    return fallbackLabel
  }

  return new Date(value).toLocaleDateString([], {
    month: 'short',
    day: 'numeric',
    year: 'numeric',
  })
}

function formatPatientInitials(firstName?: string, lastName?: string): string {
  const initials = `${firstName?.[0] ?? ''}${lastName?.[0] ?? ''}`.trim()
  return initials || 'PT'
}

function toFieldName(field: string): keyof ManualIntakeFormData | null {
  const normalized = field.toLowerCase()

  if (normalized === 'medicalhistory') return 'medicalHistory'
  if (normalized === 'medications') return 'medications'
  if (normalized === 'allergies') return 'allergies'
  if (normalized === 'symptoms') return 'symptoms'
  if (normalized === 'vitals') return 'vitals'
  return null
}

function mapFieldErrors(errors: ManualIntakeValidationError[]): Record<string, string> {
  return errors.reduce<Record<string, string>>((acc, error) => {
    const field = toFieldName(error.field)
    if (field) {
      acc[field] = error.message
    }
    return acc
  }, {})
}

function buildClientValidationErrors(
  formData: ManualIntakeFormData,
): ManualIntakeValidationError[] {
  const requiredFields: Array<{
    field: keyof ManualIntakeFormData
    emptyMessage: string
    minLengthMessage: string
  }> = [
    {
      field: 'medicalHistory',
      emptyMessage: 'Medical history is required.',
      minLengthMessage: 'Medical history must be at least 5 characters.',
    },
    {
      field: 'medications',
      emptyMessage: 'Current medications are required.',
      minLengthMessage: 'Medications must be at least 5 characters.',
    },
    {
      field: 'allergies',
      emptyMessage: 'Allergies are required.',
      minLengthMessage: 'Allergies must be at least 5 characters.',
    },
    {
      field: 'symptoms',
      emptyMessage: 'Current symptoms are required.',
      minLengthMessage: 'Symptoms must be at least 5 characters.',
    },
  ]

  return requiredFields.flatMap(({ field, emptyMessage, minLengthMessage }) => {
    const value = formData[field].trim()

    if (value.length === 0) {
      return [{ code: 'VALIDATION_ERROR', field, message: emptyMessage }]
    }

    if (value.length < 5) {
      return [{ code: 'VALIDATION_ERROR', field, message: minLengthMessage }]
    }

    return []
  })
}

function ManualIntakeInner() {
  const navigate = useNavigate()
  const { session: authSession, profileSnapshot } = useAuthSession()
  const { appointmentSummaries } = useBookingContext()
  const {
    manualDraft,
    setManualDraft,
    setManualDraftField,
    clearManualDraft,
    setIntakeMode,
  } = useIntakeContext()
  const { appointmentId } = useParams<{ appointmentId: string }>()

  const [formData, setFormData] = useState<ManualIntakeFormData>(manualDraft)
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({})
  const [summaryErrors, setSummaryErrors] = useState<ManualIntakeValidationError[]>([])
  const [isLoading, setIsLoading] = useState(true)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [loadError, setLoadError] = useState<string | null>(null)
  const [successMessage, setSuccessMessage] = useState<string | null>(null)
  const [fallbackMessage, setFallbackMessage] = useState<string | null>(null)
  const [isEditMode, setIsEditMode] = useState(false)
  const [showSuccessToast, setShowSuccessToast] = useState(false)

  const hasToken = Boolean(authSession?.accessToken)
  const validAppointmentId = Boolean(appointmentId)

  const titleSubtext = useMemo(() => {
    return isEditMode
      ? 'Edit your previously submitted intake details. Required fields are marked with *.'
      : 'Complete your health intake details. Required fields are marked with *.'
  }, [isEditMode])

  const appointmentSummary = useMemo(
    () => appointmentSummaries.find((item) => item.appointmentId === appointmentId) ?? null,
    [appointmentId, appointmentSummaries],
  )
  const appointmentLabel = appointmentSummary?.appointmentTypeLabel ?? 'General Check-up'
  const appointmentDateLabel = formatAppointmentMetadata(
    appointmentSummary?.slotStartDateTimeUtc,
    'Jan 22, 2026',
  )
  const patientInitials = formatPatientInitials(profileSnapshot?.firstName, profileSnapshot?.lastName)

  useEffect(() => {
    const rawAccessToken = authSession?.accessToken
    const currentAppointmentId = appointmentId

    if (
      !hasToken ||
      !validAppointmentId ||
      !currentAppointmentId ||
      typeof rawAccessToken !== 'string' ||
      rawAccessToken.length === 0
    ) {
      setIsLoading(false)
      return
    }
    const accessToken = rawAccessToken
    const appointmentIdValue: string = currentAppointmentId

    let isMounted = true

    async function load() {
      setIsLoading(true)
      setLoadError(null)

      // Try to load for edit first (checks if existing submitted intake exists)
      const editLoadResult = await loadIntakeForEdit(accessToken, appointmentIdValue)
      if (!isMounted) return

      if (!editLoadResult.ok) {
        setLoadError(editLoadResult.error.message)
        setIsLoading(false)
        return
      }

      const editLoadData = editLoadResult.data

      // If no existing record, fall back to initial intake load
      if (!editLoadData.hasExistingRecord) {
        const initialLoadResult = await loadManualIntake(accessToken, appointmentIdValue)
        if (!isMounted) return

        if (!initialLoadResult.ok) {
          setLoadError(initialLoadResult.error.message)
          setIsLoading(false)
          return
        }

        const payload = initialLoadResult.data
        const loadedDraft: ManualIntakeFormData = {
          medicalHistory: payload.data?.medicalHistory ?? '',
          medications: payload.data?.medications ?? '',
          allergies: payload.data?.allergies ?? '',
          symptoms: payload.data?.symptoms ?? '',
          vitals: payload.data?.vitals ?? '',
        }

        setFormData(loadedDraft)
        setManualDraft(loadedDraft)
        setIsEditMode(false)

        const shouldForceManual =
          payload.availability.activeMode === 'manual' || !payload.availability.isAiAvailable
        if (shouldForceManual) {
          setIntakeMode('manual')
          setFallbackMessage(
            payload.availability.message ??
              'AI assistant is currently unavailable. Manual intake is active for this visit.',
          )
        }

        setIsLoading(false)
        return
      }

      // Existing record found — edit mode
      const loadedDraft: ManualIntakeFormData = {
        medicalHistory: editLoadData.medicalHistory ?? '',
        medications: editLoadData.medications ?? '',
        allergies: editLoadData.allergies ?? '',
        symptoms: editLoadData.symptoms ?? '',
        vitals: editLoadData.vitals ?? '',
      }

      setFormData(loadedDraft)
      setManualDraft(loadedDraft)
      setIsEditMode(true)
      setIntakeMode('manual')

      setIsLoading(false)
    }

    void load()

    return () => {
      isMounted = false
    }
  }, [authSession?.accessToken, appointmentId, hasToken, setIntakeMode, setManualDraft, validAppointmentId])

  const handleChange = useCallback(
    (field: keyof ManualIntakeFormData, value: string) => {
      setFormData((prev) => ({ ...prev, [field]: value }))
      setManualDraftField(field, value)

      if (fieldErrors[field]) {
        setFieldErrors((prev) => {
          const next = { ...prev }
          delete next[field]
          return next
        })
      }
    },
    [fieldErrors, setManualDraftField],
  )

  const handleSubmit = useCallback(async () => {
    if (!authSession?.accessToken || !appointmentId) {
      setLoadError('Authentication is required to submit intake.')
      return
    }

    const clientValidationErrors = buildClientValidationErrors(formData)
    if (clientValidationErrors.length > 0) {
      setFieldErrors(mapFieldErrors(clientValidationErrors))
      setSummaryErrors(clientValidationErrors)
      setSuccessMessage(null)
      return
    }

    setIsSubmitting(true)
    setFieldErrors({})
    setSummaryErrors([])
    setSuccessMessage(null)

    // Edit mode: save changes to existing record
    if (isEditMode) {
      const editResult = await saveIntakeEdit(authSession.accessToken, appointmentId, {
        vitals: formData.vitals || null,
        medicalHistory: formData.medicalHistory || null,
        medications: formData.medications || null,
        allergies: formData.allergies || null,
      })

      if (!editResult.ok) {
        const validationErrors = editResult.error.validationErrors ?? []
        if (validationErrors.length > 0) {
          const normalizedValidationErrors: ManualIntakeValidationError[] = validationErrors.map((item) => ({
            code: 'VALIDATION_ERROR',
            field: item.field,
            message: item.message,
          }))

          setSummaryErrors(normalizedValidationErrors)
          setFieldErrors(mapFieldErrors(normalizedValidationErrors))
        } else {
          setSummaryErrors([
            { code: 'EDIT_ERROR', field: 'general', message: editResult.error.message },
          ])
        }

        setIsSubmitting(false)
        return
      }

      // AC-2: Show success toast for 4 seconds on edit save
      setIsSubmitting(false)
      setShowSuccessToast(true)
      setTimeout(() => setShowSuccessToast(false), 4000)
      setSuccessMessage('Your intake changes have been saved successfully.')

      return
    }

    // Initial submit: create new record
    const result = await submitManualIntake(authSession.accessToken, appointmentId, formData)

    if (!result.ok) {
      const validationErrors = result.error.validationErrors ?? []
      if (validationErrors.length > 0) {
        setSummaryErrors(validationErrors)
        setFieldErrors(mapFieldErrors(validationErrors))
      } else {
        setSummaryErrors([
          { code: 'SUBMIT_ERROR', field: 'general', message: result.error.message },
        ])
      }

      setIsSubmitting(false)
      return
    }

    setIsSubmitting(false)
    setIsEditMode(result.data.isEditMode)
    setSuccessMessage(
      result.data.isEditMode
        ? 'Manual intake updated successfully.'
        : 'Manual intake submitted successfully.',
    )
    clearManualDraft()
  }, [appointmentId, authSession?.accessToken, clearManualDraft, formData, isEditMode])

  const handleCancel = useCallback(() => {
    navigate('/patient/appointments')
  }, [navigate])

  const handleSwitchToAi = useCallback(async () => {
    if (!appointmentId || !authSession?.accessToken) {
      navigate('/patient/intake', { state: { forceAi: true } })
      return
    }

    const availability = await getManualIntakeAvailability(authSession.accessToken, appointmentId)
    if (!availability.ok || !availability.data.isAiAvailable) {
      setFallbackMessage(
        availability.ok
          ? availability.data.message ?? 'AI assistant is currently unavailable. Continue with manual intake.'
          : 'AI assistant is currently unavailable. Continue with manual intake.',
      )
      setIntakeMode('manual')
      navigate(`/patient/intake/${appointmentId}`, {
        state: {
          forceAi: true,
          availabilityWarning:
            availability.ok
              ? availability.data.message ?? 'AI assistant may be limited right now.'
              : 'Could not verify AI availability right now.',
        },
      })
      return
    }

    setIntakeMode('ai')
    navigate(`/patient/intake/${appointmentId}`, { state: { forceAi: true } })
  }, [appointmentId, authSession?.accessToken, navigate, setIntakeMode])

  if (!appointmentId) {
    return (
      <div className="manual-intake-page">
        <div className="manual-intake-content">
          <div className="manual-intake-validation-summary" role="alert">
            Appointment ID is required to open manual intake.
          </div>
        </div>
      </div>
    )
  }

  return (
    <div className="manual-intake-page">
      <header className="manual-intake-header">
        <div className="manual-intake-header-info">
          <h1>Health Intake</h1>
          <p>{`${appointmentLabel} · ${appointmentDateLabel}`}</p>
        </div>
        <div className="manual-intake-header-actions">
          <div role="group" aria-label="Intake method" className="intake-mode-toggle">
            <button
              type="button"
              className="intake-mode-btn"
              aria-pressed={false}
              onClick={handleSwitchToAi}
            >
              AI Chat
            </button>
            <button type="button" className="intake-mode-btn active" aria-pressed={true}>
              Manual Form
            </button>
          </div>
          <span className="manual-intake-role-badge">Patient</span>
          <div className="manual-intake-avatar" aria-hidden={true}>{patientInitials}</div>
        </div>
      </header>

      <div className="manual-intake-content">
        {fallbackMessage && (
          <ManualSwitchBanner
            appointmentId={appointmentId}
            onSwitch={handleSwitchToAi}
            variant="auto-activated"
            message={fallbackMessage}
            ctaLabel="Switch to AI Chat"
          />
        )}

        <h2>Health Intake Form</h2>
        <p>{`${appointmentLabel} on ${appointmentDateLabel}. ${titleSubtext}`}</p>

        {isLoading ? <div className="manual-intake-alert">Loading your intake details...</div> : null}
        {loadError ? (
          <div className="manual-intake-validation-summary" role="alert">
            {loadError}
          </div>
        ) : null}
        {successMessage && showSuccessToast ? (
          <div className="manual-intake-success" role="status" aria-live="polite">
            {successMessage}
          </div>
        ) : null}

        {!isLoading ? (
          <ManualIntakeForm
            formData={formData}
            fieldErrors={fieldErrors}
            summaryErrors={summaryErrors}
            isSubmitting={isSubmitting}
            isEditMode={isEditMode}
            onChange={handleChange}
            onSubmit={handleSubmit}
            onCancel={handleCancel}
          />
        ) : null}
      </div>
    </div>
  )
}

export default function ManualIntakePage() {
  const { appointmentId } = useParams<{ appointmentId: string }>()

  if (!appointmentId) {
    return (
      <div className="manual-intake-page">
        <div className="manual-intake-content">
          <div className="manual-intake-validation-summary" role="alert">
            Appointment ID is required to start intake.
          </div>
        </div>
      </div>
    )
  }

  return (
    <IntakeProvider appointmentId={appointmentId}>
      <ManualIntakeInner />
    </IntakeProvider>
  )
}
