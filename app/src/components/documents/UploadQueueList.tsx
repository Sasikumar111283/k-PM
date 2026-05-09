import type { UploadItem } from '../../types/clinicalDocumentUpload'

interface UploadQueueListProps {
  items: UploadItem[]
  onRetry: (itemId: string) => void
}

function formatBytes(value: number): string {
  if (value < 1024 * 1024) {
    return `${Math.max(1, Math.round(value / 1024))} KB`
  }

  return `${(value / (1024 * 1024)).toFixed(1)} MB`
}

export default function UploadQueueList({ items, onRetry }: UploadQueueListProps) {
  if (items.length === 0) {
    return null
  }

  return (
    <section className="upload-queue-section" aria-labelledby="upload-queue-title">
      <h2 id="upload-queue-title">Upload queue</h2>

      <ul className="upload-queue-list" role="list">
        {items.map((item) => {
          const isUploading = item.status === 'uploading'
          const isQueued = item.status === 'queued'
          const isFailed = item.status === 'failed' || item.status === 'invalid'

          return (
            <li key={item.id} className="upload-queue-item">
              <div className="upload-queue-item-header">
                <div>
                  <p className="upload-queue-name">{item.fileName}</p>
                  <p className="upload-queue-size">{formatBytes(item.fileSizeBytes)}</p>
                </div>

                <div className="upload-queue-status-group">
                  {isUploading && <span className="upload-queue-status">{item.progressPercent}%</span>}
                  {isQueued && <span className="upload-queue-status upload-queue-status-success">Queued</span>}
                  {isFailed && <span className="upload-queue-status upload-queue-status-error">Needs attention</span>}
                </div>
              </div>

              <div
                className="upload-queue-progress"
                role="progressbar"
                aria-valuemin={0}
                aria-valuemax={100}
                aria-valuenow={item.progressPercent}
                aria-label={`${item.fileName} upload progress`}
              >
                <div className="upload-queue-progress-fill" style={{ width: `${item.progressPercent}%` }} />
              </div>

              {item.message && <p className="upload-queue-message">{item.message}</p>}

              {item.canRetry && (
                <button
                  type="button"
                  className="slot-button-secondary upload-queue-retry"
                  onClick={() => {
                    onRetry(item.id)
                  }}
                >
                  Retry file
                </button>
              )}
            </li>
          )
        })}
      </ul>
    </section>
  )
}
