import InlineFieldError from '../common/InlineFieldError'

export interface OptionalPatientAccountValues {
  email: string
  firstName: string
  lastName: string
  dateOfBirth: string
  phoneNumber: string
}

interface OptionalPatientAccountFieldsProps {
  enabled: boolean
  values: OptionalPatientAccountValues
  errors: Record<string, string>
  onChange: (field: keyof OptionalPatientAccountValues, value: string) => void
  disabled?: boolean
}

export default function OptionalPatientAccountFields({
  enabled,
  values,
  errors,
  onChange,
  disabled = false,
}: OptionalPatientAccountFieldsProps) {
  if (!enabled) {
    return null
  }

  return (
    <section className="walkin-card" aria-labelledby="walkin-account-heading">
      <h2 id="walkin-account-heading">New patient details</h2>
      <p className="walkin-card-subtitle">
        Enter the details for the new patient record. Email is optional for account access.
      </p>

      <div className="walkin-grid two-col">
        <div className="walkin-form-group">
          <label htmlFor="walkin-account-first-name">First name *</label>
          <input
            id="walkin-account-first-name"
            type="text"
            value={values.firstName}
            onChange={(event) => onChange('firstName', event.target.value)}
            aria-invalid={Boolean(errors.accountFirstName)}
            aria-describedby={errors.accountFirstName ? 'walkin-account-first-name-error' : undefined}
            className={errors.accountFirstName ? 'field-invalid' : undefined}
            disabled={disabled}
            required
          />
          {errors.accountFirstName && (
            <InlineFieldError id="walkin-account-first-name-error" message={errors.accountFirstName} />
          )}
        </div>

        <div className="walkin-form-group">
          <label htmlFor="walkin-account-last-name">Last name *</label>
          <input
            id="walkin-account-last-name"
            type="text"
            value={values.lastName}
            onChange={(event) => onChange('lastName', event.target.value)}
            aria-invalid={Boolean(errors.accountLastName)}
            aria-describedby={errors.accountLastName ? 'walkin-account-last-name-error' : undefined}
            className={errors.accountLastName ? 'field-invalid' : undefined}
            disabled={disabled}
            required
          />
          {errors.accountLastName && (
            <InlineFieldError id="walkin-account-last-name-error" message={errors.accountLastName} />
          )}
        </div>
      </div>

      <div className="walkin-grid two-col">
        <div className="walkin-form-group">
          <label htmlFor="walkin-account-dob">Date of birth *</label>
          <input
            id="walkin-account-dob"
            type="date"
            value={values.dateOfBirth}
            onChange={(event) => onChange('dateOfBirth', event.target.value)}
            aria-invalid={Boolean(errors.accountDateOfBirth)}
            aria-describedby={errors.accountDateOfBirth ? 'walkin-account-dob-error' : undefined}
            className={errors.accountDateOfBirth ? 'field-invalid' : undefined}
            disabled={disabled}
            required
          />
          {errors.accountDateOfBirth && (
            <InlineFieldError id="walkin-account-dob-error" message={errors.accountDateOfBirth} />
          )}
        </div>

        <div className="walkin-form-group">
          <label htmlFor="walkin-account-phone">Phone *</label>
          <input
            id="walkin-account-phone"
            type="tel"
            value={values.phoneNumber}
            onChange={(event) => onChange('phoneNumber', event.target.value)}
            aria-invalid={Boolean(errors.accountPhoneNumber)}
            aria-describedby={errors.accountPhoneNumber ? 'walkin-account-phone-error' : undefined}
            className={errors.accountPhoneNumber ? 'field-invalid' : undefined}
            disabled={disabled}
            required
          />
          {errors.accountPhoneNumber && (
            <InlineFieldError id="walkin-account-phone-error" message={errors.accountPhoneNumber} />
          )}
        </div>
      </div>

      <div className="walkin-form-group">
        <label htmlFor="walkin-account-email">Email (optional for account access)</label>
        <input
          id="walkin-account-email"
          type="email"
          value={values.email}
          onChange={(event) => onChange('email', event.target.value)}
          aria-invalid={Boolean(errors.accountEmail)}
          aria-describedby={errors.accountEmail ? 'walkin-account-email-error' : undefined}
          className={errors.accountEmail ? 'field-invalid' : undefined}
          disabled={disabled}
        />
        {errors.accountEmail && <InlineFieldError id="walkin-account-email-error" message={errors.accountEmail} />}
      </div>
    </section>
  )
}
