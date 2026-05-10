export type QueueMoveDirection = 'up' | 'down'

export interface SameDayQueueItem {
  queueEntryId: string
  appointmentId: string
  patientId: string
  patientName: string
  appointmentType: string
  status: string
  arrivedAtUtc: string | null
  lateArrivalNote: string | null
  queuePosition: number
  createdAtUtc: string
}

export interface QueueReorderResponse {
  success: boolean
  code: string
  message: string
  queueEntryId: string
  previousPosition: number
  currentPosition: number
  noOp: boolean
}

export interface QueueRemovalResponse {
  success: boolean
  code: string
  message: string
  queueEntryId: string
  removedPosition: number
  noOp: boolean
}

export interface StaffQueueApiError {
  status: number
  code: string | null
  message: string
  errors?: Record<string, string[]>
}

export type StaffQueueApiResult<T> =
  | { ok: true; data: T }
  | { ok: false; error: StaffQueueApiError }
