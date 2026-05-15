import type { FormEvent } from 'react'
import { useMemo, useState } from 'react'
import InlineFieldError from '../common/InlineFieldError'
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
  const [duration, setDuration] = useState('1-2 weeks')
  const [severity, setSeverity] = useState(6)
  const [selectedAllergies, setSelectedAllergies] = useState<string[]>([])
  const [otherAllergy, setOtherAllergy] = useState('')
  const [selectedHistory, setSelectedHistory] = useState<string[]>([])

  const allergyOptions = useMemo(
    () => ['Penicillin', 'Sulfa drugs', 'NSAIDs (e.g. ibuprofen)', 'No known allergies'],
    [],
  )
  const historyOptions = useMemo(
    () => [
      'Hypertension',
      'Diabetes',
      'Heart disease',
      'Asthma',
      'Depression / Anxiety',
      'None of the above',
    ],
    [],
  )

  const syncAllergies = (nextSelected: string[], nextOther: string) => {
    const parts = [...nextSelected]
    const trimmedOther = nextOther.trim()
    if (trimmedOther) {
      parts.push(`Other: ${trimmedOther}`)
    }
    onChange('allergies', parts.join('; '))
  }

  const handleAllergyToggle = (value: string) => {
    const next = selectedAllergies.includes(value)
      ? selectedAllergies.filter((item) => item !== value)
      : [...selectedAllergies, value]

    setSelectedAllergies(next)
    syncAllergies(next, otherAllergy)
  }

  const handleHistoryToggle = (value: string) => {
    const next = selectedHistory.includes(value)
      ? selectedHistory.filter((item) => item !== value)
      : [...selectedHistory, value]

    setSelectedHistory(next)
    onChange('medicalHistory', next.join('; '))
  }

  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    onSubmit()
  }

  return (
    <form className="manual-intake-form figma-manual-form" onSubmit={handleSubmit} noValidate>
      <IntakeValidationSummary errors={summaryErrors} />

      <section className="manual-intake-card" aria-labelledby="manual-symptoms-heading">
        <h2 id="manual-symptoms-heading">Chief complaint</h2>

        <div className="manual-form-group">
          <label htmlFor="manual-symptoms">Primary reason for visit *</label>
          <textarea
            id="manual-symptoms"
            value={formData.symptoms}
            onChange={(event) => onChange('symptoms', event.target.value)}
            placeholder="Describe your main symptoms or concern..."
            aria-invalid={Boolean(fieldErrors.symptoms)}
            aria-describedby={fieldErrors.symptoms ? 'manual-symptoms-error' : undefined}
            required
          />
          {fieldErrors.symptoms ? (
            <InlineFieldError id="manual-symptoms-error" message={fieldErrors.symptoms} />
          ) : null}
        </div>

        <div className="manual-form-group">
          <label htmlFor="manual-duration">Duration</label>
          <select
            id="manual-duration"
            value={duration}
            onChange={(event) => {
              setDuration(event.target.value)
            }}
          >
            <option value="Less than 1 week">Less than 1 week</option>
            <option value="1-2 weeks">1-2 weeks</option>
            <option value="2-4 weeks">2-4 weeks</option>
            <option value="More than 1 month">More than 1 month</option>
            <option value="Chronic / ongoing">Chronic / ongoing</option>
          </select>
        </div>

        <div className="manual-form-group">
          <label htmlFor="manual-severity">Severity (1 = mild, 10 = severe)</label>
          <input
            id="manual-severity"
            type="range"
            min={1}
            max={10}
            value={severity}
            onChange={(event) => {
              setSeverity(Number(event.target.value))
            }}
          />
          <div className="manual-range-helper" aria-live="polite">
            <span>1 (Mild)</span>
            <span>Current: {severity}</span>
            <span>10 (Severe)</span>
          </div>
        </div>
      </section>

      <section className="manual-intake-card" aria-labelledby="manual-medications-heading">
        <h2 id="manual-medications-heading">Current medications</h2>

        <div className="manual-form-group">
          <label htmlFor="manual-medications">List any medications, vitamins, or supplements *</label>
          <textarea
            id="manual-medications"
            value={formData.medications}
            onChange={(event) => onChange('medications', event.target.value)}
            placeholder="e.g. Lisinopril 10mg daily, Vitamin D 1000 IU"
            aria-invalid={Boolean(fieldErrors.medications)}
            aria-describedby={fieldErrors.medications ? 'manual-medications-error' : undefined}
            required
          />
          <p className="manual-field-helper">Required, at least 5 characters. Include dosage and frequency if known.</p>
          {fieldErrors.medications ? (
            <InlineFieldError id="manual-medications-error" message={fieldErrors.medications} />
          ) : null}
        </div>
      </section>

      <section className="manual-intake-card" aria-labelledby="manual-allergies-heading">
        <h2 id="manual-allergies-heading">Allergies</h2>

        <div className="manual-form-group">
          <label>Do you have any known allergies? *</label>
          <div className="manual-check-grid" role="group" aria-label="Allergy selection">
            {allergyOptions.map((option) => (
              <label key={option} className="manual-check-item">
                <input
                  type="checkbox"
                  checked={selectedAllergies.includes(option)}
                  onChange={() => handleAllergyToggle(option)}
                />
                <span>{option}</span>
              </label>
            ))}
          </div>
          {fieldErrors.allergies ? (
            <InlineFieldError id="manual-allergies-error" message={fieldErrors.allergies} />
          ) : null}
        </div>

        <div className="manual-form-group">
          <label htmlFor="manual-allergy-other">Other allergies (describe reaction)</label>
          <textarea
            id="manual-allergy-other"
            value={otherAllergy}
            onChange={(event) => {
              const nextOther = event.target.value
              setOtherAllergy(nextOther)
              syncAllergies(selectedAllergies, nextOther)
            }}
            placeholder="e.g. Latex - hives and swelling"
          />
        </div>
      </section>

      <section className="manual-intake-card" aria-labelledby="manual-history-heading">
        <h2 id="manual-history-heading">Medical history</h2>

        <div className="manual-form-group">
          <label>Check any conditions that apply *</label>
          <div className="manual-check-grid two-col" role="group" aria-label="Medical history selection">
            {historyOptions.map((option) => (
              <label key={option} className="manual-check-item">
                <input
                  type="checkbox"
                  checked={selectedHistory.includes(option)}
                  onChange={() => handleHistoryToggle(option)}
                />
                <span>{option}</span>
              </label>
            ))}
          </div>
          {fieldErrors.medicalHistory ? (
            <InlineFieldError id="manual-history-error" message={fieldErrors.medicalHistory} />
          ) : null}
        </div>
      </section>

      <div className="manual-intake-actions">
        <button type="button" className="manual-btn manual-btn-ghost" onClick={onCancel}>
          Cancel
        </button>
        <div className="manual-intake-actions-right">
          <button
            type="button"
            className="manual-btn manual-btn-secondary"
            onClick={() => onChange('vitals', `Draft saved at ${new Date().toISOString()}`)}
          >
            Save draft
          </button>
          <button type="submit" className="manual-btn manual-btn-primary" disabled={isSubmitting}>
          {isSubmitting ? 'Saving...' : isEditMode ? 'Update Intake' : 'Submit Intake'}
          </button>
        </div>
      </div>
    </form>
  )
}
