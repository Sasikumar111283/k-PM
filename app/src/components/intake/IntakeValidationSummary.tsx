import type { ManualIntakeValidationError } from '../../types/manualIntake'

interface IntakeValidationSummaryProps {
  errors: ManualIntakeValidationError[]
}

export default function IntakeValidationSummary({ errors }: IntakeValidationSummaryProps) {
  if (errors.length === 0) {
    return null
  }

  return (
    <div className="manual-intake-validation-summary" role="alert" aria-live="assertive">
      <strong>Please correct the highlighted fields:</strong>
      <ul>
        {errors.map((error, index) => (
          <li key={`${error.field}-${index}`}>{error.message}</li>
        ))}
      </ul>
    </div>
  )
}
