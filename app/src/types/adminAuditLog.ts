export type AuditActorRoleFilter = 'All' | 'Admin' | 'Staff' | 'Patient'

export type AuditActionFilter =
  | 'All'
  | 'View'
  | 'Create'
  | 'Update'
  | 'Delete'
  | 'Login'
  | 'Logout'
  | 'Swap'
  | 'CheckIn'
  | 'Deactivate'

export interface AuditLogFilters {
  fromDate: string
  toDate: string
  actorRole: AuditActorRoleFilter
  action: AuditActionFilter
  entityIdQuery: string
}

export interface AuditLogEntry {
  auditId: string
  actorUserId: string
  actorRole: string
  action: string
  entityType: string
  entityId: string
  timestamp: string
  sourceIpAddress: string
  additionalContext?: string | null
}

export interface AuditLogPageResult {
  items: AuditLogEntry[]
  totalCount: number
  page: number
  pageSize: number
}

export interface AdminAuditApiError {
  status: number
  code: string | null
  message: string
}

export type AuditLogApiResult =
  | {
      ok: true
      data: AuditLogPageResult
    }
  | {
      ok: false
      error: AdminAuditApiError
    }
