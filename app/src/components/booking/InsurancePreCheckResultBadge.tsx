import type { InsurancePreCheckResult } from '../../types/insurancePreCheck'

interface InsurancePreCheckResultBadgeProps {
  result: InsurancePreCheckResult
}

function getToneClass(status: InsurancePreCheckResult['status']): string {
  if (status === 'Verified') {
    return 'insurance-result-verified'
  }

  if (status === 'Check Unavailable') {
    return 'insurance-result-warning'
  }

  if (status === 'Unverified') {
    return 'insurance-result-warning'
  }

  return 'insurance-result-neutral'
}

export default function InsurancePreCheckResultBadge({ result }: InsurancePreCheckResultBadgeProps) {
  return (
    <section className="insurance-result-card" aria-live="polite" aria-atomic="true">
      <div className="insurance-result-row">
        <span className={`insurance-result-pill ${getToneClass(result.status)}`}>
          Insurance status: {result.status}
        </span>
      </div>

      <p className="insurance-disclaimer">{result.disclaimer}</p>

      {result.lookupTimedOut && (
        <p className="slot-helper-text">
          Insurance lookup was temporarily unavailable. You can still continue and staff will verify details.
        </p>
      )}
    </section>
  )
}
