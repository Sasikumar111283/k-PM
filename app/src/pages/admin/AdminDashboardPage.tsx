import { useCallback, useEffect, useMemo, useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { LoadingTable } from '../../components/loading'
import ToastHost, { type ToastItem } from '../../components/feedback/ToastHost'
import UserSearchPanel from '../../components/admin/UserSearchPanel'
import { useAuthSession } from '../../context/AuthSessionContext'
import { useMinimumSkeletonDisplay } from '../../hooks/useMinimumSkeletonDisplay'
import { getLatestDraftEntry } from '../../services/sessionDraftStorage'
import {
  resendVerificationEmail,
  searchAdminUsers,
} from '../../services/adminUsersApi'
import type { AdminUserListItem } from '../../types/adminUsers'
import '../../styles/accessibility.css'
import '../../components/admin/admin-user-management.css'

interface AdminDashboardLocationState {
  toastMessage?: string
  inviteFailureEmail?: string
  inviteFailureMessage?: string
}

export default function AdminDashboardPage() {
  const navigate = useNavigate()
  const location = useLocation()
  const { session } = useAuthSession()

  const [query, setQuery] = useState('')
  const [users, setUsers] = useState<AdminUserListItem[]>([])
  const [isLoading, setIsLoading] = useState(true)
  const [isSearching, setIsSearching] = useState(false)
  const [globalError, setGlobalError] = useState<string | null>(null)
  const [inviteFailureEmail, setInviteFailureEmail] = useState<string | null>(null)
  const [inviteFailureMessage, setInviteFailureMessage] = useState<string | null>(null)
  const [isResendingInvite, setIsResendingInvite] = useState(false)
  const [toasts, setToasts] = useState<ToastItem[]>([])
  const [isDraftDismissed, setIsDraftDismissed] = useState(false)
  const latestDraft = useMemo(() => getLatestDraftEntry(), [])
  const showResume = Boolean(latestDraft) && !isDraftDismissed
  const showLoadingSkeleton = useMinimumSkeletonDisplay(isLoading)

  const handleDismissToast = useCallback((id: string) => {
    setToasts((previous) => previous.filter((item) => item.id !== id))
  }, [])

  const pushToast = useCallback((message: string, tone: ToastItem['tone'] = 'success') => {
    setToasts((previous) => [
      ...previous,
      {
        id: `${Date.now()}-${Math.random().toString(16).slice(2)}`,
        message,
        tone,
        durationMs: 4000,
      },
    ])
  }, [])

  const loadUsers = useCallback(
    async (searchText: string, firstLoad: boolean) => {
      if (!session?.accessToken) {
        setGlobalError('You must be signed in as an Admin to manage users.')
        setIsLoading(false)
        setIsSearching(false)
        return
      }

      if (firstLoad) {
        setIsLoading(true)
      } else {
        setIsSearching(true)
      }

      const result = await searchAdminUsers(session.accessToken, searchText)

      if (!result.ok) {
        setGlobalError(result.error.message)
      } else {
        setGlobalError(null)
        setUsers(result.data)
      }

      setIsLoading(false)
      setIsSearching(false)
    },
    [session?.accessToken],
  )

  useEffect(() => {
    document.title = 'Admin User Management | PatientAccess'
  }, [])

  useEffect(() => {
    void loadUsers('', true)
  }, [loadUsers])

  useEffect(() => {
    const state = (location.state as AdminDashboardLocationState | null) ?? null

    if (!state) {
      return
    }

    if (state.toastMessage) {
      pushToast(state.toastMessage)
    }

    if (state.inviteFailureEmail) {
      setInviteFailureEmail(state.inviteFailureEmail)
      setInviteFailureMessage(
        state.inviteFailureMessage ??
          'Invitation delivery failed. You can resend verification for this account.',
      )
    }

    navigate(location.pathname, { replace: true, state: null })
  }, [location.pathname, location.state, navigate, pushToast])

  async function handleSearchSubmit(): Promise<void> {
    await loadUsers(query, false)
  }

  async function handleResendInvitation(): Promise<void> {
    if (!session?.accessToken || !inviteFailureEmail || isResendingInvite) {
      return
    }

    setIsResendingInvite(true)
    const result = await resendVerificationEmail(session.accessToken, inviteFailureEmail)
    setIsResendingInvite(false)

    if (!result.ok) {
      setGlobalError(result.error.message)
      return
    }

    setInviteFailureEmail(null)
    setInviteFailureMessage(null)
    pushToast('Verification email resend requested.', 'success')
  }

  const content = useMemo(() => {
    if (showLoadingSkeleton) {
      return (
        <LoadingTable rows={3} columns={5} />
      )
    }

    if (users.length === 0) {
      return (
        <div className="admin-empty-state">
          <h2>No users found</h2>
          <p>Try a different name or email, or create a new account.</p>
        </div>
      )
    }

    return (
      <div className="admin-users-card">
        <table className="admin-users-table" aria-label="User accounts">
          <thead>
            <tr>
              <th scope="col">Name</th>
              <th scope="col">Email</th>
              <th scope="col">Role</th>
              <th scope="col">Active status</th>
              <th scope="col">Actions</th>
            </tr>
          </thead>
          <tbody>
            {users.map((user) => (
              <tr key={user.userId}>
                <td>{user.name}</td>
                <td>{user.email}</td>
                <td>{user.role}</td>
                <td>
                  <span
                    className={`admin-status-pill ${
                      user.isActive ? 'admin-status-pill-active' : 'admin-status-pill-inactive'
                    }`}
                  >
                    {user.isActive ? 'Active' : 'Inactive'}
                  </span>
                </td>
                <td>
                  <button
                    type="button"
                    className="admin-button-secondary"
                    onClick={() => navigate(`/admin/users/${encodeURIComponent(user.userId)}`)}
                  >
                    Edit
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    )
  }, [showLoadingSkeleton, navigate, users])

  return (
    <section className="admin-user-page" aria-labelledby="admin-dashboard-title">
      <div className="admin-user-page-header">
        <div>
          <h1 id="admin-dashboard-title">User Accounts</h1>
          <p>Search, create, update roles, and deactivate accounts.</p>
        </div>
      </div>

      {globalError && (
        <div className="admin-alert" role="alert">
          <p>{globalError}</p>
          <button type="button" aria-label="Dismiss error" onClick={() => setGlobalError(null)}>
            ×
          </button>
        </div>
      )}

      {showResume && latestDraft && (
        <div className="draft-resume-banner" role="status" aria-live="polite">
          <p>
            You have unsaved changes from a previous session.
            <Link to={latestDraft.routePath}> Resume task</Link>
          </p>
          <button type="button" onClick={() => setIsDraftDismissed(true)}>
            Dismiss
          </button>
        </div>
      )}

      {inviteFailureEmail && inviteFailureMessage && (
        <div className="admin-info-banner" role="status" aria-live="polite">
          <p>{inviteFailureMessage}</p>
          <button
            type="button"
            className="admin-button-secondary"
            onClick={() => {
              void handleResendInvitation()
            }}
            disabled={isResendingInvite}
          >
            {isResendingInvite ? 'Resending...' : 'Resend Invitation'}
          </button>
        </div>
      )}

      <UserSearchPanel
        query={query}
        isSearching={isSearching}
        onQueryChange={setQuery}
        onSubmit={() => {
          void handleSearchSubmit()
        }}
        onCreateUser={() => navigate('/admin/users/new')}
      />

      {content}

      <ToastHost items={toasts} onDismiss={handleDismissToast} />
    </section>
  )
}
