import type { AppointmentTypeCode } from './slotSearch'

export interface WaitlistEnrollRequest {
  fromDate: string
  toDate: string
  appointmentType: AppointmentTypeCode
}

export interface WaitlistEntry {
  waitlistEntryId: string
  fromDate: string
  toDate: string
  appointmentType: string
  status: string
  position: number
  createdAtUtc: string
  lastNotificationAttemptAtUtc: string | null
  lastNotificationSlotId: string | null
  notificationAttemptCount: number
}

export interface WaitlistRemovalResponse {
  success: boolean
  code: string
  message: string
  waitlistEntryId: string
}

export interface WaitlistApiError {
  status: number
  code: string | null
  message: string
  errors?: Record<string, string[]>
}

export type WaitlistEnrollApiResult =
  | {
      ok: true
      data: WaitlistEntry
    }
  | {
      ok: false
      error: WaitlistApiError
    }

export type WaitlistListApiResult =
  | {
      ok: true
      data: WaitlistEntry[]
    }
  | {
      ok: false
      error: WaitlistApiError
    }

export type WaitlistRemoveApiResult =
  | {
      ok: true
      data: WaitlistRemovalResponse
    }
  | {
      ok: false
      error: WaitlistApiError
    }

export function appointmentTypeLabel(value: AppointmentTypeCode | string): string {
  if (value === 1 || value === 'Telehealth') {
    return 'Telehealth'
  }

  return 'In-person'
}

export function isWaitlistFulfilled(entry: WaitlistEntry): boolean {
  return Boolean(entry.lastNotificationAttemptAtUtc && entry.lastNotificationSlotId)
}