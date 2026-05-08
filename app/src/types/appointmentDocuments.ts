export interface AppointmentConfirmationPdfFile {
  blob: Blob
  fileName: string
  contentType: string
}

export interface AppointmentDocumentsApiError {
  status: number
  code: string | null
  message: string
}

export type AppointmentConfirmationPdfDownloadResult =
  | {
      ok: true
      data: AppointmentConfirmationPdfFile
    }
  | {
      ok: false
      error: AppointmentDocumentsApiError
    }
