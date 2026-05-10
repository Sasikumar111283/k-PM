import type {
  AuditLogApiResult,
  AuditLogFilters,
  AuditLogPageResult,
} from '../../../types/adminAuditLog'

interface ErrorPayload {
  code?: string
  message?: string
  error?: string
}

interface RawAuditLogItem {
  auditId?: string
  actorUserId?: string
  actorRole?: string
  action?: string
  entityType?: string
  entityId?: string
  timestamp?: string
  sourceIPAddress?: string
  sourceIpAddress?: string
  additionalContext?: string | null
}

interface RawAuditLogPage {
  items?: RawAuditLogItem[]
  totalCount?: number
  page?: number
  pageSize?: number
}

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')

function getApiUrl(path: string): string {
  return apiBaseUrl ? `${apiBaseUrl}${path}` : path
}

function toIsoBoundaryStart(date: string): string | null {
  if (!date) {
    return null
  }

  return `${date}T00:00:00.000Z`
}

function toIsoBoundaryEnd(date: string): string | null {
  if (!date) {
    return null
  }

  return `${date}T23:59:59.999Z`
}

function buildQueryString(filters: AuditLogFilters, page: number, pageSize: number): string {
  const params = new URLSearchParams()

  const fromUtc = toIsoBoundaryStart(filters.fromDate)
  const toUtc = toIsoBoundaryEnd(filters.toDate)

  if (fromUtc) {
    params.set('fromUtc', fromUtc)
  }

  if (toUtc) {
    params.set('toUtc', toUtc)
  }

  if (filters.actorRole !== 'All') {
    params.set('actorRole', filters.actorRole)
  }

  if (filters.action !== 'All') {
    params.set('action', filters.action)
  }

  const entityIdQuery = filters.entityIdQuery.trim()
  if (entityIdQuery) {
    params.set('entityId', entityIdQuery)
  }

  params.set('page', String(page))
  params.set('pageSize', String(pageSize))

  return params.toString()
}

function mapPageResponse(raw: RawAuditLogPage | RawAuditLogItem[]): AuditLogPageResult {
  if (Array.isArray(raw)) {
    return {
      items: raw.map((item) => ({
        auditId: item.auditId ?? '',
        actorUserId: item.actorUserId ?? '',
        actorRole: item.actorRole ?? '',
        action: item.action ?? '',
        entityType: item.entityType ?? '',
        entityId: item.entityId ?? '',
        timestamp: item.timestamp ?? '',
        sourceIpAddress: item.sourceIPAddress ?? item.sourceIpAddress ?? 'unknown',
        additionalContext: item.additionalContext ?? null,
      })),
      totalCount: raw.length,
      page: 1,
      pageSize: Math.max(raw.length, 1),
    }
  }

  return {
    items: (raw.items ?? []).map((item) => ({
      auditId: item.auditId ?? '',
      actorUserId: item.actorUserId ?? '',
      actorRole: item.actorRole ?? '',
      action: item.action ?? '',
      entityType: item.entityType ?? '',
      entityId: item.entityId ?? '',
      timestamp: item.timestamp ?? '',
      sourceIpAddress: item.sourceIPAddress ?? item.sourceIpAddress ?? 'unknown',
      additionalContext: item.additionalContext ?? null,
    })),
    totalCount: raw.totalCount ?? raw.items?.length ?? 0,
    page: raw.page ?? 1,
    pageSize: raw.pageSize ?? 20,
  }
}

export async function getAdminAuditLogs(
  accessToken: string,
  filters: AuditLogFilters,
  page: number,
  pageSize: number,
): Promise<AuditLogApiResult> {
  try {
    const query = buildQueryString(filters, page, pageSize)
    const response = await fetch(getApiUrl(`/api/v1/admin/audit-logs?${query}`), {
      method: 'GET',
      headers: {
        Authorization: `Bearer ${accessToken}`,
      },
    })

    const text = await response.text()
    const payload = text ? (JSON.parse(text) as RawAuditLogPage & ErrorPayload) : null

    if (!response.ok) {
      return {
        ok: false,
        error: {
          status: response.status,
          code: payload?.code ?? null,
          message: payload?.message ?? payload?.error ?? 'Unable to load audit log entries.',
        },
      }
    }

    return {
      ok: true,
      data: mapPageResponse(payload ?? { items: [], totalCount: 0, page, pageSize }),
    }
  } catch {
    return {
      ok: false,
      error: {
        status: 0,
        code: 'NETWORK_ERROR',
        message: 'Network error while loading audit log entries.',
      },
    }
  }
}
