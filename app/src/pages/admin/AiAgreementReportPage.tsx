import { useCallback, useEffect, useState } from 'react'
import { useAuthSession } from '../../context/AuthSessionContext'
import { useMinimumSkeletonDisplay } from '../../hooks/useMinimumSkeletonDisplay'
import { getAgreementRateDashboard } from '../../services/clinicalCodeSuggestionApi'
import type { AgreementRateDashboardResponse } from '../../types/clinicalCodeSuggestion'
import AgreementRateMetricCard from '../../components/admin/AgreementRateMetricCard'
import RejectedCodeReviewTable from '../../components/admin/RejectedCodeReviewTable'
import ConfidenceBar from '../../components/common/ConfidenceBar'
import '../../styles/accessibility.css'
import styles from './AiAgreementReportPage.module.css'

/**
 * SCR-023 â€” AI Code Suggestion Agreement Rate Report (Admin only).
 *
 * Layout:
 *   1. Overall agreement metric card with threshold severity (AC-4, UXR-205)
 *   2. Summary metric cards: total reviewed, sessions complete
 *   3. Per-provider agreement rate table with confidence bars (AC-3)
 *   4. Recently rejected codes table (AC-3)
 *
 * States: loading (skeleton) Â· data Â· no-data Â· error
 */
export default function AiAgreementReportPage() {
  const { session } = useAuthSession()

  const [data, setData] = useState<AgreementRateDashboardResponse | null>(null)
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const showLoadingSkeleton = useMinimumSkeletonDisplay(isLoading)

  const fetchDashboard = useCallback(async () => {
    if (!session?.accessToken) {
      setError('You must be signed in as an Admin to view this report.')
      setIsLoading(false)
      return
    }

    setIsLoading(true)
    setError(null)

    const result = await getAgreementRateDashboard(session.accessToken)

    if (!result.ok) {
      setError(result.error.message || 'Unable to load agreement rate report.')
    } else {
      setData(result.data)
    }

    setIsLoading(false)
  }, [session?.accessToken])

  useEffect(() => {
    void fetchDashboard()
  }, [fetchDashboard])

  const formatComputedAt = (iso: string): string => {
    try {
      return new Date(iso).toLocaleString(undefined, {
        dateStyle: 'medium',
        timeStyle: 'short',
      })
    } catch {
      return iso
    }
  }

  // â”€â”€ Loading skeleton â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
  if (showLoadingSkeleton) {
    return (
      <div className={styles['page']}>
        <div className={styles['page-header']}>
          <div>
            <h1 className={styles['page-title']}>AI Code Suggestion Report</h1>
            <p className={styles['page-subtitle']}>Loading agreement rate dataâ€¦</p>
          </div>
        </div>
        <div className={styles['metric-grid']} aria-busy="true" aria-label="Loading dashboard">
          <div className={styles['skeleton-card']} />
          <div className={styles['skeleton-card']} />
          <div className={styles['skeleton-card']} />
        </div>
        <div className={styles['skeleton-table']} />
        <div className={styles['skeleton-table']} />
      </div>
    )
  }

  // â”€â”€ Error state â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
  if (error) {
    return (
      <div className={styles['page']}>
        <h1 className={styles['page-title']}>AI Code Suggestion Report</h1>
        <div className={styles['error-banner']} role="alert">
          {error}
        </div>
      </div>
    )
  }

  // â”€â”€ No-data state â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
  if (!data || data.totalSessionCount === 0) {
    return (
      <div className={styles['page']}>
        <div className={styles['page-header']}>
          <div>
            <h1 className={styles['page-title']}>AI Code Suggestion Report</h1>
            <p className={styles['page-subtitle']}>
              Providerâ€“AI agreement rates, code accuracy trends, and suggestion volumes.
            </p>
          </div>
        </div>
        <div className={styles['no-sessions']}>
          <span className={styles['no-sessions-icon']} aria-hidden="true">ðŸ“Š</span>
          <p className={styles['no-sessions-title']}>No session data yet</p>
          <p className={styles['no-sessions-text']}>
            Agreement rate metrics will appear here once providers review AI-generated code
            suggestions. Check back after the first coding sessions are completed.
          </p>
        </div>
      </div>
    )
  }

  // â”€â”€ Data state â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
  const completedSessions = data.sessions.filter((s) => s.isComplete).length
  const totalReviewed =
    data.actionBreakdown.acceptedCount +
    data.actionBreakdown.rejectedCount +
    data.actionBreakdown.substitutedCount

  return (
    <div className={styles['page']}>
      {/* Page header */}
      <div className={styles['page-header']}>
        <div>
          <h1 className={styles['page-title']}>AI Code Suggestion Report</h1>
          <p className={styles['page-subtitle']}>
            Providerâ€“AI agreement rates, code accuracy trends, and suggestion volumes.
          </p>
        </div>
      </div>

      {/* Metric cards row */}
      <div className={styles['metric-grid']}>
        {/* Card 1: Overall agreement rate with threshold */}
        <AgreementRateMetricCard
          overallAgreementRatePercent={data.overallAgreementRatePercent}
          thresholdStatus={data.thresholdStatus}
          thresholdLabel={data.thresholdLabel}
          actionBreakdown={data.actionBreakdown}
        />

        {/* Card 2: Total reviewed */}
        <div className={styles['section-card']} role="region" aria-label="Suggestions reviewed">
          <div
            style={{
              fontSize: '0.6875rem',
              fontWeight: 700,
              textTransform: 'uppercase',
              letterSpacing: '0.04em',
              color: 'var(--color-neutral-500)',
            }}
          >
            Suggestions Reviewed
          </div>
          <div
            style={{
              fontSize: '2.5rem',
              fontWeight: 800,
              color: 'var(--color-neutral-800)',
              lineHeight: 1,
              margin: '0.5rem 0',
            }}
          >
            {totalReviewed.toLocaleString()}
          </div>
          <p style={{ fontSize: '0.8125rem', color: 'var(--color-neutral-500)', margin: 0 }}>
            Total ICD-10 + CPT suggestions reviewed by providers
          </p>
        </div>

        {/* Card 3: Sessions complete */}
        <div className={styles['section-card']} role="region" aria-label="Coding sessions">
          <div
            style={{
              fontSize: '0.6875rem',
              fontWeight: 700,
              textTransform: 'uppercase',
              letterSpacing: '0.04em',
              color: 'var(--color-neutral-500)',
            }}
          >
            Sessions Complete
          </div>
          <div
            style={{
              fontSize: '2.5rem',
              fontWeight: 800,
              color: 'var(--color-neutral-800)',
              lineHeight: 1,
              margin: '0.5rem 0',
            }}
          >
            {completedSessions.toLocaleString()}
            <span style={{ fontSize: '1rem', color: 'var(--color-neutral-500)', fontWeight: 400 }}>
              {' '}
              / {data.totalSessionCount.toLocaleString()}
            </span>
          </div>
          <p style={{ fontSize: '0.8125rem', color: 'var(--color-neutral-500)', margin: 0 }}>
            Sessions with all suggestions reviewed (in-progress excluded from rate)
          </p>
        </div>
      </div>

      {/* Per-provider table */}
      {data.byProvider.length > 0 && (
        <section className={styles['section-card']}>
          <h2 className={styles['section-title']}>Agreement rate by provider</h2>
          <div className={styles['table-wrap']}>
            <table
              className={styles['table']}
              aria-label="Agreement rate by provider"
            >
              <thead>
                <tr>
                  <th scope="col">Provider ID</th>
                  <th scope="col">Reviewed</th>
                  <th scope="col">Accepted</th>
                  <th scope="col">Rejected</th>
                  <th scope="col">Substituted</th>
                  <th scope="col">Agreement rate</th>
                </tr>
              </thead>
              <tbody>
                {data.byProvider.map((provider) => (
                  <tr key={provider.staffUserId}>
                    <td style={{ fontWeight: 600 }}>{provider.staffUserId}</td>
                    <td>{provider.totalReviewed.toLocaleString()}</td>
                    <td className={styles['count-accepted']}>
                      {provider.acceptedCount.toLocaleString()}
                    </td>
                    <td className={styles['count-rejected']}>
                      {provider.rejectedCount.toLocaleString()}
                    </td>
                    <td className={styles['count-substituted']}>
                      {provider.substitutedCount.toLocaleString()}
                    </td>
                    <td>
                      {provider.agreementRatePercent !== null ? (
                        <ConfidenceBar
                          score={provider.agreementRatePercent / 100}
                          trackWidth="80px"
                        />
                      ) : (
                        <span style={{ color: 'var(--color-neutral-400)', fontSize: '0.8125rem' }}>â€”</span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      )}

      {/* Recently rejected codes */}
      <RejectedCodeReviewTable rows={data.recentlyRejected} />

      {/* Computed-at timestamp */}
      <p className={styles['computed-at']}>
        Report computed: {formatComputedAt(data.computedAtUtc)}
      </p>
    </div>
  )
}

