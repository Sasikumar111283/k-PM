import type { RecentlyRejectedCode } from '../../types/clinicalCodeSuggestion'
import ConfidenceBar from '../common/ConfidenceBar'
import ResponsiveTableCard from '../responsive/ResponsiveTableCard'
import styles from './RejectedCodeReviewTable.module.css'

interface RejectedCodeReviewTableProps {
  rows: RecentlyRejectedCode[]
}

function formatDateTime(iso: string | null): string {
  if (!iso) return '—'
  try {
    return new Date(iso).toLocaleDateString(undefined, {
      year: 'numeric',
      month: 'short',
      day: 'numeric',
    })
  } catch {
    return '—'
  }
}

/**
 * SCR-023 recently rejected codes table (AC-3).
 *
 * Renders a deterministic empty state when no rejections are present.
 * Confidence bar uses the shared ConfidenceBar component (UXR-404, UXR-205).
 */
export default function RejectedCodeReviewTable({ rows }: RejectedCodeReviewTableProps) {
  if (rows.length === 0) {
    return (
      <section className={styles['section-card']}>
        <h2 className={styles['section-title']}>Recently rejected codes</h2>
        <div className={styles['no-data']} role="status">
          <span className={styles['no-data-icon']} aria-hidden="true">🔍</span>
          <p className={styles['no-data-title']}>No rejected codes</p>
          <p className={styles['no-data-subtitle']}>
            Rejected code suggestions will appear here once providers begin reviewing suggestions.
          </p>
        </div>
      </section>
    )
  }

  return (
    <section className={styles['section-card']}>
      <h2 className={styles['section-title']}>Recently rejected codes</h2>
      <div className={styles['mobile-cards']}>
        {rows.map((row) => (
          <ResponsiveTableCard
            key={`reject-card-${row.suggestionId}`}
            className={styles['mobile-card']}
            title={row.codeValue}
            subtitle={row.codeDescription}
            badge={<span className={styles['code-type-badge']}>{row.codeType}</span>}
            fields={[
              {
                label: 'Confidence',
                value: <ConfidenceBar score={row.confidenceScore} trackWidth="72px" />,
              },
              {
                label: 'Reject reason',
                value: row.rejectReason ?? <span className={styles['no-reason-text']}>No reason given</span>,
              },
              {
                label: 'Rejected by',
                value: row.rejectedBy ?? '—',
              },
              {
                label: 'Date',
                value: formatDateTime(row.rejectedAt),
              },
            ]}
          />
        ))}
      </div>

      <div className={styles['table-wrap']}>
        <table
          className={styles['table']}
          aria-label="Recently rejected code suggestions for model review"
        >
          <thead>
            <tr>
              <th scope="col">Code</th>
              <th scope="col">Description</th>
              <th scope="col">Confidence</th>
              <th scope="col">Reject reason</th>
              <th scope="col">Rejected by</th>
              <th scope="col">Date</th>
            </tr>
          </thead>
          <tbody>
            {rows.map((row) => (
              <tr key={row.suggestionId}>
                <td>
                  <span className={styles['code-cell']}>{row.codeValue}</span>
                  <span className={styles['code-type-badge']}>{row.codeType}</span>
                </td>
                <td className={styles['description-cell']}>{row.codeDescription}</td>
                <td>
                  <ConfidenceBar score={row.confidenceScore} trackWidth="72px" />
                </td>
                <td className={styles['reject-reason']}>
                  {row.rejectReason ?? <span className={styles['no-reason-text']}>No reason given</span>}
                </td>
                <td className={styles['reviewer-cell']}>{row.rejectedBy ?? '—'}</td>
                <td className={styles['date-cell']}>{formatDateTime(row.rejectedAt)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <p className={styles['footer-note']}>
        High rejection-rate codes are candidates for AI model retraining or confidence threshold
        adjustment.
      </p>
    </section>
  )
}
