import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { getDashboardRouteForRole, isKnownRole } from '../constants/roleRoutes'
import { useInactivitySessionTimer } from '../hooks/useInactivitySessionTimer'
import {
  login,
  keepAlive,
  signOutSession,
  type LoginResponse,
} from '../services/authApi'
import { setUnauthorizedHandler } from '../services/httpClient'
import { saveCurrentRouteDraft } from '../services/sessionDraftStorage'
import { createSessionChannel, type SessionChannel } from '../utils/sessionChannel'
import { mapAuthErrorToUi } from '../utils/authErrorMapper'
import type { AuthSession, LoginFormPayload, SignInResult } from '../types/authSession'
import type { ProfileSessionSnapshot } from '../types/profile'

interface SessionTimeoutContextValue {
  isWarningVisible: boolean
  countdownSeconds: number
  isSavingDraft: boolean
  draftWarning: string | null
  staySignedIn: () => Promise<void>
  saveAndSignOut: () => Promise<void>
}

interface AuthSessionContextValue {
  session: AuthSession | null
  profileSnapshot: ProfileSessionSnapshot | null
  isAuthenticated: boolean
  signIn: (payload: LoginFormPayload) => Promise<SignInResult>
  signOut: (reason?: 'manual' | 'session-expired' | 'unknown-role') => void
  setProfileSnapshot: (profile: ProfileSessionSnapshot | null) => void
  sessionTimeout: SessionTimeoutContextValue
}

const sessionStorageKey = 'propeliq.auth.session.v1'
const profileStorageKey = 'propeliq.profile.snapshot.v1'

const AuthSessionContext = createContext<AuthSessionContextValue | undefined>(undefined)

function createTabId(): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID()
  }

  return `tab-${Date.now()}-${Math.random().toString(16).slice(2)}`
}

function toSession(response: LoginResponse): AuthSession {
  return {
    accessToken: response.accessToken,
    refreshToken: response.refreshToken,
    role: response.role as AuthSession['role'],
    expiresIn: response.expiresIn,
    accessTokenExpiresAtUtc: response.accessTokenExpiresAtUtc,
  }
}

function readStoredSession(): AuthSession | null {
  const rawValue = localStorage.getItem(sessionStorageKey)
  if (!rawValue) {
    return null
  }

  try {
    const parsed = JSON.parse(rawValue) as AuthSession

    if (!isKnownRole(parsed.role)) {
      return null
    }

    return parsed
  } catch {
    return null
  }
}

function readStoredProfileSnapshot(): ProfileSessionSnapshot | null {
  const rawValue = localStorage.getItem(profileStorageKey)
  if (!rawValue) {
    return null
  }

  try {
    const parsed = JSON.parse(rawValue) as ProfileSessionSnapshot

    if (!parsed.email || !parsed.firstName || !parsed.lastName) {
      return null
    }

    return parsed
  } catch {
    return null
  }
}

