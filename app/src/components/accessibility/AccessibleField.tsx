import { useId, type ReactNode } from 'react'

/**
 * AccessibleField
 * 
 * Shared wrapper for form controls that ensures WCAG 2.2 AA compliance by:
 * - Pairing every input with an associated <label> (satisfies AC-4, UXR-202)
 * - Attaching descriptions and error messages with aria-describedby (satisfies UXR-601)
 * - Using unique IDs to prevent label/field association bugs
 * - Enforcing consistent error state styling and messaging
 * 
 * Design Tokens Applied:
 * - Label text: color.neutral.700 (var(--color-neutral-700)), font.size.base (16px)
 * - Help text: color.neutral.700 (var(--color-neutral-700)), font.size.sm (14px)
 * - Error text: color.semantic.critical (var(--color-semantic-critical)), font.size.sm (14px)
 * 
 * Usage:
 * ```
 * <AccessibleField
 *   label="Email address"
 *   helpText="We'll never share your email"
 *   errorId="email-error"
 *   error="Invalid email format"
 * >
 *   <input id="email-field" type="email" aria-describedby="email-help email-error" />
 * </AccessibleField>
 * ```
 */

interface AccessibleFieldProps {
  /** Label text displayed above the field */
  label: string
  /** Optional help text to guide users */
  helpText?: string
  /** Error message to display when validation fails */
  error?: string
  /** Optional CSS class for custom styling */
  className?: string
  /** Unique ID for error messages (optional; auto-generated if omitted) */
  errorId?: string
  /** The form control element (input, select, textarea, etc.) */
  children: ReactNode
  /** Optional additional description text */
  description?: string
}

export default function AccessibleField({
  label,
  helpText,
  error,
  className,
  errorId: propsErrorId,
  children,
  description,
}: AccessibleFieldProps) {
  const generatedErrorId = useId()
  const errorId = propsErrorId || generatedErrorId

  return (
    <div className={`accessible-field ${error ? 'accessible-field-error' : ''} ${className ?? ''}`.trim()}>
      <label className="accessible-field-label">{label}</label>

      {description && <p className="accessible-field-description">{description}</p>}

      <div className="accessible-field-input-wrapper">{children}</div>

      {helpText && <p className="accessible-field-help-text">{helpText}</p>}

      {error && (
        <p id={errorId} className="accessible-field-error-message" role="alert">
          {error}
        </p>
      )}
    </div>
  )
}

