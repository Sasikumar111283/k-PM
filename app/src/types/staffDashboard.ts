/**
 * Staff Dashboard types for appointment management with risk indicators and refresh contracts
 * Consumes backend AppointmentDetailResponse with embedded risk data and slot refresh markers
 */

/**
 * Risk level enumeration matching backend scoring pipeline
 */
export enum RiskLevel {
  High = 'High',
  Medium = 'Medium',
  Low = 'Low',
  Pending = 'Pending', // Null risk value (unscored)
}

/**
 * Risk badge detail from backend AppointmentRiskDetailResponse
 * Includes color tone, icon, and label for accessible rendering (UXR-205, UXR-402)
 */
export interface RiskDetail {
  level: RiskLevel | null
  label: string
  icon: string
  tone: 'danger' | 'warning' | 'success' | 'neutral'
}

/**
 * Staff appointment item with embedded risk data
 * Consumed by SCR-013 staff dashboard appointment rows
 */
export interface StaffAppointmentItem {
  appointmentId: string
  patientId: string
  patientName: string
  patientReference?: string
  appointmentType: string
  providerName?: string
  slotStartDateTimeUtc: string
  slotEndDateTimeUtc: string
  status: string
  intakeStatus?: string
  risk?: RiskDetail | null // Null = Pending state
  isNewPatient?: boolean
  noShowRiskScore?: number | null
}

/**
 * Slot refresh contract from backend SlotSearchResponse.Meta
 * Used by auto-refresh polling to detect stale data and refresh within 30s (UXR-502)
 */
export interface SlotRefreshContract {
  refreshMarker: string | null // ISO timestamp of latest invalidation marker
  lastInvalidatedAtUtc: Date | null // DateTime of last cache invalidation
}

/**
 * Staff dashboard API response payload
 * Combines appointment list with refresh contract for coordinated polling
 */
export interface StaffDashboardResponse {
  appointments: StaffAppointmentItem[]
  metadata: {
    totalCount: number
    filteredCount: number
    refreshContract: SlotRefreshContract
  }
}

/**
 * Staff dashboard API error payload
 */
export interface StaffDashboardApiError {
  status: number
  code: string | null
  message: string
  errors?: Record<string, string[]>
}

/**
 * Typed API result union for staff dashboard fetch
 */
export type StaffDashboardApiResult =
  | {
      ok: true
      data: StaffDashboardResponse
    }
  | {
      ok: false
      error: StaffDashboardApiError
    }

/**
 * Auto-refresh state tracking
 * Used by useAutoRefresh hook to manage polling lifecycle
 */
export interface AutoRefreshState {
  isRefreshing: boolean
  lastRefreshMarker: string | null
  error: StaffDashboardApiError | null
  refreshedAt: Date | null
}
