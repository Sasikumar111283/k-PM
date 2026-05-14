import { useCallback } from 'react'

interface DownloadFileInput {
  blob: Blob
  fileName: string
}

export function useFileDownload() {
  return useCallback(({ blob, fileName }: DownloadFileInput) => {
    const objectUrl = URL.createObjectURL(blob)

    const link = document.createElement('a')
    link.href = objectUrl
    link.download = fileName
    link.style.display = 'none'
    document.body.appendChild(link)

    try {
      link.click()
    } catch {
      // Fallback for restrictive browser environments.
      window.open(objectUrl, '_blank', 'noopener,noreferrer')
    } finally {
      document.body.removeChild(link)
    }

    // Delay cleanup to avoid revoking before the browser starts the download.
    window.setTimeout(() => {
      URL.revokeObjectURL(objectUrl)
    }, 3000)
  }, [])
}
