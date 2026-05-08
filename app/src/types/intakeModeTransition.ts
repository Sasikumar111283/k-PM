export interface IntakeTransitionNote {
  code: string
  field: string
  message: string
  sourceMode: string
}

export interface IntakeModeSnapshot {
  appointmentId: string
  activeMode: 'conversational' | 'manual' | string
  lastUpdatedAtUtc: string
  medicalHistory: string | null
  medications: string | null
  allergies: string | null
  symptoms: string | null
  vitals: string | null
  historyItems: string[]
  medicationItems: string[]
  allergyItems: string[]
  symptomItems: string[]
  notes: IntakeTransitionNote[]
}

export interface ManualToAiCarryoverRequest {
  medicalHistory: string | null
  medications: string | null
  allergies: string | null
  symptoms: string | null
  vitals: string | null
}

export interface IntakeModeTransitionApiError {
  status: number
  code: string | null
  message: string
}

export type IntakeModeTransitionApiResult<T> =
  | { ok: true; data: T }
  | { ok: false; error: IntakeModeTransitionApiError }
