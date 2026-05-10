import { useCallback, useEffect, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import AuditLogFilterBar from './components/AuditLogFilterBar'
import AuditLogTable from './components/AuditLogTable'
import { useAuthSession } from '../../../context/AuthSessionContext'
import { getAdminAuditLogs } from '../api/auditLogApi'
import type { AuditLogEntry, AuditLogFilters } from '../../../types/adminAuditLog'
import '../../../styles/accessibility.css'
import './audit-log.css'

const DEFAULT_PAGE_SIZE = 20

function readFiltersFromSearchParams(searchParams: URLSearchParams): AuditLogFilters {
  return {
    fromDate: searchParams.get('fromDate') ?? '',
    toDate: searchParams.get('toDate') ?? '',
    actorRole: (searchParams.get('actorRole') as AuditLogFilters['actorRole']) ?? 'All',
    action: (searchParams.get('action') as AuditLogFilters['action']) ?? 'All',
    entityIdQuery: searchParams.get('entityIdQuery') ?? '',
  }
}

function readPageFromSearchParams(searchParams: URLSearchParams): number {
  const raw = Number(searchParams.get('page') ?? '1')
  return Number.isFinite(raw) && raw > 0 ? Math.floor(raw) : 1
}

function writeSearchParams(filters: AuditLogFilters, page: number): URLSearchParams {
  const params = new URLSearchParams()

  if (filters.fromDate) {
    params.set('fromDate', filters.fromDate)
  }
  if (filters.toDate) {
    params.set('toDate', filters.toDate)
  }
  if (filters.actorRole !== 'All') {
    params.set('actorRole', filters.actorRole)
  }
  if (filters.action !== 'All') {
    params.set('action', filters.action)
  }
  if (filters.entityIdQuery.trim()) {
    params.set('entityIdQuery', filters.entityIdQuery.trim())
  }

  params.set('page', String(page))
  return params
}

export default function AuditLogPage() {
  const { session } = useAuthSession()
  const [searchParams, setSearchParams] = useSearchParams()

  const [draftFilters, setDraftFilters] = useState<AuditLogFilters>(() =>
    readFiltersFromSearchParams(searchParams),
  )
  const [appliedFilters, setAppliedFilters] = useState<AuditLogFilters>(() =>
    readFiltersFromSearchParams(searchParams),
  )

  const [page, setPage] = useState<number>(() => readPageFromSearchParams(searchParams))

  const [entries, setEntries] = useState<AuditLogEntry[]>([])
  const [totalCount, setTotalCount] = useState(0)
  const [isLoading, setIsLoading] = useState(true)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)

  const hasActiveFilters = useMemo(() => {
    return (
      Boolean(appliedFilters.fromDate) ||
      Boolean(appliedFilters.toDate) ||
      appliedFilters.actorRole !== 'All' ||
      appliedFilters.action !== 'All' ||
      Boolean(appliedFilters.entityIdQuery.trim())
    )
  }, [appliedFilters])

  const syncUrlState = useCallback(
    (nextFilters: AuditLogFilters, nextPage: number) => {
      setSearchParams(writeSearchParams(nextFilters, nextPage), { replace: true })
    },
    [setSearchParams],
  )

  const loadAuditLogs = useCallback(async () => {
    if (!session?.accessToken) {
      setIsLoading(false)
      setErrorMessage('You must be signed in as an Admin to view the audit log.')
      return
    }

    setIsLoading(true)
    setErrorMessage(null)

    const result = await getAdminAuditLogs(session.accessToken, appliedFilters, page, DEFAULT_PAGE_SIZE)
    if (!result.ok) {
      setEntries([])
      setTotalCount(0)
      setErrorMessage(result.error.message)
      setIsLoading(false)
      return
    }

    setEntries(result.data.items)
    setTotalCount(result.data.totalCount)
    setIsLoading(false)
  }, [appliedFilters, page, session?.accessToken])

  useEffect(() => {
    document.title = 'Audit Log | Admin'
  }, [])

  useEffect(() => {
    void loadAuditLogs()
  }, [loadAuditLogs])

  useEffect(() => {
    const nextFilters = readFiltersFromSearchParams(searchParams)
    const nextPage = readPageFromSearchParams(searchParams)
    setDraftFilters(nextFilters)
    setAppliedFilters(nextFilters)
    setPage(nextPage)
  }, [searchParams])

  const handleApply = () => {
    const nextPage = 1
    setAppliedFilters(draftFilters)
    setPage(nextPage)
    syncUrlState(draftFilters, nextPage)
  }

  const handleReset = () => {
    const cleared: AuditLogFilters = {
      fromDate: '',
      toDate: '',
      actorRole: 'All',
      action: 'All',
      entityIdQuery: '',
    }

    setDraftFilters(cleared)
    setAppliedFilters(cleared)
    setPage(1)
    syncUrlState(cleared, 1)
  }

  const handlePageChange = (nextPage: number) => {
    if (nextPage < 1) {
      return
    }

    setPage(nextPage)
    syncUrlState(appliedFilters, nextPage)
  }

  return (
    <section className="audit-page" aria-labelledby="audit-page-title">
      <header className="audit-page-header">
        <div>
          <h1 id="audit-page-title">Audit Log</h1>
          <p>Read-only compliance trail for PHI access and operational actions (UTC timestamps).</p>
        </div>
      </header>

      <AuditLogFilterBar
        value={draftFilters}
        isSubmitting={isLoading}
        onChange={setDraftFilters}
        onApply={handleApply}
        onReset={handleReset}
      />

      <AuditLogTable
        items={entries}
        page={page}
        pageSize={DEFAULT_PAGE_SIZE}
        totalCount={totalCount}
        isLoading={isLoading}
        errorMessage={errorMessage}
        hasActiveFilters={hasActiveFilters}
        onPageChange={handlePageChange}
      />
    </section>
  )
}
