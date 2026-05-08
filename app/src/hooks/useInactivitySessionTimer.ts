import { useCallback, useEffect, useMemo, useRef, useState } from 'react'

interface UseInactivitySessionTimerOptions {
  enabled: boolean
  warningAfterMs?: number
  timeoutAfterMs?: number
  onTimeout: () => void
}

interface InactivityTimerState {
  isWarningVisible: boolean
  countdownSeconds: number
  resetTimer: () => void
  dismissWarning: () => void
  forceTimeout: () => void
}

const DEFAULT_WARNING_AFTER_MS = 13 * 60 * 1000
const DEFAULT_TIMEOUT_AFTER_MS = 15 * 60 * 1000
const MIN_ACTIVITY_RESET_MS = 1000

export function useInactivitySessionTimer({
  enabled,
  warningAfterMs = DEFAULT_WARNING_AFTER_MS,
  timeoutAfterMs = DEFAULT_TIMEOUT_AFTER_MS,
  onTimeout,
}: UseInactivitySessionTimerOptions): InactivityTimerState {
  const [isWarningVisible, setIsWarningVisible] = useState(false)
  const [countdownSeconds, setCountdownSeconds] = useState(
    Math.max(0, Math.ceil((timeoutAfterMs - warningAfterMs) / 1000)),
  )

  const warningTimeoutRef = useRef<number | null>(null)
  const countdownIntervalRef = useRef<number | null>(null)
  const lastResetRef = useRef(0)
  const onTimeoutRef = useRef(onTimeout)

  useEffect(() => {
    onTimeoutRef.current = onTimeout
  }, [onTimeout])

  const clearAllTimers = useCallback(() => {
    if (warningTimeoutRef.current !== null) {
      window.clearTimeout(warningTimeoutRef.current)
      warningTimeoutRef.current = null
    }

    if (countdownIntervalRef.current !== null) {
      window.clearInterval(countdownIntervalRef.current)
      countdownIntervalRef.current = null
    }
  }, [])

  const dismissWarning = useCallback(() => {
    setIsWarningVisible(false)
    setCountdownSeconds(Math.max(0, Math.ceil((timeoutAfterMs - warningAfterMs) / 1000)))
  }, [timeoutAfterMs, warningAfterMs])

  const showWarning = useCallback(() => {
    const initialCountdown = Math.max(0, Math.ceil((timeoutAfterMs - warningAfterMs) / 1000))

    setIsWarningVisible(true)
    setCountdownSeconds(initialCountdown)

    if (countdownIntervalRef.current !== null) {
      window.clearInterval(countdownIntervalRef.current)
    }

    countdownIntervalRef.current = window.setInterval(() => {
      setCountdownSeconds((previous) => {
        if (previous <= 1) {
          if (countdownIntervalRef.current !== null) {
            window.clearInterval(countdownIntervalRef.current)
            countdownIntervalRef.current = null
          }

          onTimeoutRef.current()
          return 0
        }

        return previous - 1
      })
    }, 1000)
  }, [timeoutAfterMs, warningAfterMs])

  const scheduleWarning = useCallback(() => {
    clearAllTimers()

    warningTimeoutRef.current = window.setTimeout(() => {
      showWarning()
    }, warningAfterMs)
  }, [clearAllTimers, showWarning, warningAfterMs])

  const resetTimer = useCallback(() => {
    dismissWarning()
    scheduleWarning()
    lastResetRef.current = Date.now()
  }, [dismissWarning, scheduleWarning])

  const forceTimeout = useCallback(() => {
    clearAllTimers()
    setCountdownSeconds(0)
    setIsWarningVisible(false)
    onTimeoutRef.current()
  }, [clearAllTimers])

  const activityEvents = useMemo(
    () => ['mousemove', 'mousedown', 'keydown', 'scroll', 'touchstart', 'click'],
    [],
  )

  useEffect(() => {
    if (!enabled) {
      clearAllTimers()
      dismissWarning()
      return
    }

    const onUserActivity = () => {
      if (isWarningVisible) {
        return
      }

      const now = Date.now()
      if (now - lastResetRef.current < MIN_ACTIVITY_RESET_MS) {
        return
      }

      lastResetRef.current = now
      scheduleWarning()
    }

    const onVisibility = () => {
      if (!document.hidden) {
        onUserActivity()
      }
    }

    scheduleWarning()

    for (const eventName of activityEvents) {
      window.addEventListener(eventName, onUserActivity, { passive: true })
    }

    document.addEventListener('visibilitychange', onVisibility)

    return () => {
      for (const eventName of activityEvents) {
        window.removeEventListener(eventName, onUserActivity)
      }

      document.removeEventListener('visibilitychange', onVisibility)
      clearAllTimers()
    }
  }, [activityEvents, clearAllTimers, dismissWarning, enabled, isWarningVisible, scheduleWarning])

  return {
    isWarningVisible,
    countdownSeconds,
    resetTimer,
    dismissWarning,
    forceTimeout,
  }
}
