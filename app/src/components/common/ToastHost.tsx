import { useEffect } from 'react'
import styles from './ToastHost.module.css'

export interface ToastItem {
  id: string
  message: string
  tone: 'success' | 'error' | 'info'
}

interface ToastHostProps {
  toasts: ToastItem[]
  onDismiss: (id: string) => void
  /** Auto-dismiss duration in ms. Defaults to 4000. Set to 0 to disable. */
  autoDismissMs?: number
}

/**
 * SCR-018 toast notification host (UXR-504).
 * Self-dismisses success toasts after autoDismissMs (default 4 s).
 * Error toasts persist until manually dismissed.
 * Positioned at bottom-right on desktop, bottom-center on mobile.
 */
export default function ToastHost({
  toasts,
  onDismiss,
  autoDismissMs = 4000,
}: ToastHostProps) {
  // Auto-dismiss success/info toasts
  useEffect(() => {
    if (!autoDismissMs || autoDismissMs <= 0) {
      return
    }

    const timers: ReturnType<typeof setTimeout>[] = []

    for (const toast of toasts) {
      if (toast.tone !== 'error') {
        const t = setTimeout(() => onDismiss(toast.id), autoDismissMs)
        timers.push(t)
      }
    }

    return () => {
      for (const t of timers) {
        clearTimeout(t)
      }
    }
  }, [toasts, autoDismissMs, onDismiss])

  if (toasts.length === 0) {
    return null
  }

  return (
    <div
      className={styles['toast-host']}
      aria-live="polite"
      aria-atomic="false"
      aria-label="Notifications"
    >
      {toasts.map((toast) => (
        <div
          key={toast.id}
          className={`${styles['toast']} ${styles[`toast-${toast.tone}`]}`}
          role={toast.tone === 'error' ? 'alert' : 'status'}
        >
          <span className={styles['toast-icon']}>
            {toast.tone === 'success' ? '✓' : toast.tone === 'error' ? '✕' : 'ℹ'}
          </span>
          <span className={styles['toast-message']}>{toast.message}</span>
          <button
            type="button"
            className={styles['toast-dismiss']}
            aria-label="Dismiss notification"
            onClick={() => onDismiss(toast.id)}
          >
            ×
          </button>
        </div>
      ))}
    </div>
  )
}
