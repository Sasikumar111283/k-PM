/**
 * useAutoRefresh Hook
 * Manages automatic refresh of staff appointments within 30-second SLA
 * Watches for refresh marker updates and triggers stale data replacement
 * 
 * Satisfies UXR-502: Appointment slot calendar MUST refresh within 30 seconds
 * Implements polling with abort support and error resilience
 */

import { useCallback, useEffect, useRef, useState } from 'react'
import type { StaffDashboardApiError, StaffDashboardResponse } from '../types/staffDashboard'

interface UseAutoRefreshOptions {
  enabled: boolean
  intervalMs?: number // Default 30000ms (30 seconds)
  fetchAppointments: (signal: AbortSignal) => Promise<StaffDashboardResponse | null>
  onDataUpdate?: (data: StaffDashboardResponse) => void
  onError?: (error: StaffDashboardApiError | null) => void
}

interface AutoRefreshState {
  isLoading: boolean
  isRefreshing: boolean
  lastRefreshMarker: string | null
  lastSuccessAt: Date | null
  error: StaffDashboardApiError | null
}

/**
 * Hook for automatic staff appointment refresh with marker-based staleness detection
 * 
 * @param options Configuration with fetch function and callbacks
 * @returns Current refresh state and manual refresh trigger
 */
export function useAutoRefresh({
  enabled,
  intervalMs = 30000, // Default 30 seconds per UXR-502
  fetchAppointments,
  onDataUpdate,
  onError,
}: UseAutoRefreshOptions): {
  state: AutoRefreshState
  refreshNow: () => Promise<void>
} {
  const fetchRef = useRef(fetchAppointments)
  const runningRef = useRef(false)
  const timeoutRef = useRef<ReturnType<typeof setTimeout> | null>(null)
  const abortRef = useRef<AbortController | null>(null)
  const mountedRef = useRef(true)

  const [state, setState] = useState<AutoRefreshState>({
    isLoading: enabled,
    isRefreshing: false,
    lastRefreshMarker: null,
    lastSuccessAt: null,
    error: null,
  })

  // Keep fetch function reference current
  useEffect(() => {
    fetchRef.current = fetchAppointments
  }, [fetchAppointments])

  // Cleanup on unmount
  useEffect(() => {
    mountedRef.current = true

    return () => {
      mountedRef.current = false
      if (abortRef.current) {
        abortRef.current.abort()
      }
      if (timeoutRef.current !== null) {
        clearTimeout(timeoutRef.current)
      }
    }
  }, [])

  /**
   * Execute a single fetch cycle
   * Returns true if data was refreshed, false if stale or error
   */
  const executeFetch = useCallback(async (): Promise<boolean> => {
    if (!enabled || runningRef.current) {
      return false
    }

    runningRef.current = true

    try {
      // Cancel any pending requests
      if (abortRef.current) {
        abortRef.current.abort()
      }

      abortRef.current = new AbortController()
      const data = await fetchRef.current(abortRef.current.signal)

      if (!mountedRef.current) {
        return false
      }

      if (!data) {
        // Null data indicates error handled upstream
        setState((prev) => ({
          ...prev,
          isRefreshing: false,
          isLoading: false,
          error: null,
        }))
        return false
      }

      // Check if refresh marker actually changed (stale data detection)
      const newMarker = data.metadata.refreshContract.refreshMarker
      const markerChanged = Boolean(newMarker && newMarker !== state.lastRefreshMarker)

      setState((prev) => ({
        ...prev,
        isRefreshing: false,
        isLoading: false,
        lastRefreshMarker: newMarker,
        lastSuccessAt: new Date(),
        error: null,
      }))

      // Notify parent component of new data
      onDataUpdate?.(data)

      return newMarker ? markerChanged : true
    } catch (err) {
      if (!mountedRef.current) {
        return false
      }

      // Distinguish abort from other errors
      if (err instanceof Error && err.name === 'AbortError') {
        return false
      }

      const error: StaffDashboardApiError = {
        status: 0,
        code: 'REFRESH_ERROR',
        message: err instanceof Error ? err.message : 'Refresh failed',
      }

      setState((prev) => ({
        ...prev,
        isRefreshing: false,
        isLoading: false,
        error,
      }))

      onError?.(error)
      return false
    } finally {
      runningRef.current = false
    }
  }, [enabled, state.lastRefreshMarker, onDataUpdate, onError])

  /**
   * Manual trigger to refresh immediately
   */
  const refreshNow = useCallback(async () => {
    setState((prev) => ({
      ...prev,
      isRefreshing: true,
    }))

    await executeFetch()
  }, [executeFetch])

  /**
   * Polling loop: Execute fetch and schedule next cycle
   */
  const scheduleNextFetch = useCallback(() => {
    if (!enabled || !mountedRef.current) {
      return
    }

    if (timeoutRef.current !== null) {
      clearTimeout(timeoutRef.current)
    }

    timeoutRef.current = setTimeout(() => {
      void executeFetch().then(() => {
        scheduleNextFetch()
      })
    }, intervalMs)
  }, [enabled, intervalMs, executeFetch])

  /**
   * Start polling on mount or when enabled changes
   */
  useEffect(() => {
    if (!enabled) {
      if (timeoutRef.current !== null) {
        clearTimeout(timeoutRef.current)
        timeoutRef.current = null
      }
      return
    }

    // Initial load
    void executeFetch().then(() => {
      scheduleNextFetch()
    })

    return () => {
      if (timeoutRef.current !== null) {
        clearTimeout(timeoutRef.current)
      }
    }
  }, [enabled, executeFetch, scheduleNextFetch])

  return {
    state,
    refreshNow,
  }
}
