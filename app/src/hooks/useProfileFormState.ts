import { useMemo, useState } from 'react'
import type { ProfileFormValues, ProfileView, ProfileFieldName } from '../types/profile'

const initialFormValues: ProfileFormValues = {
  email: '',
  firstName: '',
  lastName: '',
  dateOfBirth: '',
  phoneNumber: '',
  insuranceProviderName: '',
  insuranceMemberId: '',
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
    insuranceProviderName: profile.insuranceProviderName ?? '',
    insuranceMemberId: profile.insuranceMemberId ?? '',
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

  function setFieldValue(field: ProfileFieldName, value: string): void {
    setValues((previous) => ({ ...previous, [field]: value }))
  }

  function replaceWithProfile(profile: ProfileView): void {
    const next = toFormValues(profile)
    setBaseline(next)
    setValues(next)
  }

  function resetToBaseline(): void {
    setValues(baseline)
  }

  return {
    values,
    hasChanges,
    setFieldValue,
    replaceWithProfile,
    resetToBaseline,
  }
}
