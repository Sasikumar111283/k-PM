import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import InlineFieldError from '../common/InlineFieldError'
import { registerPatient } from '../../services/authRegistrationApi'
import type { RegisterPatientRequest, ValidationErrors } from '../../types/authRegistration'
import PasswordRulesHint from './PasswordRulesHint'

interface RegistrationFormProps {
  onRegistrationComplete: (email: string) => void
}

interface RegistrationFormState {
  firstName: string
  lastName: string
  email: string
  dateOfBirth: string
  phoneNumber: string
  password: string
}

const initialState: RegistrationFormState = {
  firstName: '',
  lastName: '',
  email: '',
  dateOfBirth: '',
  phoneNumber: '',
  password: '',
}

function isEmailValid(email: string): boolean {
  return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)
}

function getClientValidationErrors(values: RegistrationFormState): ValidationErrors {
  const errors: ValidationErrors = {}

  if (!values.firstName.trim()) {
    errors.firstname = ['First name is required.']
  }

  if (!values.lastName.trim()) {
    errors.lastname = ['Last name is required.']
  }

  if (!values.email.trim()) {
    errors.email = ['Email is required.']
  } else if (!isEmailValid(values.email.trim())) {
    errors.email = ['A valid email address is required.']
  }

  if (!values.dateOfBirth.trim()) {
    errors.dateofbirth = ['Date of birth is required.']
  }

  if (!values.password) {
    errors.password = ['Password is required.']
  } else {
    if (values.password.length < 8) {
      errors.password = ['Password must be at least 8 characters.']
    } else if (!/\d/.test(values.password)) {
      errors.password = ['Password must include at least one number.']
    } else if (!/[A-Z]/.test(values.password)) {
      errors.password = ['Password must include at least one uppercase letter.']
    } else if (!/[^a-zA-Z0-9]/.test(values.password)) {
      errors.password = ['Password must include at least one special character.']
    }
  }

  return errors
}

function mapStateToRequest(values: RegistrationFormState): RegisterPatientRequest {
  return {
    firstName: values.firstName.trim(),
    lastName: values.lastName.trim(),
    email: values.email.trim(),
    dateOfBirth: values.dateOfBirth,
    phoneNumber: values.phoneNumber.trim() || undefined,
    password: values.password,
  }
}

