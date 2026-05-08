import type { ProfileFieldErrors } from '../types/profile'

function normalizeKey(value: string): string {
  return value.trim().toLowerCase().replace(/[^a-z0-9]/g, '')
}

function toStringList(value: unknown): string[] {
  if (Array.isArray(value)) {
    return value.filter((entry): entry is string => typeof entry === 'string').slice(0, 3)
  }

  if (typeof value === 'string') {
    return [value]
  }

  return []
}

export function mapValidationErrors(errors: unknown): Record<string, string[]> {
  if (!errors || typeof errors !== 'object') {
    return {}
  }

  const maybeErrors = (errors as { errors?: unknown }).errors
  const source = maybeErrors && typeof maybeErrors === 'object' ? maybeErrors : errors

  if (!source || typeof source !== 'object') {
    return {}
  }

  const mapped: Record<string, string[]> = {}

  Object.entries(source as Record<string, unknown>).forEach(([key, value]) => {
    const messages = toStringList(value)
    if (messages.length === 0) {
      return
    }

    mapped[normalizeKey(key)] = messages
  })

  return mapped
}

export function mapProfileValidationErrors(errors: unknown): ProfileFieldErrors {
  const normalized = mapValidationErrors(errors)

  return {
    email: normalized.email,
    firstName: normalized.firstname,
    lastName: normalized.lastname,
    dateOfBirth: normalized.dateofbirth,
    phoneNumber: normalized.phonenumber,
    insuranceProviderName: normalized.insuranceprovidername,
    insuranceMemberId: normalized.insurancememberid,
    insurance: normalized.insurance,
    general: normalized.general,
  }
}
