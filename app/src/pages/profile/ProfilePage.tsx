import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import ToastHost, { type ToastItem } from '../../components/feedback/ToastHost'
import LoadingSkeleton from '../../components/common/LoadingSkeleton'
import ProfileEditForm from '../../components/profile/ProfileEditForm'
import { useAuthSession } from '../../context/AuthSessionContext'
import { useMinimumSkeletonDisplay } from '../../hooks/useMinimumSkeletonDisplay'
import { useProfileFormState } from '../../hooks/useProfileFormState'
import { getProfile, updateProfile } from '../../services/profileApi'
import type { ProfileFieldErrors, ProfileFormValues, ProfileUpdateRequest } from '../../types/profile'
import { mapProfileValidationErrors } from '../../utils/validationMapper'
import '../../styles/accessibility.css'

function mapToUpdateRequest(values: ProfileFormValues): ProfileUpdateRequest {
  return {
    email: values.email.trim(),
    firstName: values.firstName.trim(),
    lastName: values.lastName.trim(),
    dateOfBirth: values.dateOfBirth.trim() || null,
    phoneNumber: values.phoneNumber.trim() || null,
    biologicalSex: values.biologicalSex.trim() || null,
    address: values.address.trim() || null,
    insuranceProviderName: values.insuranceProviderName.trim() || null,
    insuranceMemberId: values.insuranceMemberId.trim() || null,
    emailRemindersEnabled: values.emailRemindersEnabled,
    smsRemindersEnabled: values.smsRemindersEnabled,
  }
}

function getClientValidationErrors(values: ProfileFormValues): ProfileFieldErrors {
  const errors: ProfileFieldErrors = {}

  if (!values.firstName.trim()) {
    errors.firstName = ['First name is required.']
  }

  if (!values.lastName.trim()) {
    errors.lastName = ['Last name is required.']
  }

  if (!values.email.trim()) {
    errors.email = ['Email is required.']
  } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(values.email.trim())) {
    errors.email = ['A valid email address is required.']
  }

  return errors
}

export default function ProfilePage() {
  const navigate = useNavigate()
  const { session, setProfileSnapshot } = useAuthSession()
  const { values, hasChanges, setFieldValue, replaceWithProfile, resetToBaseline } = useProfileFormState()
  const [isLoading, setIsLoading] = useState(true)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [globalError, setGlobalError] = useState<string | null>(null)
  const [validationErrors, setValidationErrors] = useState<ProfileFieldErrors>({})
  const [toasts, setToasts] = useState<ToastItem[]>([])
  const showLoadingSkeleton = useMinimumSkeletonDisplay(isLoading)

  const handleDismissToast = useCallback((id: string) => {
    setToasts((previous) => previous.filter((item) => item.id !== id))
  }, [])

  useEffect(() => {
    document.title = 'My Profile | PatientAccess'
  }, [])

  useEffect(() => {
    async function load(): Promise<void> {
      if (!session?.accessToken) {
        setGlobalError('You must be signed in to view your profile.')
        setIsLoading(false)
        return
      }

      const result = await getProfile(session.accessToken)

      if (!result.ok) {
        setGlobalError(result.error.message)
        setIsLoading(false)
        return
      }

      replaceWithProfile(result.data)
      setProfileSnapshot({
        email: result.data.email,
        firstName: result.data.firstName,
        lastName: result.data.lastName,
      })
      setGlobalError(null)
      setIsLoading(false)
    }

    void load()
  }, [replaceWithProfile, session?.accessToken, setProfileSnapshot])

  const isSaveDisabled = useMemo(() => {
    return isSubmitting || isLoading || !hasChanges
  }, [hasChanges, isLoading, isSubmitting])

  function clearFieldError(field: keyof ProfileFieldErrors | keyof ProfileFormValues): void {
    setValidationErrors((previous) => {
      if (!previous[field]) {
        return previous
      }

      const next = { ...previous }
      delete next[field]
      return next
    })
  }

  function handleFieldChange(field: keyof ProfileFormValues, value: string | boolean): void {
    setFieldValue(field, value)
    clearFieldError(field)
    clearFieldError('general')
    setGlobalError(null)
  }

  function handleCancel(): void {
    resetToBaseline()
    setValidationErrors({})
    setGlobalError(null)
    navigate('/patient/dashboard')
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>): Promise<void> {
    event.preventDefault()

    if (!session?.accessToken || isSubmitting) {
      return
    }

    const clientValidation = getClientValidationErrors(values)
    setValidationErrors(clientValidation)

    if (Object.keys(clientValidation).length > 0) {
      return
    }

    setIsSubmitting(true)
    setGlobalError(null)

    const result = await updateProfile(session.accessToken, mapToUpdateRequest(values))

    setIsSubmitting(false)

    if (result.kind === 'validation') {
      const mappedErrors = mapProfileValidationErrors(result.data.errors ?? {})

      if (Object.keys(mappedErrors).length === 0) {
        setValidationErrors({ general: [result.data.message] })
      } else {
        setValidationErrors(mappedErrors)
      }

      return
    }

    if (result.kind === 'error') {
      setGlobalError(result.error.message)
      return
    }

    if (result.data.profile) {
      replaceWithProfile(result.data.profile)
      setProfileSnapshot({
        email: result.data.profile.email,
        firstName: result.data.profile.firstName,
        lastName: result.data.profile.lastName,
      })
    }

    setValidationErrors({})
    setToasts((previous) => [
      ...previous,
      {
        id: `${Date.now()}`,
        message: 'Profile saved successfully.',
        tone: 'success',
        durationMs: 4000,
      },
    ])
  }

  if (showLoadingSkeleton) {
    return (
      <section className="profile-page" aria-busy="true" aria-labelledby="profile-title">
        <div className="profile-page-header">
          <h1 id="profile-title">My Profile</h1>
        </div>
        <LoadingSkeleton variant="card-list" count={2} />
      </section>
    )
  }

  return (
    <section className="profile-page" aria-labelledby="profile-title">
      <div className="profile-page-header">
        <h1 id="profile-title">My Profile</h1>
        <p>Update your personal information, contact details, and insurance.</p>
      </div>

      {globalError && (
        <p className="profile-status-banner" role="alert">
          {globalError}
        </p>
      )}

      {validationErrors.general && validationErrors.general.length > 0 && (
        <p className="profile-status-banner" role="alert">
          {validationErrors.general[0]}
        </p>
      )}

      <ProfileEditForm
        values={values}
        errors={validationErrors}
        isSubmitting={isSubmitting}
        isSaveDisabled={isSaveDisabled}
        onFieldChange={handleFieldChange}
        onSubmit={(event) => {
          void handleSubmit(event)
        }}
        onCancel={handleCancel}
      />

      <ToastHost items={toasts} onDismiss={handleDismissToast} />
    </section>
  )
}
