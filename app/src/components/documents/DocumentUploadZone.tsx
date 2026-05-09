import { useRef, useState } from 'react'

interface DocumentUploadZoneProps {
  isDisabled: boolean
  onFilesSelected: (files: File[]) => void
}

export default function DocumentUploadZone({ isDisabled, onFilesSelected }: DocumentUploadZoneProps) {
  const [isDragActive, setIsDragActive] = useState(false)
  const fileInputRef = useRef<HTMLInputElement | null>(null)

  function emitSelected(files: FileList | null): void {
    if (!files || files.length === 0) {
      return
    }

    onFilesSelected(Array.from(files))
    if (fileInputRef.current) {
      fileInputRef.current.value = ''
    }
  }

  return (
    <section aria-labelledby="document-upload-zone-title" className="document-upload-zone-shell">
      <h2 id="document-upload-zone-title" className="document-upload-zone-heading">
        Upload clinical documents
      </h2>

      <div
        className={`document-upload-zone ${isDragActive ? 'document-upload-zone-active' : ''}`}
        onDragOver={(event) => {
          event.preventDefault()
          if (isDisabled) {
            return
          }
          setIsDragActive(true)
        }}
        onDragLeave={(event) => {
          event.preventDefault()
          setIsDragActive(false)
        }}
        onDrop={(event) => {
          event.preventDefault()
          setIsDragActive(false)
          if (isDisabled) {
            return
          }

          emitSelected(event.dataTransfer?.files ?? null)
        }}
      >
        <p className="document-upload-zone-title">Drag and drop PDF files</p>
        <p className="document-upload-zone-subtitle">or browse from your device</p>

        <button
          type="button"
          className="slot-button-primary"
          onClick={() => {
            if (isDisabled) {
              return
            }
            fileInputRef.current?.click()
          }}
          disabled={isDisabled}
        >
          Browse files
        </button>

        <input
          ref={fileInputRef}
          type="file"
          accept="application/pdf,.pdf"
          multiple
          className="document-upload-input"
          onChange={(event) => {
            emitSelected(event.currentTarget.files)
          }}
          disabled={isDisabled}
          aria-label="Select PDF files"
        />

        <p className="document-upload-zone-hint">PDF only, up to 20 MB per file, maximum 10 files per batch.</p>
      </div>
    </section>
  )
}
