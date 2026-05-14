import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import DeactivateUserModal from '../../components/admin/DeactivateUserModal'
import LoadingSkeleton from '../../components/common/LoadingSkeleton'
import UserLifecycleForm, {
  type UserLifecycleFieldErrors,
  type UserLifecycleValues,
} from '../../components/admin/UserLifecycleForm'
import { useAuthSession } from '../../context/AuthSessionContext'
import { useMinimumSkeletonDisplay } from '../../hooks/useMinimumSkeletonDisplay'
import {
  createAdminUser,
  deactivateAdminUser,
  updateAdminUserRole,
  searchAdminUsers,
} from '../../services/adminUsersApi'
import type { AdminCreateUserRole, AdminUserListItem } from '../../types/adminUsers'
import { mapValidationErrors } from '../../utils/validationMapper'
import '../../styles/accessibility.css'
import '../../components/admin/admin-user-management.css'

function splitName(name: string): { firstName: string; lastName: string } {
  const parts = name.trim().split(/\s+/).filter(Boolean)

  if (parts.length === 0) {
    return { firstName: '', lastName: '' }
  }

  if (parts.length === 1) {
    return { firstName: parts[0], lastName: '' }
  }

  return {
    firstName: parts[0],
    lastName: parts.slice(1).join(' '),
  }
}

function getClientValidationErrors(
  values: UserLifecycleValues,
  mode: 'create' | 'edit',
): UserLifecycleFieldErrors {
  const errors: UserLifecycleFieldErrors = {}

  if (mode === 'create') {
    if (!values.firstName.trim()) {
      errors.firstName = ['First name is required.']
    }

    if (!values.lastName.trim()) {
      errors.lastName = ['Last name is required.']
    }

    if (!values.email.trim()) {
      errors.email = ['Email address is required.']
    } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(values.email.trim())) {
      errors.email = ['A valid email address is required.']
    }

    if (values.password && values.password.length < 8) {
      errors.password = ['Password must be at least 8 characters.']
    }
  }

  if (!values.role) {
    errors.role = ['Role is required.']
  }

  return errors
}

  function mapAdminValidationErrors(errors: unknown): UserLifecycleFieldErrors {
  const mapped = mapValidationErrors(errors)

  return {
    firstName: mapped.firstname,
    lastName: mapped.lastname,
    email: mapped.email,
    role: mapped.role,
    password: mapped.password,
    general: mapped.general,
  }
}

