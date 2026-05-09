import InlineFieldError from '../common/InlineFieldError'

export interface OptionalPatientAccountValues {
  email: string
  password: string
  firstName: string
  lastName: string
  dateOfBirth: string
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
      <h2 id="walkin-account-heading">Optional patient account</h2>
      <p className="walkin-card-subtitle">
        Add account credentials if the patient wants immediate portal access.
      </p>

      <div className="walkin-grid two-col">
        <div className="walkin-form-group">
          <label htmlFor="walkin-account-email">Email *</label>
          <input
            id="walkin-account-email"
            type="email"
            value={values.email}
            onChange={(event) => onChange('email', event.target.value)}
            aria-invalid={Boolean(errors.accountEmail)}
            aria-describedby={errors.accountEmail ? 'walkin-account-email-error' : undefined}
            className={errors.accountEmail ? 'field-invalid' : undefined}
            disabled={disabled}
            required
          />
          {errors.accountEmail && (
            <InlineFieldError id="walkin-account-email-error" message={errors.accountEmail} />
          )}
        </div>

        <div className="walkin-form-group">
          <label htmlFor="walkin-account-password">Password *</label>
          <input
            id="walkin-account-password"
            type="password"
            value={values.password}
            onChange={(event) => onChange('password', event.target.value)}
            aria-invalid={Boolean(errors.accountPassword)}
            aria-describedby={errors.accountPassword ? 'walkin-account-password-error' : undefined}
            className={errors.accountPassword ? 'field-invalid' : undefined}
            disabled={disabled}
            required
          />
          {errors.accountPassword && (
            <InlineFieldError id="walkin-account-password-error" message={errors.accountPassword} />
          )}
        </div>
      </div>

      <div className="walkin-grid two-col">
        <div className="walkin-form-group">
          <label htmlFor="walkin-account-first-name">First name</label>
          <input
            id="walkin-account-first-name"
            type="text"
            value={values.firstName}
            onChange={(event) => onChange('firstName', event.target.value)}
            disabled={disabled}
          />
        </div>

        <div className="walkin-form-group">
          <label htmlFor="walkin-account-last-name">Last name</label>
          <input
            id="walkin-account-last-name"
            type="text"
            value={values.lastName}
            onChange={(event) => onChange('lastName', event.target.value)}
            disabled={disabled}
          />
        </div>
      </div>

      <div className="walkin-form-group">
        <label htmlFor="walkin-account-dob">Date of birth</label>
        <input
          id="walkin-account-dob"
          type="date"
          value={values.dateOfBirth}
          onChange={(event) => onChange('dateOfBirth', event.target.value)}
          disabled={disabled}
        />
      </div>
    </section>
  )
}
