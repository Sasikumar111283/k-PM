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

/**
 * Converts an API validation payload to a flat field-error map where every
 * field maps to its first error message string.  This is the format consumed
 * by `useFormValidation` and forms that use `Record<string, string>` errors.
 *
 * @param payload - Raw API response body (or the `.errors` sub-object).
 * @returns Flat map of normalised field key → first error message.
 */
export function mapApiFieldErrors(payload: unknown): Record<string, string> {
  const normalized = mapValidationErrors(payload)
  const flat: Record<string, string> = {}
  for (const [key, messages] of Object.entries(normalized)) {
    if (messages.length > 0) {
      flat[key] = messages[0]
    }
  }
  return flat
}
