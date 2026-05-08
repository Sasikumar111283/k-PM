import type { FormEvent } from 'react'
import type {
  ProfileFieldErrors,
  ProfileFieldName,
  ProfileFormValues,
} from '../../types/profile'

interface ProfileEditFormProps {
  values: ProfileFormValues
  errors: ProfileFieldErrors
  isSubmitting: boolean
  isSaveDisabled: boolean
  onFieldChange: (field: ProfileFieldName, value: string) => void
  onSubmit: (event: FormEvent<HTMLFormElement>) => void
  onCancel: () => void
}

function firstError(messages?: string[]): string | null {
  if (!messages || messages.length === 0) {
    return null
  }

  return messages[0]
}

export default function ProfileEditForm({
  values,
  errors,
  isSubmitting,
  isSaveDisabled,
  onFieldChange,
  onSubmit,
  onCancel,
}: ProfileEditFormProps) {
  const emailError = firstError(errors.email)
  const firstNameError = firstError(errors.firstName)
  const lastNameError = firstError(errors.lastName)
  const dateOfBirthError = firstError(errors.dateOfBirth)
  const phoneNumberError = firstError(errors.phoneNumber)
  const insuranceProviderNameError = firstError(errors.insuranceProviderName)
  const insuranceMemberIdError = firstError(errors.insuranceMemberId)
  const insuranceError = firstError(errors.insurance)

  return (
    <form className="profile-form" onSubmit={onSubmit} noValidate>
      <section className="profile-section" aria-labelledby="profile-personal-section">
        <h2 id="profile-personal-section">Personal information</h2>

        <div className="profile-grid">
          <div className="profile-form-group">
            <label htmlFor="profile-first-name">First name</label>
            <input
              id="profile-first-name"
              type="text"
              autoComplete="given-name"
              value={values.firstName}
              onChange={(event) => onFieldChange('firstName', event.target.value)}
              className={firstNameError ? 'field-invalid' : undefined}
              aria-invalid={Boolean(firstNameError)}
              aria-describedby={firstNameError ? 'profile-first-name-error' : undefined}
              disabled={isSubmitting}
              required
            />
            {firstNameError && (
              <p id="profile-first-name-error" className="profile-field-error" role="alert">
                {firstNameError}
              </p>
            )}
          </div>

          <div className="profile-form-group">
            <label htmlFor="profile-last-name">Last name</label>
            <input
              id="profile-last-name"
              type="text"
              autoComplete="family-name"
              value={values.lastName}
              onChange={(event) => onFieldChange('lastName', event.target.value)}
              className={lastNameError ? 'field-invalid' : undefined}
              aria-invalid={Boolean(lastNameError)}
              aria-describedby={lastNameError ? 'profile-last-name-error' : undefined}
              disabled={isSubmitting}
              required
            />
            {lastNameError && (
              <p id="profile-last-name-error" className="profile-field-error" role="alert">
                {lastNameError}
              </p>
            )}
          </div>
        </div>

        <div className="profile-grid">
          <div className="profile-form-group">
            <label htmlFor="profile-dob">Date of birth</label>
            <input
              id="profile-dob"
              type="date"
              autoComplete="bday"
              value={values.dateOfBirth}
              onChange={(event) => onFieldChange('dateOfBirth', event.target.value)}
              className={dateOfBirthError ? 'field-invalid' : undefined}
              aria-invalid={Boolean(dateOfBirthError)}
              aria-describedby={dateOfBirthError ? 'profile-dob-error' : undefined}
              disabled={isSubmitting}
            />
            {dateOfBirthError && (
              <p id="profile-dob-error" className="profile-field-error" role="alert">
                {dateOfBirthError}
              </p>
            )}
          </div>
        </div>
      </section>

      <section className="profile-section" aria-labelledby="profile-contact-section">
        <h2 id="profile-contact-section">Contact information</h2>

        <div className="profile-form-group">
          <label htmlFor="profile-email">Email address</label>
          <input
            id="profile-email"
            type="email"
            autoComplete="email"
            value={values.email}
            onChange={(event) => onFieldChange('email', event.target.value)}
            className={emailError ? 'field-invalid' : undefined}
            aria-invalid={Boolean(emailError)}
            aria-describedby={emailError ? 'profile-email-error' : undefined}
            disabled={isSubmitting}
            required
          />
          {emailError && (
            <p id="profile-email-error" className="profile-field-error" role="alert">
              {emailError}
            </p>
          )}
        </div>

        <div className="profile-form-group">
          <label htmlFor="profile-phone">Phone number</label>
          <input
            id="profile-phone"
            type="tel"
            autoComplete="tel"
            value={values.phoneNumber}
            onChange={(event) => onFieldChange('phoneNumber', event.target.value)}
            className={phoneNumberError ? 'field-invalid' : undefined}
            aria-invalid={Boolean(phoneNumberError)}
            aria-describedby={phoneNumberError ? 'profile-phone-error' : undefined}
            disabled={isSubmitting}
          />
          {phoneNumberError && (
            <p id="profile-phone-error" className="profile-field-error" role="alert">
              {phoneNumberError}
            </p>
          )}
        </div>
      </section>

      <section className="profile-section" aria-labelledby="profile-insurance-section">
        <h2 id="profile-insurance-section">Insurance information</h2>

        <div className="profile-grid">
          <div className="profile-form-group">
            <label htmlFor="profile-insurance-provider">Insurance provider</label>
            <select
              id="profile-insurance-provider"
              value={values.insuranceProviderName}
              onChange={(event) => onFieldChange('insuranceProviderName', event.target.value)}
              className={insuranceProviderNameError ? 'field-invalid' : undefined}
              aria-invalid={Boolean(insuranceProviderNameError)}
              aria-describedby={
                insuranceProviderNameError ? 'profile-insurance-provider-error' : undefined
              }
              disabled={isSubmitting}
            >
              <option value="">Select a provider</option>
              <option value="Blue Cross Blue Shield">Blue Cross Blue Shield</option>
              <option value="Aetna">Aetna</option>
              <option value="United Healthcare">United Healthcare</option>
              <option value="Cigna">Cigna</option>
              <option value="Self-pay">Self-pay</option>
            </select>
            {insuranceProviderNameError && (
              <p id="profile-insurance-provider-error" className="profile-field-error" role="alert">
                {insuranceProviderNameError}
              </p>
            )}
          </div>

          <div className="profile-form-group">
            <label htmlFor="profile-insurance-member-id">Member ID</label>
            <input
              id="profile-insurance-member-id"
              type="text"
              value={values.insuranceMemberId}
              onChange={(event) => onFieldChange('insuranceMemberId', event.target.value)}
              className={insuranceMemberIdError ? 'field-invalid' : undefined}
              aria-invalid={Boolean(insuranceMemberIdError)}
              aria-describedby={insuranceMemberIdError ? 'profile-insurance-member-id-error' : undefined}
              disabled={isSubmitting}
            />
            {insuranceMemberIdError && (
              <p id="profile-insurance-member-id-error" className="profile-field-error" role="alert">
                {insuranceMemberIdError}
              </p>
            )}
          </div>
        </div>

        {insuranceError && (
          <p className="profile-field-error" role="alert">
            {insuranceError}
          </p>
        )}
      </section>

      <div className="profile-actions">
        <button type="button" className="profile-ghost-button" onClick={onCancel} disabled={isSubmitting}>
          Cancel
        </button>
        <button type="submit" className="profile-primary-button" disabled={isSaveDisabled}>
          {isSubmitting ? 'Saving changes...' : 'Save changes'}
        </button>
      </div>
    </form>
  )
}
