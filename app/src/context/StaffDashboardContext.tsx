/**
 * Staff Dashboard Context
 * Manages staff appointments with embedded risk data and auto-refresh coordination
 * Preserves stale-safe data on network errors to maintain UI availability
 */

import { createContext, useCallback, useContext, useMemo, useState } from 'react'
import { useAuthSession } from './AuthSessionContext'
import { useAutoRefresh } from '../hooks/useAutoRefresh'
import { getStaffAppointments } from '../services/staffDashboardApi'
import type { StaffAppointmentItem, StaffDashboardResponse, StaffDashboardApiError } from '../types/staffDashboard'

interface StaffDashboardContextValue {
  // Data
  appointments: StaffAppointmentItem[]
  isLoading: boolean
  isRefreshing: boolean
  lastRefreshAt: Date | null
  
  // Error state (non-blocking)
  error: StaffDashboardApiError | null
  dismissError: () => void
  
  // Refresh control
  refreshNow: () => Promise<void>
  
  // Filter state
  activeFilter: 'all' | 'high-risk' | 'pending'
  setActiveFilter: (filter: 'all' | 'high-risk' | 'pending') => void
}

const StaffDashboardContext = createContext<StaffDashboardContextValue | undefined>(undefined)

/**
 * Provider component for staff dashboard state management
 * Coordinates appointment fetching, risk indicators, and auto-refresh
 */
export function StaffDashboardProvider({ children }: { children: React.ReactNode }) {
  const { session } = useAuthSession()
  
  // Data state
  const [appointments, setAppointments] = useState<StaffAppointmentItem[]>([])
  const [lastRefreshAt, setLastRefreshAt] = useState<Date | null>(null)
  
  // Error state (non-blocking, dismissible)
  const [error, setError] = useState<StaffDashboardApiError | null>(null)
  
  // Filter state
  const [activeFilter, setActiveFilter] = useState<'all' | 'high-risk' | 'pending'>('all')

  /**
   * Fetch staff appointments from backend
   * Handles both initial load and refresh cycles
   */
  const fetchStaffAppointments = useCallback(
    async (signal: AbortSignal): Promise<StaffDashboardResponse | null> => {
      if (signal.aborted) {
        return null
      }

      if (!session?.accessToken) {
        return null
      }

      try {
        const result = await getStaffAppointments(session.accessToken, activeFilter)

        if (!result.ok) {
          // On error, preserve last-known appointments (UXR edge case)
          // Error will be shown as non-blocking banner
          return null
        }

        // Update appointments on successful fetch
        setAppointments(result.data.appointments)
        setLastRefreshAt(new Date())
        setError(null) // Clear error on successful refresh

        return result.data
      } catch (err) {
        if (err instanceof Error && err.name === 'AbortError') {
          return null
        }

        // Log but don't crash
        console.error('Error fetching staff appointments:', err)
        return null
      }
    },
    [session?.accessToken, activeFilter],
  )

  /**
   * Handle refresh errors
   * Set error state for non-blocking UI banner
   */
  const handleRefreshError = useCallback((err: StaffDashboardApiError | null) => {
    if (err) {
      setError(err)
    }
  }, [])

  /**
   * Dismiss error banner (user action)
   */
  const dismissError = useCallback(() => {
    setError(null)
  }, [])

  /**
   * Setup auto-refresh polling at 30-second interval
   * Watches refresh marker for stale data detection
   */
  const { state: refreshState, refreshNow } = useAutoRefresh({
    enabled: !!session?.accessToken,
    intervalMs: 30000, // 30 seconds per UXR-502
    fetchAppointments: fetchStaffAppointments,
    onError: handleRefreshError,
  })

  const contextValue: StaffDashboardContextValue = useMemo(
    () => ({
      appointments,
      isLoading: refreshState.isLoading,
      isRefreshing: refreshState.isRefreshing,
      lastRefreshAt,
      error,
      dismissError,
      refreshNow,
      activeFilter,
      setActiveFilter,
    }),
    [appointments, refreshState, lastRefreshAt, error, dismissError, refreshNow, activeFilter],
  )

  return (
    <StaffDashboardContext.Provider value={contextValue}>
      {children}
    </StaffDashboardContext.Provider>
  )
}

/**
 * Hook to access staff dashboard context
 * @throws Error if used outside StaffDashboardProvider
 */
export function useStaffDashboard(): StaffDashboardContextValue {
  const context = useContext(StaffDashboardContext)
  if (context === undefined) {
    throw new Error('useStaffDashboard must be used within StaffDashboardProvider')
  }
  return context
}