export function AuthSessionProvider({ children }: { children: React.ReactNode }) {
  const navigate = useNavigate()
  const tabId = useMemo(() => createTabId(), [])
  const [session, setSession] = useState<AuthSession | null>(() => readStoredSession())
  const [profileSnapshotState, setProfileSnapshotState] = useState<ProfileSessionSnapshot | null>(() =>
    readStoredProfileSnapshot(),
  )
  const [isSavingDraft, setIsSavingDraft] = useState(false)
  const [draftWarning, setDraftWarning] = useState<string | null>(null)
  const sessionChannelRef = useRef<SessionChannel | null>(null)

  const publishSessionEvent = useCallback(
    (type: 'session-signout' | 'session-timeout-expired' | 'session-keepalive') => {
      sessionChannelRef.current?.publish({
        type,
        sourceTabId: tabId,
        occurredAtUtc: new Date().toISOString(),
      })
    },
    [tabId],
  )

  const saveCurrentDraft = useCallback(() => {
    const result = saveCurrentRouteDraft(window.location.pathname)
    setDraftWarning(result.warning)
    return result
  }, [])

  const clearSession = useCallback(() => {
    setSession(null)
    setProfileSnapshotState(null)
    localStorage.removeItem(sessionStorageKey)
    localStorage.removeItem(profileStorageKey)
  }, [])

  const storeSession = useCallback((nextSession: AuthSession) => {
    setSession(nextSession)
    localStorage.setItem(sessionStorageKey, JSON.stringify(nextSession))
  }, [])

  const setProfileSnapshot = useCallback((profile: ProfileSessionSnapshot | null) => {
    setProfileSnapshotState(profile)

    if (!profile) {
      localStorage.removeItem(profileStorageKey)
      return
    }

    localStorage.setItem(profileStorageKey, JSON.stringify(profile))
  }, [])

  const handleSessionExpired = useCallback(async () => {
    setIsSavingDraft(true)
    saveCurrentDraft()

    if (session) {
      await signOutSession({ refreshToken: session.refreshToken }, session.accessToken)
    }

    setIsSavingDraft(false)
    publishSessionEvent('session-timeout-expired')
    clearSession()
    navigate('/login?reason=session-expired', { replace: true })
  }, [clearSession, navigate, publishSessionEvent, saveCurrentDraft, session])

  const {
    isWarningVisible,
    countdownSeconds,
    resetTimer,
    dismissWarning,
  } = useInactivitySessionTimer({
    enabled: Boolean(session?.accessToken),
    onTimeout: () => {
      void handleSessionExpired()
    },
  })

  const signOut = useCallback(
    (reason: 'manual' | 'session-expired' | 'unknown-role' = 'manual') => {
      clearSession()
      dismissWarning()

      if (reason === 'session-expired') {
        navigate('/login?reason=session-expired', { replace: true })
        return
      }

      if (reason === 'unknown-role') {
        navigate('/login?reason=unknown-role', { replace: true })
        return
      }

      navigate('/login', { replace: true })
    },
    [clearSession, dismissWarning, navigate],
  )

  const staySignedIn = useCallback(async () => {
    if (!session) {
      return
    }

    const result = await keepAlive({ refreshToken: session.refreshToken }, session.accessToken)

    if (!result.ok || !isKnownRole(result.data.role)) {
      await handleSessionExpired()
      return
    }

    storeSession(toSession(result.data))
    setDraftWarning(null)
    resetTimer()
    publishSessionEvent('session-keepalive')
  }, [handleSessionExpired, publishSessionEvent, resetTimer, session, storeSession])

  const saveAndSignOut = useCallback(async () => {
    setIsSavingDraft(true)
    saveCurrentDraft()

    if (session) {
      await signOutSession({ refreshToken: session.refreshToken }, session.accessToken)
    }

    setIsSavingDraft(false)
    publishSessionEvent('session-signout')
    signOut('manual')
  }, [publishSessionEvent, saveCurrentDraft, session, signOut])

  const signIn = useCallback(
    async (payload: LoginFormPayload): Promise<SignInResult> => {
      const result = await login(payload)

      if (!result.ok) {
        return {
          ok: false,
          error: mapAuthErrorToUi(result.error),
        }
      }

      if (!isKnownRole(result.data.role)) {
        clearSession()

        return {
          ok: false,
          error: {
            type: 'unknown-role',
            message: 'Your account role is not recognized. Please sign in again or contact support.',
          },
        }
      }

      const redirectTo = getDashboardRouteForRole(result.data.role)

      if (!redirectTo) {
        clearSession()

        return {
          ok: false,
          error: {
            type: 'unknown-role',
            message: 'Your account role is not recognized. Please sign in again or contact support.',
          },
        }
      }

      storeSession(toSession(result.data))
      setProfileSnapshot(null)

      return {
        ok: true,
        redirectTo,
      }
    },
    [clearSession, setProfileSnapshot, storeSession],
  )

  useEffect(() => {
    const handleStorage = (event: StorageEvent) => {
      if (event.key === sessionStorageKey) {
        const nextSession = readStoredSession()
        setSession(nextSession)
      }

      if (event.key === profileStorageKey) {
        const nextProfile = readStoredProfileSnapshot()
        setProfileSnapshotState(nextProfile)
      }
    }

    window.addEventListener('storage', handleStorage)

    return () => {
      window.removeEventListener('storage', handleStorage)
    }
  }, [])

  useEffect(() => {
    const channel = createSessionChannel((message) => {
      if (message.sourceTabId === tabId) {
        return
      }

      if (message.type === 'session-signout') {
        clearSession()
        navigate('/login', { replace: true })
        return
      }

      if (message.type === 'session-timeout-expired') {
        clearSession()
        navigate('/login?reason=session-expired', { replace: true })
        return
      }

      if (message.type === 'session-keepalive') {
        setDraftWarning(null)
        resetTimer()
      }
    })

    sessionChannelRef.current = channel

    return () => {
      channel.close()
      sessionChannelRef.current = null
    }
  }, [clearSession, navigate, resetTimer, tabId])

  useEffect(() => {
    setUnauthorizedHandler(() => {
      void handleSessionExpired()
    })

    return () => {
      setUnauthorizedHandler(null)
    }
  }, [handleSessionExpired])

  const value = useMemo<AuthSessionContextValue>(
    () => ({
      session,
      profileSnapshot: profileSnapshotState,
      isAuthenticated: Boolean(session?.accessToken),
      signIn,
      signOut,
      setProfileSnapshot,
      sessionTimeout: {
        isWarningVisible,
        countdownSeconds,
        isSavingDraft,
        draftWarning,
        staySignedIn,
        saveAndSignOut,
      },
    }),
    [
      countdownSeconds,
      draftWarning,
      isSavingDraft,
      isWarningVisible,
      profileSnapshotState,
      saveAndSignOut,
      session,
      setProfileSnapshot,
      signIn,
      signOut,
      staySignedIn,
    ],
  )

  return <AuthSessionContext.Provider value={value}>{children}</AuthSessionContext.Provider>
}

export function useAuthSession(): AuthSessionContextValue {
  const context = useContext(AuthSessionContext)

  if (!context) {
    throw new Error('useAuthSession must be used within AuthSessionProvider')
  }

  return context
}
