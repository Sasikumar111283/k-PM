import type { ReactNode } from 'react'

/**
 * AccessibleIcon
 * 
 * Wrapper for icons that ensures WCAG 2.2 AA compliance by:
 * - Hiding decorative icons from assistive tech with aria-hidden="true"
 * - Labeling meaningful icons with aria-label or aria-labelledby
 * - Preventing redundant announcements when icons are alongside text labels
 * 
 * Design Principle:
 * An icon is decorative if its meaning is conveyed by nearby text. The badge text
 * "High Risk" makes the ⚠ icon decorative.
 * 
 * An icon is meaningful if it's the primary way to convey information. A standalone
 * ⚠ icon in a status badge with no text is meaningful.
 * 
 * Usage Examples:
 * ```
 * // Decorative icon (text conveys meaning)
 * <AccessibleIcon decorative>⚠</AccessibleIcon> High Risk
 *
 * // Meaningful icon (icon itself conveys meaning)
 * <AccessibleIcon label="Warning">⚠</AccessibleIcon>
 *
 * // Icon with aria-describedby pointing to external text
 * <AccessibleIcon describedBy="status-explanation">●</AccessibleIcon>
 * ```
 */

interface AccessibleIconProps {
  /** Icon content (SVG, emoji, symbol) */
  children: ReactNode
  /** If true, hides icon from screen readers (meaning conveyed by nearby text) */
  decorative?: boolean
  /** If provided, icon is meaningful and announced with this label */
  label?: string
  /** ID of element that describes the icon (e.g., for complex statuses) */
  describedBy?: string
  /** Optional CSS class for styling */
  className?: string
  /** aria-role for custom icon elements (defaults to "img" if meaningful) */
  ariaRole?: string
}

export default function AccessibleIcon({
  children,
  decorative = false,
  label,
  describedBy,
  className,
  ariaRole,
}: AccessibleIconProps) {
  // Decorative icons: hidden from screen readers
  if (decorative) {
    return (
      <span
        className={`accessible-icon accessible-icon-decorative ${className ?? ''}`.trim()}
        aria-hidden="true"
        role="presentation"
      >
        {children}
      </span>
    )
  }

  // Meaningful icons: announced to screen readers
  return (
    <span
      className={`accessible-icon accessible-icon-meaningful ${className ?? ''}`.trim()}
      role={ariaRole || 'img'}
      aria-label={label}
      aria-describedby={describedBy}
    >
      {children}
    </span>
  )
}
