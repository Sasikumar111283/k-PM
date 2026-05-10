import { useEffect, useRef, useState } from 'react'

interface UseMinimumSkeletonDisplayOptions {
  minVisibleMs?: number
}

/**
 * Keeps skeletons visible for a minimum duration once loading starts
 * so fast API responses do not cause a flash.
 */
export function useMinimumSkeletonDisplay(
  isLoading: boolean,
  options: UseMinimumSkeletonDisplayOptions = {},
): boolean {
  const { minVisibleMs = 300 } = options
  const [isVisible, setIsVisible] = useState(isLoading)
  const startedAtRef = useRef<number>(0)
  const hideTimerRef = useRef<ReturnType<typeof setTimeout> | null>(null)

  useEffect(() => {
    if (hideTimerRef.current) {
      clearTimeout(hideTimerRef.current)
      hideTimerRef.current = null
    }

    if (isLoading) {
      startedAtRef.current = Date.now()
      setIsVisible(true)
      return
    }

    if (!isVisible) {
      return
    }

    const elapsed = Date.now() - startedAtRef.current
    const remaining = minVisibleMs - elapsed

    if (remaining <= 0) {
      setIsVisible(false)
      return
    }

    hideTimerRef.current = setTimeout(() => {
      setIsVisible(false)
      hideTimerRef.current = null
    }, remaining)

    return () => {
      if (hideTimerRef.current) {
        clearTimeout(hideTimerRef.current)
        hideTimerRef.current = null
      }
    }
  }, [isLoading, isVisible, minVisibleMs])

  return isVisible
}
