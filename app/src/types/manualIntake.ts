export interface ManualIntakeFormData {
  medicalHistory: string
  medications: string
  allergies: string
  symptoms: string
  vitals: string
}

export interface ManualIntakeValidationError {
  code: string
  message: string
  field: string
}

export interface ManualIntakeLoadData {
  intakeId: string
  medicalHistory: string | null
  medications: string | null
  allergies: string | null
  symptoms: string | null
  vitals: string | null
  lastEditedAt: string
  submittedAt: string
  isConfirmedByPatient: boolean
}

export interface ManualIntakeAvailability {
  isAiAvailable: boolean
  activeMode: 'conversational' | 'manual'
  message: string | null
  fallbackCta: string
}

export interface ManualIntakeLoadResponse {
  data: ManualIntakeLoadData | null
  availability: ManualIntakeAvailability
}

export interface ManualIntakeSubmitResponse {
  intakeId: string
  source: 'Manual' | string
  isConfirmedByPatient: boolean
  submittedAt: string
  lastEditedAt: string
  isEditMode: boolean
}

export interface ManualIntakeApiError {
  status: number
  code: string | null
  message: string
  validationErrors?: ManualIntakeValidationError[]
}

export type ManualIntakeApiResult<T> =
  | { ok: true; data: T }
  | { ok: false; error: ManualIntakeApiError }

export const EMPTY_MANUAL_INTAKE_FORM: ManualIntakeFormData = {
  medicalHistory: '',
  medications: '',
  allergies: '',
  symptoms: '',
  vitals: '',
}
