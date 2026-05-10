import { useCallback, useMemo, useState } from 'react'
import { mapValidationErrors } from '../utils/validationMapper'

export type FieldErrors = Record<string, string>

export interface UseFormValidationResult {
  errors: FieldErrors
  hasErrors: boolean
  setErrors: (errors: FieldErrors) => void
  clearFieldError: (field: string) => void
  setFieldError: (field: string, message: string) => void
  clearAllErrors: () => void
  mapApiErrors: (payload: unknown) => FieldErrors
}

/**
 * Shared form validation hook.
 *
 * Manages a flat field-error map (Record<string, string>) that both
 * client-side validation and API-response mapping write into.  The hook is
 * deliberately generic so it can be adopted by any form screen without
 * coupling to a specific domain type.
 *
 * API error mapping delegates to `mapValidationErrors` which normalises
 * server-returned validation payloads (string | string[]) to the same shape.
 */
export function useFormValidation(initial: FieldErrors = {}): UseFormValidationResult {
  const [errors, setErrorsState] = useState<FieldErrors>(initial)

  const hasErrors = useMemo(() => Object.keys(errors).length > 0, [errors])

  const setErrors = useCallback((next: FieldErrors) => {
    setErrorsState(next)
  }, [])

  const clearFieldError = useCallback((field: string) => {
    setErrorsState((previous) => {
      if (!(field in previous)) {
        return previous
      }
      const next = { ...previous }
      delete next[field]
      return next
    })
  }, [])

  const setFieldError = useCallback((field: string, message: string) => {
    setErrorsState((previous) => ({ ...previous, [field]: message }))
  }, [])

  const clearAllErrors = useCallback(() => {
    setErrorsState({})
  }, [])

  const mapApiErrors = useCallback((payload: unknown): FieldErrors => {
    const normalized = mapValidationErrors(payload)
    const flat: FieldErrors = {}
    for (const [key, messages] of Object.entries(normalized)) {
      if (messages.length > 0) {
        flat[key] = messages[0]
      }
    }
    return flat
  }, [])

  return {
    errors,
    hasErrors,
    setErrors,
    clearFieldError,
    setFieldError,
    clearAllErrors,
    mapApiErrors,
  }
}
