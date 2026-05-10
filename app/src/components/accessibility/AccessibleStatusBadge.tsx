import type { ReactNode } from 'react'
import AccessibleIcon from '../accessibility/AccessibleIcon'

/**
 * AccessibleStatusBadge
 * 
 * Reusable component for communicating status through color + text + icon,
 * satisfying AC-3 and UXR-205 (status never communicated by color alone).
 * 
 * Design Pattern:
 * All status badges combine three communication channels:
 * 1. Semantic color (primary channel for visual users with normal color perception)
 * 2. Icon (secondary channel; meaningful icon that reinforces meaning)
 * 3. Text label (primary channel for screen readers; works for color-blind users)
 * 
 * Together, these three channels ensure information is accessible to users with:
 * - Normal color perception
 * - Color blindness (deuteranopia, protanopia, tritanopia)
 * - Screen readers
 * 
 * Usage:
 * ```
 * <AccessibleStatusBadge
 *   status="high-risk"
 *   icon="⚠"
 *   label="High Risk"
 *   tone="critical"
 * />
 * ```
 */

type StatusTone = 'critical' | 'warning' | 'success' | 'neutral' | 'info'

interface AccessibleStatusBadgeProps {
  /** Unique identifier for the status (e.g., 'high-risk', 'ai-suggested') */
  status: string
  /** Icon symbol (emoji or text symbol) */
  icon: string
  /** Visible and accessible text label describing the status */
  label: string
  /** Semantic tone for color styling */
  tone: StatusTone
  /** Optional CSS class for additional styling */
  className?: string
  /** Optional element to pass to aria-describedby for additional context */
  describedById?: string
  /** Optional role (default: "status") */
  ariaRole?: string
}

export default function AccessibleStatusBadge({
  status,
  icon,
  label,
  tone,
  className,
  describedById,
  ariaRole = 'status',
}: AccessibleStatusBadgeProps) {
  return (
    <span
      className={`accessible-status-badge accessible-status-badge-${tone} ${className ?? ''}`.trim()}
      role={ariaRole}
      aria-label={label}
      aria-describedby={describedById}
      data-status={status}
    >
      <AccessibleIcon decorative>{icon}</AccessibleIcon>
      <span className="accessible-status-badge-label">{label}</span>
    </span>
  )
}
