export interface SwapNotificationItem {
  notificationId: string
  appointmentId: string
  message: string
  newSlotStartDateTimeUtc: string
  newSlotEndDateTimeUtc: string
  previousSlotStartDateTimeUtc: string | null
  originalSlotReleased: boolean
  createdAtUtc: string
  readAtUtc: string | null
}

export interface SwapNotificationApiError {
  status: number
  code: string | null
  message: string
}

export type SwapNotificationFeedResult =
  | {
      ok: true
      data: {
        notifications: SwapNotificationItem[]
        polledAtUtc: string
      }
    }
  | {
      ok: false
      error: SwapNotificationApiError
    }

export function getSwapNotificationSummary(notification: SwapNotificationItem): string {
  const start = new Date(notification.newSlotStartDateTimeUtc).toLocaleString([], {
    dateStyle: 'medium',
    timeStyle: 'short',
  })

  return `Your appointment was upgraded to ${start}.`
}
