export type AppointmentTypeCode = 0 | 1

export interface SlotSearchFilters {
  fromDate: string
  toDate: string
  appointmentType: AppointmentTypeCode
}

export interface SlotSearchRequest {
  fromDate: string
  toDate: string
  appointmentType: AppointmentTypeCode
}

export interface SlotSearchItem {
  slotId: string
  startDateTimeUtc: string
  endDateTimeUtc: string
  appointmentType: AppointmentTypeCode
}

export interface SlotSearchMeta {
  totalSlots: number
  isEmpty: boolean
  showWaitlistCta: boolean
  isFromCache: boolean
  generatedAtUtc: string
  message: string
}

export interface SlotSearchResponse {
  fromDate: string
  toDate: string
  appointmentType: AppointmentTypeCode
  slots: SlotSearchItem[]
  meta: SlotSearchMeta
}

export interface SlotSearchApiError {
  status: number
  code: string | null
  message: string
  errors?: Record<string, string[]>
}

export type SlotSearchApiResult =
  | {
      ok: true
      data: SlotSearchResponse
    }
  | {
      ok: false
      error: SlotSearchApiError
    }
