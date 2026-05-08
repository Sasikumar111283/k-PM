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
    document.body.appendChild(link)
    link.click()
    document.body.removeChild(link)

    URL.revokeObjectURL(objectUrl)
  }, [])
}
