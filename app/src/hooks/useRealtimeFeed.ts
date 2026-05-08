import { useCallback, useEffect, useRef, useState } from 'react'

interface UseRealtimeFeedOptions {
  enabled: boolean
  intervalMs: number
  poll: (signal: AbortSignal) => Promise<void>
}

interface RealtimeFeedState {
  isLoading: boolean
  isRefreshing: boolean
  lastSuccessAtUtc: string | null
}

export function useRealtimeFeed({ enabled, intervalMs, poll }: UseRealtimeFeedOptions): {
  state: RealtimeFeedState
  refreshNow: () => Promise<void>
} {
  const pollRef = useRef(poll)
  const runningRef = useRef(false)
  const timeoutRef = useRef<number | null>(null)
  const abortRef = useRef<AbortController | null>(null)
  const mountedRef = useRef(true)

  const [state, setState] = useState<RealtimeFeedState>({
    isLoading: enabled,
    isRefreshing: false,
    lastSuccessAtUtc: null,
  })

  useEffect(() => {
    pollRef.current = poll
  }, [poll])

  useEffect(() => {
    mountedRef.current = true

    return () => {
      mountedRef.current = false
    }
  }, [])

  const executePoll = useCallback(async () => {
    if (!enabled || runningRef.current) {
      return
    }

    runningRef.current = true
    setState((previous) => ({
      ...previous,
      isLoading: previous.lastSuccessAtUtc === null,
      isRefreshing: previous.lastSuccessAtUtc !== null,
    }))

    if (abortRef.current) {
      abortRef.current.abort()
    }

    const controller = new AbortController()
    abortRef.current = controller

    try {
      await pollRef.current(controller.signal)

      if (!mountedRef.current) {
        return
      }

      setState((previous) => ({
        ...previous,
        isLoading: false,
        isRefreshing: false,
        lastSuccessAtUtc: new Date().toISOString(),
      }))
    } finally {
      runningRef.current = false

      if (mountedRef.current) {
        setState((previous) => ({
          ...previous,
          isLoading: false,
          isRefreshing: false,
        }))
      }
    }
  }, [enabled])

  useEffect(() => {
    if (!enabled) {
      if (timeoutRef.current !== null) {
        window.clearTimeout(timeoutRef.current)
        timeoutRef.current = null
      }

      if (abortRef.current) {
        abortRef.current.abort()
        abortRef.current = null
      }

      setState((previous) => ({
        ...previous,
        isLoading: false,
        isRefreshing: false,
      }))
      return
    }

    let cancelled = false

    const schedule = () => {
      if (cancelled) {
        return
      }

      timeoutRef.current = window.setTimeout(() => {
        void executePoll().finally(() => {
          schedule()
        })
      }, intervalMs)
    }

    void executePoll().finally(() => {
      schedule()
    })

    return () => {
      cancelled = true

      if (timeoutRef.current !== null) {
        window.clearTimeout(timeoutRef.current)
        timeoutRef.current = null
      }

      if (abortRef.current) {
        abortRef.current.abort()
        abortRef.current = null
      }
    }
  }, [enabled, executePoll, intervalMs])

  return {
    state,
    refreshNow: executePoll,
  }
}
