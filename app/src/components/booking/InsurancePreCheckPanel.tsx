import InlineFieldError from '../common/InlineFieldError'
import type { InsuranceDraft } from '../../types/bookingConfirm'

interface InsurancePreCheckPanelProps {
  value: InsuranceDraft
  errors: {
    providerName?: string
    memberId?: string
  }
  disabled?: boolean
  onChange: (next: InsuranceDraft) => void
}

export default function InsurancePreCheckPanel({
  value,
  errors,
  disabled,
  onChange,
}: InsurancePreCheckPanelProps) {
  return (
    <section className="insurance-precheck-panel" aria-labelledby="insurance-precheck-title">
      <header>
        <h3 id="insurance-precheck-title">Insurance soft pre-check</h3>
        <p className="slot-helper-text">Enter provider and member ID to run a soft pre-check during booking.</p>
      </header>

      <div className="slot-search-form-grid">
        <div className="slot-search-form-group">
          <label htmlFor="booking-insurance-provider">Insurance provider</label>
          <input
            id="booking-insurance-provider"
            type="text"
            value={value.providerName}
            onChange={(event) => {
              onChange({
                ...value,
                providerName: event.target.value,
              })
            }}
            className={errors.providerName ? 'field-invalid' : undefined}
            aria-invalid={Boolean(errors.providerName)}
            aria-describedby={errors.providerName ? 'booking-insurance-provider-error' : undefined}
            disabled={disabled}
            autoComplete="organization"
            placeholder="e.g. Blue Shield of California"
          />
          {errors.providerName && (
            <InlineFieldError id="booking-insurance-provider-error" message={errors.providerName} />
          )}
        </div>

        <div className="slot-search-form-group">
          <label htmlFor="booking-insurance-member-id">Insurance member ID</label>
          <input
            id="booking-insurance-member-id"
            type="text"
            value={value.memberId}
            onChange={(event) => {
              onChange({
                ...value,
                memberId: event.target.value,
              })
            }}
            className={errors.memberId ? 'field-invalid' : undefined}
            aria-invalid={Boolean(errors.memberId)}
            aria-describedby={errors.memberId ? 'booking-insurance-member-id-error' : undefined}
            disabled={disabled}
            autoComplete="off"
            placeholder="e.g. BSC-001-DEMO"
          />
          {errors.memberId && (
            <InlineFieldError id="booking-insurance-member-id-error" message={errors.memberId} />
          )}
        </div>
      </div>
    </section>
  )
}
