/**
 * Edit mode request/response contracts for submitted intake editing.
 * Mirrors backend IntakeEditDto contracts from task_001.
 */

/**
 * Response from loading an existing submitted intake record in edit mode.
 * If HasExistingRecord=false, UI shows "Start Intake" instead of edit form.
 */
export interface IntakeEditLoadResponse {
  intakeId?: string
  hasExistingRecord: boolean
  vitals?: string | null
  medicalHistory?: string | null
  medications?: string | null
  allergies?: string | null
  symptoms?: string | null
  submittedAt?: string
  lastEditedAt?: string
  source?: string
}

/**
 * Request to update submitted intake with new field values.
 * All fields are optional; omitted fields are not updated.
 */
export interface IntakeEditRequest {
  vitals?: string | null
  medicalHistory?: string | null
  medications?: string | null
  allergies?: string | null
}

/**
 * Response from successful intake edit save.
 * Confirms update was persisted and returns updated timestamps.
 */
export interface IntakeEditResponse {
  intakeId: string
  lastEditedAt: string
  message: string
}

/**
 * Inline field-level validation error from edit save failure.
 */
export interface IntakeEditValidationError {
  field: string
  message: string
}

/**
 * Error response for intake edit failures.
 * Can include field-level validation errors for inline display.
 */
export interface IntakeEditErrorResponse {
  code: string
  message: string
  validationErrors?: IntakeEditValidationError[]
}

/**
 * State indicating whether edit mode is available or if "Start Intake" should be shown.
 */
export interface IntakeEditState {
  isEditable: boolean
  intakeId?: string
  lastEditedAt?: string
}
