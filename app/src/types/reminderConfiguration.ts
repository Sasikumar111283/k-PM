export type ReminderChannel = 'SMS' | 'Email' | 'Both'

export interface ReminderTokenDefinition {
  token: string
  description: string
  supportedChannels: Array<number | ReminderChannel>
}

export interface ReminderConfigurationItem {
  configId: string
  appointmentType: number | string
  reminderIntervalHours: number
  channel: number | ReminderChannel
  messageTemplate: string
  isActive: boolean
}

export interface ReminderConfigurationFallback {
  reminderIntervalHours: number
  channel: number | ReminderChannel
  source: string
}

export interface ReminderConfigurationGroup {
  appointmentType: number | string
  usingSystemFallback: boolean
  configurations: ReminderConfigurationItem[]
  effectiveFallbacks: ReminderConfigurationFallback[]
}

export interface ReminderConfigurationMutationResponse {
  code: string
  message: string
  configuration: ReminderConfigurationItem | null
  usingSystemFallback: boolean
}

export interface ReminderConfigurationDeleteResponse {
  code: string
  message: string
  appointmentType: number | string
  usingSystemFallback: boolean
}

export interface ReminderConfigurationApiError {
  status: number
  code: string | null
  message: string
  errors?: Record<string, string[]>
}

export type ReminderConfigurationApiResult<T> =
  | {
      ok: true
      data: T
    }
  | {
      ok: false
      error: ReminderConfigurationApiError
    }

export interface ReminderConfigurationCreateRequest {
  appointmentType: number
  reminderIntervalHours: number
  channel: number
  messageTemplate: string
  isActive: boolean
}

export interface ReminderConfigurationUpdateRequest {
  reminderIntervalHours: number
  channel: number
  messageTemplate: string
  isActive: boolean
}

export type AppointmentTypeLabel = 'InPerson' | 'Telehealth'

export const appointmentTypeOptions: Array<{ value: number; label: AppointmentTypeLabel }> = [
  { value: 0, label: 'InPerson' },
  { value: 1, label: 'Telehealth' },
]

export const reminderChannelOptions: Array<{ value: number; label: Exclude<ReminderChannel, 'Both'> }> = [
  { value: 0, label: 'SMS' },
  { value: 1, label: 'Email' },
]

export function toAppointmentTypeLabel(value: number | string): AppointmentTypeLabel {
  if (typeof value === 'string') {
    return value === 'Telehealth' ? 'Telehealth' : 'InPerson'
  }

  return value === 1 ? 'Telehealth' : 'InPerson'
}

export function toReminderChannelLabel(value: number | string): ReminderChannel {
  if (typeof value === 'string') {
    return value === 'SMS' || value === 'Both' ? value : 'Email'
  }

  if (value === 0) {
    return 'SMS'
  }

  if (value === 2) {
    return 'Both'
  }

  return 'Email'
}
