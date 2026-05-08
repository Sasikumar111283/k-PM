import type { FormEvent } from 'react'
import IntakeValidationSummary from './IntakeValidationSummary'
import type {
  ManualIntakeFormData,
  ManualIntakeValidationError,
} from '../../types/manualIntake'

interface ManualIntakeFormProps {
  formData: ManualIntakeFormData
  fieldErrors: Record<string, string>
  summaryErrors: ManualIntakeValidationError[]
  isSubmitting: boolean
  isEditMode: boolean
  onChange: (field: keyof ManualIntakeFormData, value: string) => void
  onSubmit: () => void
  onCancel: () => void
}

export default function ManualIntakeForm({
  formData,
  fieldErrors,
  summaryErrors,
  isSubmitting,
  isEditMode,
  onChange,
  onSubmit,
  onCancel,
}: ManualIntakeFormProps) {
  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    onSubmit()
  }

  return (
    <form className="manual-intake-form" onSubmit={handleSubmit} noValidate>
      <IntakeValidationSummary errors={summaryErrors} />

      <section className="manual-intake-card" aria-labelledby="manual-symptoms-heading">
        <h2 id="manual-symptoms-heading">Chief Complaint and Symptoms</h2>

        <label htmlFor="manual-symptoms">Current symptoms *</label>
        <textarea
          id="manual-symptoms"
          value={formData.symptoms}
          onChange={(event) => onChange('symptoms', event.target.value)}
          placeholder="Describe your current symptoms and reason for this visit"
          aria-invalid={Boolean(fieldErrors.symptoms)}
          aria-describedby={fieldErrors.symptoms ? 'manual-symptoms-error' : undefined}
          required
        />
        {fieldErrors.symptoms ? (
          <p id="manual-symptoms-error" className="manual-field-error" role="alert">
            {fieldErrors.symptoms}
          </p>
        ) : null}
      </section>

      <section className="manual-intake-card" aria-labelledby="manual-medications-heading">
        <h2 id="manual-medications-heading">Current Medications</h2>

        <label htmlFor="manual-medications">Medications, vitamins, or supplements *</label>
        <textarea
          id="manual-medications"
          value={formData.medications}
          onChange={(event) => onChange('medications', event.target.value)}
          placeholder="Include dosage and frequency if known"
          aria-invalid={Boolean(fieldErrors.medications)}
          aria-describedby={fieldErrors.medications ? 'manual-medications-error' : undefined}
          required
        />
        {fieldErrors.medications ? (
          <p id="manual-medications-error" className="manual-field-error" role="alert">
            {fieldErrors.medications}
          </p>
        ) : null}
      </section>

      <section className="manual-intake-card" aria-labelledby="manual-allergies-heading">
        <h2 id="manual-allergies-heading">Allergies</h2>

        <label htmlFor="manual-allergies">Known allergies and reactions *</label>
        <textarea
          id="manual-allergies"
          value={formData.allergies}
          onChange={(event) => onChange('allergies', event.target.value)}
          placeholder="List allergies and the reaction you experience"
          aria-invalid={Boolean(fieldErrors.allergies)}
          aria-describedby={fieldErrors.allergies ? 'manual-allergies-error' : undefined}
          required
        />
        {fieldErrors.allergies ? (
          <p id="manual-allergies-error" className="manual-field-error" role="alert">
            {fieldErrors.allergies}
          </p>
        ) : null}
      </section>

      <section className="manual-intake-card" aria-labelledby="manual-history-heading">
        <h2 id="manual-history-heading">Medical History</h2>

        <label htmlFor="manual-history">Past conditions and relevant history *</label>
        <textarea
          id="manual-history"
          value={formData.medicalHistory}
          onChange={(event) => onChange('medicalHistory', event.target.value)}
          placeholder="Include diagnoses, procedures, and chronic conditions"
          aria-invalid={Boolean(fieldErrors.medicalHistory)}
          aria-describedby={fieldErrors.medicalHistory ? 'manual-history-error' : undefined}
          required
        />
        {fieldErrors.medicalHistory ? (
          <p id="manual-history-error" className="manual-field-error" role="alert">
            {fieldErrors.medicalHistory}
          </p>
        ) : null}
      </section>

      <section className="manual-intake-card" aria-labelledby="manual-vitals-heading">
        <h2 id="manual-vitals-heading">Vitals (Optional)</h2>

        <label htmlFor="manual-vitals">Recent measurements</label>
        <textarea
          id="manual-vitals"
          value={formData.vitals}
          onChange={(event) => onChange('vitals', event.target.value)}
          placeholder="Examples: BP 120/80, temperature 98.6F, heart rate 72"
          aria-invalid={Boolean(fieldErrors.vitals)}
          aria-describedby={fieldErrors.vitals ? 'manual-vitals-error' : undefined}
        />
        {fieldErrors.vitals ? (
          <p id="manual-vitals-error" className="manual-field-error" role="alert">
            {fieldErrors.vitals}
          </p>
        ) : null}
      </section>

      <div className="manual-intake-actions">
        <button type="button" className="manual-btn manual-btn-ghost" onClick={onCancel}>
          Cancel
        </button>
        <button type="submit" className="manual-btn manual-btn-primary" disabled={isSubmitting}>
          {isSubmitting ? 'Saving...' : isEditMode ? 'Update Intake' : 'Submit Intake'}
        </button>
      </div>
    </form>
  )
}
