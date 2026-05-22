import type { FormEvent } from 'react'
import InlineFieldError from '../common/InlineFieldError'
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
  onFieldChange: (field: ProfileFieldName, value: string | boolean) => void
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
  const biologicalSexError = firstError(errors.biologicalSex)
  const phoneNumberError = firstError(errors.phoneNumber)
  const addressError = firstError(errors.address)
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
              <InlineFieldError id="profile-first-name-error" message={firstNameError} />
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
              <InlineFieldError id="profile-last-name-error" message={lastNameError} />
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
              <InlineFieldError id="profile-dob-error" message={dateOfBirthError} />
            )}
          </div>

          <div className="profile-form-group">
            <label htmlFor="profile-biological-sex">Biological sex</label>
            <select
              id="profile-biological-sex"
              value={values.biologicalSex}
              onChange={(event) => onFieldChange('biologicalSex', event.target.value)}
              className={biologicalSexError ? 'field-invalid' : undefined}
              aria-invalid={Boolean(biologicalSexError)}
              aria-describedby={biologicalSexError ? 'profile-biological-sex-error' : undefined}
              disabled={isSubmitting}
            >
              <option value="">Select an option</option>
              <option value="Female">Female</option>
              <option value="Male">Male</option>
              <option value="Other / Prefer not to say">Other / Prefer not to say</option>
            </select>
            {biologicalSexError && (
              <InlineFieldError id="profile-biological-sex-error" message={biologicalSexError} />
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
            <InlineFieldError id="profile-email-error" message={emailError} />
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
            <InlineFieldError id="profile-phone-error" message={phoneNumberError} />
          )}
        </div>

        <div className="profile-form-group">
          <label htmlFor="profile-address">Address</label>
          <input
            id="profile-address"
            type="text"
            autoComplete="street-address"
            value={values.address}
            onChange={(event) => onFieldChange('address', event.target.value)}
            className={addressError ? 'field-invalid' : undefined}
            aria-invalid={Boolean(addressError)}
            aria-describedby={addressError ? 'profile-address-error' : undefined}
            disabled={isSubmitting}
          />
          {addressError && (
            <InlineFieldError id="profile-address-error" message={addressError} />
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
              <InlineFieldError id="profile-insurance-provider-error" message={insuranceProviderNameError} />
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
              <InlineFieldError id="profile-insurance-member-id-error" message={insuranceMemberIdError} />
            )}
          </div>
        </div>

        {insuranceError && (
          <InlineFieldError id="profile-insurance-error" message={insuranceError} />
        )}
      </section>

      <section className="profile-section" aria-labelledby="profile-notification-section">
        <h2 id="profile-notification-section">Notification preferences</h2>

        <div className="profile-notification-list">
          <label className="profile-toggle-row" htmlFor="profile-email-reminders-enabled">
            <span className="profile-toggle-copy">
              <span className="profile-toggle-title">Email reminders</span>
              <span className="profile-toggle-description">48h and 24h before appointments</span>
            </span>
            <span className="profile-toggle-switch">
              <input
                id="profile-email-reminders-enabled"
                type="checkbox"
                checked={values.emailRemindersEnabled}
                onChange={(event) => onFieldChange('emailRemindersEnabled', event.currentTarget.checked)}
                disabled={isSubmitting}
              />
              <span aria-hidden="true" className="profile-toggle-track" />
            </span>
          </label>

          <label className="profile-toggle-row" htmlFor="profile-sms-reminders-enabled">
            <span className="profile-toggle-copy">
              <span className="profile-toggle-title">SMS reminders</span>
              <span className="profile-toggle-description">Day-of appointment reminder</span>
            </span>
            <span className="profile-toggle-switch">
              <input
                id="profile-sms-reminders-enabled"
                type="checkbox"
                checked={values.smsRemindersEnabled}
                onChange={(event) => onFieldChange('smsRemindersEnabled', event.currentTarget.checked)}
                disabled={isSubmitting}
              />
              <span aria-hidden="true" className="profile-toggle-track" />
            </span>
          </label>
        </div>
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
