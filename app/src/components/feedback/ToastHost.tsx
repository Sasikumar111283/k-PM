import { useEffect, useRef } from 'react'

export interface ToastItem {
  id: string
  message: string
  tone?: 'success' | 'error' | 'info' | 'warning'
  durationMs?: number
}

interface ToastHostProps {
  items: ToastItem[]
  onDismiss: (id: string) => void
}

export default function ToastHost({ items, onDismiss }: ToastHostProps) {
  const timersRef = useRef<Map<string, number>>(new Map())
  const hasAssertive = items.some((item) => {
    const tone = item.tone ?? 'success'
    return tone === 'error' || tone === 'warning'
  })

  useEffect(() => {
    items.forEach((item) => {
      if (timersRef.current.has(item.id)) {
        return
      }

      const tone = item.tone ?? 'success'
      if ((tone === 'error' || tone === 'warning') && item.durationMs === undefined) {
        return
      }

      const duration = item.durationMs ?? 4000
      const timeoutId = window.setTimeout(() => {
        onDismiss(item.id)
        timersRef.current.delete(item.id)
      }, duration)

      timersRef.current.set(item.id, timeoutId)
    })

    timersRef.current.forEach((timeoutId, id) => {
      if (items.some((item) => item.id === id)) {
        return
      }

      window.clearTimeout(timeoutId)
      timersRef.current.delete(id)
    })

    return () => {
      timersRef.current.forEach((timeoutId) => {
        window.clearTimeout(timeoutId)
      })
      timersRef.current.clear()
    }
  }, [items, onDismiss])

  if (items.length === 0) {
    return null
  }

  return (
    <div className="toast-host" aria-live={hasAssertive ? 'assertive' : 'polite'} aria-atomic="true">
      {items.map((item) => {
        const tone = item.tone ?? 'success'

        return (
          <div
            key={item.id}
            className={`toast-item ${tone}`}
            role={tone === 'error' ? 'alert' : 'status'}
          >
            <span>{item.message}</span>
            <button
              type="button"
              className="toast-dismiss"
              onClick={() => {
                onDismiss(item.id)
              }}
              aria-label="Dismiss notification"
            >
              ×
            </button>
          </div>
        )
      })}
    </div>
  )
}
