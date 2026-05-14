const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')

interface SessionExpiredPayload {
  error?: string
  code?: string
  message?: string
}

export class HttpClientError extends Error {
  status: number
  code: string | null

  constructor(status: number, message: string, code: string | null = null) {
    super(message)
    this.name = 'HttpClientError'
    this.status = status
    this.code = code
  }
}

type UnauthorizedHandler = () => void

let unauthorizedHandler: UnauthorizedHandler | null = null

export function setUnauthorizedHandler(handler: UnauthorizedHandler | null): void {
  unauthorizedHandler = handler
}

export function notifyUnauthorized(): void {
  unauthorizedHandler?.()
}

export interface ApiRequestOptions extends Omit<RequestInit, 'body'> {
  body?: unknown
  accessToken?: string
  skipSessionExpiredHandling?: boolean
}

function getApiUrl(path: string): string {
  if (!apiBaseUrl) {
    return path
  }

  return `${apiBaseUrl}${path}`
}

async function readJsonBody<T>(response: Response): Promise<T | null> {
  const text = await response.text()

  if (!text) {
    return null
  }

  try {
    return JSON.parse(text) as T
  } catch {
    return null
  }
}

function isSessionExpiredPayload(payload: SessionExpiredPayload | null): boolean {
  if (!payload) {
    return false
  }

  const code = payload.code?.toUpperCase() ?? ''
  const message = payload.message?.toLowerCase() ?? ''
  const error = payload.error?.toLowerCase() ?? ''

  return (
    code === 'SESSION_EXPIRED' ||
    message.includes('session expired') ||
    error.includes('session expired')
  )
}

export async function apiRequest<T>(path: string, options: ApiRequestOptions = {}): Promise<T> {
  const { accessToken, body, skipSessionExpiredHandling, headers, ...requestInit } = options

  const requestHeaders = new Headers(headers)

  if (!requestHeaders.has('Content-Type') && body !== undefined) {
    requestHeaders.set('Content-Type', 'application/json')
  }

  if (accessToken) {
    requestHeaders.set('Authorization', `Bearer ${accessToken}`)
  }

  const response = await fetch(getApiUrl(path), {
    ...requestInit,
    headers: requestHeaders,
    body: body === undefined ? undefined : JSON.stringify(body),
  })

  const payload = await readJsonBody<SessionExpiredPayload & T>(response)

  if (!response.ok) {
    if (
      response.status === 401 &&
      !skipSessionExpiredHandling &&
      isSessionExpiredPayload(payload)
    ) {
      unauthorizedHandler?.()
    }

    const message = payload?.message ?? payload?.error ?? 'Request failed.'
    throw new HttpClientError(response.status, message, payload?.code ?? null)
  }

  return (payload ?? ({} as T)) as T
}