export default function RegistrationForm({ onRegistrationComplete }: RegistrationFormProps) {
  const [values, setValues] = useState<RegistrationFormState>(initialState)
  const [validationErrors, setValidationErrors] = useState<ValidationErrors>({})
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [duplicateError, setDuplicateError] = useState<string | null>(null)
  const [passwordResetUrl, setPasswordResetUrl] = useState('/login?mode=reset')
  const [serverError, setServerError] = useState<string | null>(null)

  const hasValidationErrors = useMemo(
    () => Object.keys(validationErrors).length > 0,
    [validationErrors],
  )

  function handleValueChange(field: keyof RegistrationFormState, value: string): void {
    setValues((previous) => ({ ...previous, [field]: value }))
    setDuplicateError(null)
    setServerError(null)

    setValidationErrors((previous) => {
      const key = field.toLowerCase()

      if (!previous[key]) {
        return previous
      }

      const next = { ...previous }
      delete next[key]
      return next
    })
  }

  function getError(field: string): string | null {
    const messages = validationErrors[field]

    if (!messages || messages.length === 0) {
      return null
    }

    return messages[0]
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>): Promise<void> {
    event.preventDefault()

    if (isSubmitting) {
      return
    }

    const clientErrors = getClientValidationErrors(values)
    setValidationErrors(clientErrors)

    if (Object.keys(clientErrors).length > 0) {
      return
    }

    setIsSubmitting(true)
    setServerError(null)
    setDuplicateError(null)

    const response = await registerPatient(mapStateToRequest(values))

    setIsSubmitting(false)

    if (response.kind === 'pending') {
      onRegistrationComplete(response.data.email)
      return
    }

    if (response.kind === 'duplicate') {
      setDuplicateError(response.data.error)
      setPasswordResetUrl(response.data.passwordResetUrl || '/login?mode=reset')
      return
    }

    if (response.kind === 'validation') {
      setValidationErrors(response.errors)
      return
    }

    setServerError(response.message)
  }

  return (
    <form className="auth-form" onSubmit={handleSubmit} noValidate>
      <div className="form-grid">
        <div className="form-group">
          <label htmlFor="firstName">First name</label>
          <input
            id="firstName"
            type="text"
            autoComplete="given-name"
            value={values.firstName}
            onChange={(event) => handleValueChange('firstName', event.target.value)}
            aria-invalid={Boolean(getError('firstname'))}
            aria-describedby={getError('firstname') ? 'firstName-error' : undefined}
            disabled={isSubmitting}
          />
          {getError('firstname') && (
            <InlineFieldError id="firstName-error" message={getError('firstname')!} />
          )}
        </div>

        <div className="form-group">
          <label htmlFor="lastName">Last name</label>
          <input
            id="lastName"
            type="text"
            autoComplete="family-name"
            value={values.lastName}
            onChange={(event) => handleValueChange('lastName', event.target.value)}
            aria-invalid={Boolean(getError('lastname'))}
            aria-describedby={getError('lastname') ? 'lastName-error' : undefined}
            disabled={isSubmitting}
          />
          {getError('lastname') && (
            <InlineFieldError id="lastName-error" message={getError('lastname')!} />
          )}
        </div>
      </div>

      <div className="form-group">
        <label htmlFor="email">Email address</label>
        <input
          id="email"
          type="email"
          autoComplete="email"
          value={values.email}
          onChange={(event) => handleValueChange('email', event.target.value)}
          aria-invalid={Boolean(getError('email'))}
          aria-describedby={getError('email') ? 'email-error' : undefined}
          disabled={isSubmitting}
        />
        {getError('email') && (
          <InlineFieldError id="email-error" message={getError('email')!} />
        )}
      </div>

      <div className="form-grid">
        <div className="form-group">
          <label htmlFor="dateOfBirth">Date of birth</label>
          <input
            id="dateOfBirth"
            type="date"
            autoComplete="bday"
            value={values.dateOfBirth}
            onChange={(event) => handleValueChange('dateOfBirth', event.target.value)}
            aria-invalid={Boolean(getError('dateofbirth'))}
            aria-describedby={getError('dateofbirth') ? 'dateOfBirth-error' : undefined}
            disabled={isSubmitting}
          />
          {getError('dateofbirth') && (
            <InlineFieldError id="dateOfBirth-error" message={getError('dateofbirth')!} />
          )}
        </div>

        <div className="form-group">
          <label htmlFor="phoneNumber">Phone number (optional)</label>
          <input
            id="phoneNumber"
            type="tel"
            autoComplete="tel"
            value={values.phoneNumber}
            onChange={(event) => handleValueChange('phoneNumber', event.target.value)}
            disabled={isSubmitting}
          />
        </div>
      </div>

      <div className="form-group">
        <label htmlFor="password">Password</label>
        <input
          id="password"
          type="password"
          autoComplete="new-password"
          value={values.password}
          onChange={(event) => handleValueChange('password', event.target.value)}
          aria-invalid={Boolean(getError('password'))}
          aria-describedby={getError('password') ? 'password-error' : 'password-helper'}
          disabled={isSubmitting}
        />
        <div id="password-helper">
          <PasswordRulesHint password={values.password} />
        </div>
        {getError('password') && (
          <InlineFieldError id="password-error" message={getError('password')!} />
        )}
      </div>

      {duplicateError && (
        <div className="status-banner error" role="alert">
          <p>{duplicateError}</p>
          <p>
            <Link to="/login">Sign in</Link>
            {' or '}
            <a href={passwordResetUrl}>reset your password</a>
          </p>
        </div>
      )}

      {serverError && (
        <div className="status-banner error" role="alert">
          <p>{serverError}</p>
        </div>
      )}

      <button type="submit" className="primary-button" disabled={isSubmitting}>
        {isSubmitting ? 'Creating account...' : 'Create account'}
      </button>

      <p className="auth-footnote">
        Already have an account? <Link to="/login">Sign in</Link>
      </p>

      {hasValidationErrors && (
        <p className="validation-note" role="status" aria-live="polite">
          Resolve the highlighted fields to continue.
        </p>
      )}
    </form>
  )
}
