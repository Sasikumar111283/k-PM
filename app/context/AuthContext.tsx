'use client';

import React, {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useRef,
  useState,
} from 'react';
import { refreshToken as apiRefreshToken } from '@/lib/api/auth';
import { UserRole } from '@/types/auth';

interface AuthContextValue {
  accessToken: string | null;
  role: UserRole | null;
  /** Unix-ms timestamp when the current access token expires */
  expiresAt: number | null;
  isAuthenticated: boolean;
  setAuth: (token: string, role: UserRole, expiresIn: number) => void;
  clearAuth: () => void;
}

const AuthContext = createContext<AuthContextValue | null>(null);

/** Start refreshing 60 s before token expiry so in-flight requests don't fail (AC-3) */
const REFRESH_BEFORE_EXPIRY_MS = 60_000;

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [accessToken, setAccessToken] = useState<string | null>(null);
  const [role, setRole] = useState<UserRole | null>(null);
  const [expiresAt, setExpiresAt] = useState<number | null>(null);
  const timerRef = useRef<ReturnType<typeof setTimeout> | null>(null);

  function clearTimer() {
    if (timerRef.current) {
      clearTimeout(timerRef.current);
      timerRef.current = null;
    }
  }

  const scheduleRefresh = useCallback(
    (expiry: number) => {
      clearTimer();
      const delay = expiry - Date.now() - REFRESH_BEFORE_EXPIRY_MS;
      if (delay <= 0) return;

      timerRef.current = setTimeout(async () => {
        try {
          const res = await apiRefreshToken();
          const newExpiry = Date.now() + res.expiresIn * 1_000;
          setAccessToken(res.accessToken);
          setRole(res.role);
          setExpiresAt(newExpiry);
          scheduleRefresh(newExpiry);
        } catch {
          // Refresh failed — force re-login by clearing all auth state
          setAccessToken(null);
          setRole(null);
          setExpiresAt(null);
        }
      }, delay);
    },
    [], // eslint-disable-line react-hooks/exhaustive-deps
  );

  const setAuth = useCallback(
    (token: string, userRole: UserRole, expiresIn: number) => {
      const expiry = Date.now() + expiresIn * 1_000;
      setAccessToken(token);
      setRole(userRole);
      setExpiresAt(expiry);
      scheduleRefresh(expiry);
    },
    [scheduleRefresh],
  );

  const clearAuth = useCallback(() => {
    clearTimer();
    setAccessToken(null);
    setRole(null);
    setExpiresAt(null);
  }, []);

  // Clean up the refresh timer on unmount
  useEffect(() => () => clearTimer(), []);

  return (
    <AuthContext.Provider
      value={{
        accessToken,
        role,
        expiresAt,
        isAuthenticated: accessToken !== null,
        setAuth,
        clearAuth,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuthContext(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error('useAuthContext must be used within <AuthProvider>');
  }
  return ctx;
}