export default function UserAccountPage() {
  const navigate = useNavigate()
  const { userId } = useParams<{ userId: string }>()
  const { session } = useAuthSession()

  const mode = userId ? 'edit' : 'create'

  const [values, setValues] = useState<UserLifecycleValues>({
    firstName: '',
    lastName: '',
    email: '',
    role: 'Staff',
    password: '',
  })
  const [activeUser, setActiveUser] = useState<AdminUserListItem | null>(null)
  const [fieldErrors, setFieldErrors] = useState<UserLifecycleFieldErrors>({})
  const [globalError, setGlobalError] = useState<string | null>(null)
  const [isLoading, setIsLoading] = useState(mode === 'edit')
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [isDeactivateModalOpen, setIsDeactivateModalOpen] = useState(false)
  const showLoadingSkeleton = useMinimumSkeletonDisplay(isLoading)

  const disableIdentityFields = mode === 'edit'

  const title = useMemo(() => {
    return mode === 'create' ? 'Create User Account' : 'Edit User Account'
  }, [mode])

  const clearFieldError = useCallback((field: keyof UserLifecycleFieldErrors) => {
    setFieldErrors((previous) => {
      if (!previous[field]) {
        return previous
      }

      const next = { ...previous }
      delete next[field]
      return next
    })
  }, [])

  useEffect(() => {
    document.title = `${title} | PatientAccess`
  }, [title])

  useEffect(() => {
    async function loadEditableUser(): Promise<void> {
      if (mode !== 'edit') {
        setIsLoading(false)
        return
      }

      if (!session?.accessToken || !userId) {
        setGlobalError('You must be signed in as an Admin to edit accounts.')
        setIsLoading(false)
        return
      }

      setIsLoading(true)

      const result = await searchAdminUsers(session.accessToken, '')

      if (!result.ok) {
        setGlobalError(result.error.message)
        setIsLoading(false)
        return
      }

      const selected = result.data.find((item) => item.userId === userId)

      if (!selected) {
        setGlobalError('The requested user account could not be found.')
        setIsLoading(false)
        return
      }

      const split = splitName(selected.name)
      setActiveUser(selected)
      setValues({
        firstName: split.firstName,
        lastName: split.lastName,
        email: selected.email,
        role: selected.role,
        password: '',
      })
      setGlobalError(null)
      setIsLoading(false)
    }

    void loadEditableUser()
  }, [mode, session?.accessToken, userId])

  function handleFieldChange(field: keyof UserLifecycleValues, value: string): void {
    setValues((previous) => ({
      ...previous,
      [field]: value,
    }))
    clearFieldError(field)
    clearFieldError('general')
    setGlobalError(null)
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>): Promise<void> {
    event.preventDefault()

    if (!session?.accessToken || isSubmitting) {
      return
    }

    const clientErrors = getClientValidationErrors(values, mode)
    setFieldErrors(clientErrors)

    if (Object.keys(clientErrors).length > 0) {
      return
    }

    setIsSubmitting(true)
    setGlobalError(null)

    if (mode === 'create') {
      const createResult = await createAdminUser(session.accessToken, {
        firstName: values.firstName.trim(),
        lastName: values.lastName.trim(),
        email: values.email.trim(),
        role: values.role as AdminCreateUserRole,
        password: values.password.trim() || undefined,
      })

      setIsSubmitting(false)

      if (!createResult.ok) {
        setGlobalError(createResult.error.message)

        if (createResult.error.errors) {
          setFieldErrors(mapAdminValidationErrors(createResult.error.errors))
        }

        return
      }

      navigate('/admin/dashboard', {
        state: {
          toastMessage: 'User account created successfully.',
          inviteFailureEmail: createResult.data.invitationDispatched ? undefined : values.email.trim(),
          inviteFailureMessage: createResult.data.invitationDispatched
            ? undefined
            : createResult.data.message,
        },
      })

      return
    }

    if (!userId) {
      setIsSubmitting(false)
      return
    }

    const updateResult = await updateAdminUserRole(session.accessToken, userId, {
      role: values.role,
    })

    setIsSubmitting(false)

    if (!updateResult.ok) {
      setGlobalError(updateResult.error.message)

      if (updateResult.error.errors) {
        setFieldErrors(mapAdminValidationErrors(updateResult.error.errors))
      }

      return
    }

    navigate('/admin/dashboard', {
      state: {
        toastMessage: updateResult.data.message,
      },
    })
  }

  async function handleDeactivateConfirm(): Promise<void> {
    if (!session?.accessToken || !userId || isSubmitting) {
      return
    }

    setIsSubmitting(true)
    const result = await deactivateAdminUser(session.accessToken, userId)
    setIsSubmitting(false)

    if (!result.ok) {
      setIsDeactivateModalOpen(false)

      if (result.error.code === 'SELF_DEACTIVATION_FORBIDDEN') {
        setGlobalError('You cannot deactivate your own account.')
      } else {
        setGlobalError(result.error.message)
      }

      return
    }

    navigate('/admin/dashboard', {
      state: {
        toastMessage: result.data.message,
      },
    })
  }

  if (showLoadingSkeleton) {
    return (
      <section className="admin-user-page" aria-busy="true">
        <h1>{title}</h1>
        <LoadingSkeleton variant="card-list" count={2} />
      </section>
    )
  }

  return (
    <section className="admin-user-page" aria-labelledby="admin-user-page-title">
      <Link to="/admin/dashboard" className="admin-back-link">
        ← Back to User Management
      </Link>

      <header className="admin-user-page-header">
        <div>
          <h1 id="admin-user-page-title">{title}</h1>
          <p>
            {mode === 'create'
              ? 'Create a Staff or Patient account and dispatch an invitation email.'
              : 'Update role assignment or deactivate this account.'}
          </p>
        </div>
      </header>

      {globalError && (
        <div className="admin-alert" role="alert">
          <p>{globalError}</p>
          <button type="button" aria-label="Dismiss error" onClick={() => setGlobalError(null)}>
            ×
          </button>
        </div>
      )}

      {fieldErrors.general && fieldErrors.general.length > 0 && (
        <div className="admin-alert" role="alert">
          <p>{fieldErrors.general[0]}</p>
          <button
            type="button"
            aria-label="Dismiss validation error"
            onClick={() => clearFieldError('general')}
          >
            ×
          </button>
        </div>
      )}

      <UserLifecycleForm
        mode={mode}
        values={values}
        errors={fieldErrors}
        isSubmitting={isSubmitting}
        disableIdentityFields={disableIdentityFields}
        showDeactivateAction={mode === 'edit' && Boolean(activeUser?.isActive)}
        onFieldChange={handleFieldChange}
        onSubmit={(event) => {
          void handleSubmit(event)
        }}
        onCancel={() => navigate('/admin/dashboard')}
        onDeactivate={() => setIsDeactivateModalOpen(true)}
      />

      <DeactivateUserModal
        isOpen={isDeactivateModalOpen}
        userName={activeUser?.name ?? 'this user'}
        isSubmitting={isSubmitting}
        onCancel={() => setIsDeactivateModalOpen(false)}
        onConfirm={() => {
          void handleDeactivateConfirm()
        }}
      />
    </section>
  )
}
