import { useEffect, useRef, type ReactNode } from 'react'

/**
 * FocusScope
 * 
 * Reusable focus management utility for dialogs and overlays that:
 * - Traps focus within the scope (keyboard navigation stays inside)
 * - Sets initial focus to a specific element or the first focusable element
 * - Restores focus to the triggering element when the scope unmounts
 * - Satisfies WCAG 2.2 AA dialog pattern requirements (AC-4)
 * 
 * Keyboard Behavior:
 * - Tab: move forward to next focusable element; wraps to first from last
 * - Shift+Tab: move backward; wraps to last from first
 * - Escape: optional callback to close the modal
 * 
 * Usage:
 * ```
 * <FocusScope
 *   onEscape={() => setIsOpen(false)}
 *   initialFocus={submitButtonRef}
 * >
 *   <div role="dialog" aria-modal="true">
 *     <h2>Confirm action</h2>
 *     <button ref={submitButtonRef}>Submit</button>
 *     <button>Cancel</button>
 *   </div>
 * </FocusScope>
 * ```
 */

interface FocusScopeProps {
  children: ReactNode
  /** Callback fired when Escape key is pressed */
  onEscape?: () => void
  /** Optional ref or element to receive initial focus; defaults to first focusable */
  initialFocus?: React.RefObject<HTMLElement> | HTMLElement
  /** Whether to restore focus on unmount (default: true) */
  restoreFocusOnUnmount?: boolean
}

const FOCUSABLE_SELECTORS = [
  'button:not([disabled])',
  'a[href]',
  'input:not([disabled])',
  'select:not([disabled])',
  'textarea:not([disabled])',
  '[tabindex]:not([tabindex="-1"])',
]

export default function FocusScope({
  children,
  onEscape,
  initialFocus,
  restoreFocusOnUnmount = true,
}: FocusScopeProps) {
  const scopeRef = useRef<HTMLDivElement>(null)
  const previousActiveElementRef = useRef<HTMLElement | null>(null)

  // Get the actual DOM element from ref or direct element
  const getInitialFocusElement = (): HTMLElement | null => {
    if (!initialFocus) {
      return null
    }

    if ('current' in initialFocus) {
      return initialFocus.current
    }

    return initialFocus as HTMLElement
  }

  // Set up focus trap and initial focus
  useEffect(() => {
    const scope = scopeRef.current
    if (!scope) {
      return
    }

    // Store the currently focused element to restore later
    previousActiveElementRef.current = document.activeElement as HTMLElement

    // Set initial focus
    const initialElement = getInitialFocusElement()
    if (initialElement) {
      initialElement.focus()
    } else {
      // Focus first focusable element
      const focusableElements = scope.querySelectorAll<HTMLElement>(
        FOCUSABLE_SELECTORS.join(',')
      )
      if (focusableElements.length > 0) {
        focusableElements[0].focus()
      }
    }

    // Handle keyboard navigation
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape' && onEscape) {
        event.preventDefault()
        onEscape()
        return
      }

      if (event.key === 'Tab') {
        const focusableElements = Array.from(
          scope.querySelectorAll<HTMLElement>(FOCUSABLE_SELECTORS.join(','))
        )

        if (focusableElements.length === 0) {
          event.preventDefault()
          return
        }

        const currentElement = document.activeElement as HTMLElement
        const currentIndex = focusableElements.indexOf(currentElement)

        let nextIndex = currentIndex
        if (event.shiftKey) {
          // Shift+Tab: move backward
          nextIndex = currentIndex === 0 ? focusableElements.length - 1 : currentIndex - 1
        } else {
          // Tab: move forward
          nextIndex = currentIndex === focusableElements.length - 1 ? 0 : currentIndex + 1
        }

        event.preventDefault()
        focusableElements[nextIndex].focus()
      }
    }

    scope.addEventListener('keydown', handleKeyDown)

    return () => {
      scope.removeEventListener('keydown', handleKeyDown)

      // Restore focus on unmount
      if (restoreFocusOnUnmount && previousActiveElementRef.current) {
        previousActiveElementRef.current.focus()
      }
    }
  }, [onEscape, restoreFocusOnUnmount])

  return <div ref={scopeRef}>{children}</div>
}
