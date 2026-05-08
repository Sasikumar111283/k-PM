import { useCallback } from 'react'

interface PopupAuthOptions {
  authorizationUrl: string
  callbackPath: string
  timeoutMs?: number
}

export interface PopupAuthResult {
  status: 'completed' | 'dismissed' | 'blocked' | 'timed-out'
  callbackUrl: string | null
}

export function usePopupAuth() {
  return useCallback(
    async ({ authorizationUrl, callbackPath, timeoutMs = 180000 }: PopupAuthOptions): Promise<PopupAuthResult> => {
      const popup = window.open(
        authorizationUrl,
        'propeliq-calendar-auth',
        'width=560,height=720,noopener,noreferrer',
      )

      if (!popup) {
        return {
          status: 'blocked',
          callbackUrl: null,
        }
      }

      const startedAt = Date.now()

      return new Promise<PopupAuthResult>((resolve) => {
        const timer = window.setInterval(() => {
          if (popup.closed) {
            window.clearInterval(timer)
            resolve({
              status: 'dismissed',
              callbackUrl: null,
            })
            return
          }

          if (Date.now() - startedAt >= timeoutMs) {
            window.clearInterval(timer)
            popup.close()
            resolve({
              status: 'timed-out',
              callbackUrl: null,
            })
            return
          }

          try {
            const popupUrl = popup.location.href
            const currentPath = popup.location.pathname
            if (popup.location.origin === window.location.origin && currentPath === callbackPath) {
              window.clearInterval(timer)
              popup.close()
              resolve({
                status: 'completed',
                callbackUrl: popupUrl,
              })
            }
          } catch {
            // Keep polling until popup returns to same origin.
          }
        }, 400)
      })
    },
    [],
  )
}
