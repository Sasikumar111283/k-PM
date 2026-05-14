import type { FormEvent } from 'react'
import type { AdminCreateUserRole, AdminUserRole } from '../../types/adminUsers'

export interface UserLifecycleValues {
  firstName: string
  lastName: string
  email: string
  role: AdminUserRole
  password: string
}

export interface UserLifecycleFieldErrors {
  firstName?: string[]
  lastName?: string[]
  email?: string[]
  role?: string[]
  password?: string[]
  general?: string[]
}

interface UserLifecycleFormProps {
  mode: 'create' | 'edit'
  values: UserLifecycleValues
  errors: UserLifecycleFieldErrors
  isSubmitting: boolean
  disableIdentityFields: boolean
  showDeactivateAction: boolean
  onFieldChange: (field: keyof UserLifecycleValues, value: string) => void
  onSubmit: (event: FormEvent<HTMLFormElement>) => void
  onCancel: () => void
  onDeactivate: () => void
}

function firstError(messages?: string[]): string | null {
  if (!messages || messages.length === 0) {
    return null
  }

  return messages[0]
}

export default function UserLifecycleForm({
  mode,
  values,
  errors,
  isSubmitting,
  disableIdentityFields,
  showDeactivateAction,
  onFieldChange,
  onSubmit,
  onCancel,
  onDeactivate,
}: UserLifecycleFormProps) {
  const firstNameError = firstError(errors.firstName)
  const lastNameError = firstError(errors.lastName)
  const emailError = firstError(errors.email)
  const roleError = firstError(errors.role)
  const passwordError = firstError(errors.password)

  const roleOptions: Array<AdminCreateUserRole | AdminUserRole> =
    mode === 'create' ? ['Patient', 'Staff'] : ['Patient', 'Staff', 'Admin']

  return (
    <form className="admin-user-form" onSubmit={onSubmit} noValidate>
      <section className="admin-form-card" aria-labelledby="admin-user-personal-heading">
        <h2 id="admin-user-personal-heading">Personal Information</h2>

        <div className="admin-form-grid">
          <div className="admin-form-group">
            <label htmlFor="admin-user-first-name">First name</label>
            <input
              id="admin-user-first-name"
              type="text"
              value={values.firstName}
              onChange={(event) => onFieldChange('firstName', event.target.value)}
              className={firstNameError ? 'field-invalid' : undefined}
              aria-invalid={Boolean(firstNameError)}
              aria-describedby={firstNameError ? 'admin-user-first-name-error' : undefined}
              required
              disabled={isSubmitting || disableIdentityFields}
            />
            {firstNameError && (
              <p id="admin-user-first-name-error" className="admin-field-error" role="alert">
                {firstNameError}
              </p>
            )}
          </div>

          <div className="admin-form-group">
            <label htmlFor="admin-user-last-name">Last name</label>
            <input
              id="admin-user-last-name"
              type="text"
              value={values.lastName}
              onChange={(event) => onFieldChange('lastName', event.target.value)}
              className={lastNameError ? 'field-invalid' : undefined}
              aria-invalid={Boolean(lastNameError)}
              aria-describedby={lastNameError ? 'admin-user-last-name-error' : undefined}
              required
              disabled={isSubmitting || disableIdentityFields}
            />
            {lastNameError && (
              <p id="admin-user-last-name-error" className="admin-field-error" role="alert">
                {lastNameError}
              </p>
            )}
          </div>
        </div>

        <div className="admin-form-group">
          <label htmlFor="admin-user-email">Email address</label>
          <input
            id="admin-user-email"
            type="email"
            autoComplete="email"
            value={values.email}
            onChange={(event) => onFieldChange('email', event.target.value)}
            className={emailError ? 'field-invalid' : undefined}
            aria-invalid={Boolean(emailError)}
            aria-describedby={emailError ? 'admin-user-email-error' : undefined}
            required
            disabled={isSubmitting || disableIdentityFields}
          />
          {emailError && (
            <p id="admin-user-email-error" className="admin-field-error" role="alert">
              {emailError}
            </p>
          )}
        </div>

        {mode === 'create' && (
          <div className="admin-form-group">
            <label htmlFor="admin-user-password">
              Password <span className="admin-field-optional">(optional — leave blank to auto-generate)</span>
            </label>
            <input
              id="admin-user-password"
              type="password"
              autoComplete="new-password"
              value={values.password}
              onChange={(event) => onFieldChange('password', event.target.value)}
              className={passwordError ? 'field-invalid' : undefined}
              aria-invalid={Boolean(passwordError)}
              aria-describedby={passwordError ? 'admin-user-password-error' : undefined}
              placeholder="Min. 8 characters"
              disabled={isSubmitting}
            />
            {passwordError && (
              <p id="admin-user-password-error" className="admin-field-error" role="alert">
                {passwordError}
              </p>
            )}
          </div>
        )}
      </section>

      <section className="admin-form-card" aria-labelledby="admin-user-access-heading">
        <h2 id="admin-user-access-heading">Role and Access</h2>

        <div className="admin-form-group">
          <label htmlFor="admin-user-role">Role</label>
          <select
            id="admin-user-role"
            value={values.role}
            onChange={(event) => onFieldChange('role', event.target.value)}
            className={roleError ? 'field-invalid' : undefined}
            aria-invalid={Boolean(roleError)}
            aria-describedby={roleError ? 'admin-user-role-error' : undefined}
            required
            disabled={isSubmitting}
          >
            {roleOptions.map((option) => (
              <option key={option} value={option}>
                {option}
              </option>
            ))}
          </select>
          {roleError && (
            <p id="admin-user-role-error" className="admin-field-error" role="alert">
              {roleError}
            </p>
          )}
        </div>
      </section>

      <div className="admin-user-form-actions">
        {showDeactivateAction ? (
          <button
            type="button"
            className="admin-button-danger"
            onClick={onDeactivate}
            disabled={isSubmitting}
          >
            Deactivate Account
          </button>
        ) : (
          <span />
        )}

        <div className="admin-user-form-actions-right">
          <button type="button" className="admin-button-secondary" onClick={onCancel} disabled={isSubmitting}>
            Cancel
          </button>
          <button type="submit" className="admin-button-primary" disabled={isSubmitting}>
            {isSubmitting
              ? mode === 'create'
                ? 'Creating...'
                : 'Saving...'
              : mode === 'create'
                ? 'Create User'
                : 'Save Changes'}
          </button>
        </div>
      </div>
    </form>
  )
}
