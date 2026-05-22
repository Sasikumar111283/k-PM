import { useCallback, useMemo, useState } from 'react'
import type { ProfileFormValues, ProfileView, ProfileFieldName } from '../types/profile'

const initialFormValues: ProfileFormValues = {
  email: '',
  firstName: '',
  lastName: '',
  dateOfBirth: '',
  phoneNumber: '',
  biologicalSex: '',
  address: '',
  insuranceProviderName: '',
  insuranceMemberId: '',
  emailRemindersEnabled: true,
  smsRemindersEnabled: false,
}

function toFormValues(profile: ProfileView | null): ProfileFormValues {
  if (!profile) {
    return { ...initialFormValues }
  }

  return {
    email: profile.email,
    firstName: profile.firstName,
    lastName: profile.lastName,
    dateOfBirth: profile.dateOfBirth ?? '',
    phoneNumber: profile.phoneNumber ?? '',
    biologicalSex: profile.biologicalSex ?? '',
    address: profile.address ?? '',
    insuranceProviderName: profile.insuranceProviderName ?? '',
    insuranceMemberId: profile.insuranceMemberId ?? '',
    emailRemindersEnabled: profile.emailRemindersEnabled,
    smsRemindersEnabled: profile.smsRemindersEnabled,
  }
}

export function useProfileFormState() {
  const [baseline, setBaseline] = useState<ProfileFormValues>({ ...initialFormValues })
  const [values, setValues] = useState<ProfileFormValues>({ ...initialFormValues })

  const hasChanges = useMemo(() => {
    return Object.keys(values).some((key) => {
      const field = key as ProfileFieldName
      return values[field] !== baseline[field]
    })
  }, [baseline, values])

  const setFieldValue = useCallback((field: ProfileFieldName, value: string | boolean): void => {
    setValues((previous) => ({ ...previous, [field]: value }))
  }, [])

  const replaceWithProfile = useCallback((profile: ProfileView): void => {
    const next = toFormValues(profile)
    setBaseline(next)
    setValues(next)
  }, [])

  const resetToBaseline = useCallback((): void => {
    setValues(baseline)
  }, [baseline])

  return {
    values,
    hasChanges,
    setFieldValue,
    replaceWithProfile,
    resetToBaseline,
  }
}
