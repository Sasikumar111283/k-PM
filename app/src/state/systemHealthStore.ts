import { useSyncExternalStore } from 'react'

type HealthStatus = 'healthy' | 'degraded' | 'unhealthy' | 'unknown'

interface HealthComponentStatus {
  status?: string
  detail?: string
}

interface CompositeHealthResponse {
  status?: string
  components?: {
    aiSidecar?: HealthComponentStatus
  }
}

export interface SystemHealthState {
  overallStatus: HealthStatus
  aiStatus: HealthStatus
  aiAvailable: boolean
  showAiUnavailableBanner: boolean
  aiDetail: string | null
  lastUpdatedAt: string | null
}

const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')
const HEALTH_PATH = '/api/v1/health'
const DEFAULT_POLL_INTERVAL_MS = 30000

let state: SystemHealthState = {
  overallStatus: 'unknown',
  aiStatus: 'healthy',
  aiAvailable: true,
  showAiUnavailableBanner: false,
  aiDetail: null,
  lastUpdatedAt: null,
}

let listeners = new Set<() => void>()
let timeoutRef: ReturnType<typeof setTimeout> | null = null
let pollingConsumers = 0
let pollingActive = false

function normalizeStatus(raw: string | undefined): HealthStatus {
  if (raw === 'healthy') return 'healthy'
  if (raw === 'degraded') return 'degraded'
  if (raw === 'unhealthy') return 'unhealthy'
  return 'unknown'
}

function emitChange() {
  listeners.forEach((listener) => listener())
}

function setState(next: SystemHealthState) {
  if (Object.is(state, next)) {
    return
  }

  state = next
  emitChange()
}

function getHealthUrl(): string {
  if (!API_BASE_URL) {
    return HEALTH_PATH
  }

  return `${API_BASE_URL}${HEALTH_PATH}`
}

async function fetchHealthSnapshot(): Promise<CompositeHealthResponse | null> {
  try {
    const response = await fetch(getHealthUrl(), {
      method: 'GET',
      cache: 'no-store',
      headers: {
        Accept: 'application/json',
      },
    })

    if (!response.ok) {
      return null
    }

    const json = (await response.json()) as CompositeHealthResponse
    return json
  } catch {
    return null
  }
}

function updateFromResponse(response: CompositeHealthResponse | null) {
  if (!response) {
    // Keep the previous AI banner state to avoid flicker during transient network failures.
    setState({
      ...state,
      overallStatus: 'unknown',
      lastUpdatedAt: new Date().toISOString(),
    })
    return
  }

  const overallStatus = normalizeStatus(response.status)
  const aiStatus = normalizeStatus(response.components?.aiSidecar?.status)
  const aiDetail = response.components?.aiSidecar?.detail?.trim() || null
  const showAiUnavailableBanner = aiStatus === 'degraded' || aiStatus === 'unhealthy'

  setState({
    overallStatus,
    aiStatus,
    aiAvailable: !showAiUnavailableBanner,
    showAiUnavailableBanner,
    aiDetail,
    lastUpdatedAt: new Date().toISOString(),
  })
}

async function pollOnce(intervalMs: number): Promise<void> {
  const response = await fetchHealthSnapshot()
  updateFromResponse(response)

  if (!pollingActive) {
    return
  }

  timeoutRef = setTimeout(() => {
    void pollOnce(intervalMs)
  }, intervalMs)
}

function stopPollingIfIdle() {
  if (pollingConsumers > 0) {
    return
  }

  pollingActive = false
  if (timeoutRef !== null) {
    clearTimeout(timeoutRef)
    timeoutRef = null
  }
}

export function startSystemHealthPolling(intervalMs = DEFAULT_POLL_INTERVAL_MS): () => void {
  pollingConsumers += 1

  if (!pollingActive) {
    pollingActive = true
    void pollOnce(intervalMs)
  }

  return () => {
    pollingConsumers = Math.max(0, pollingConsumers - 1)
    stopPollingIfIdle()
  }
}

export function refreshSystemHealthNow(): Promise<void> {
  return fetchHealthSnapshot().then((response) => {
    updateFromResponse(response)
  })
}

function subscribe(listener: () => void): () => void {
  listeners.add(listener)
  return () => {
    listeners.delete(listener)
  }
}

function getSnapshot(): SystemHealthState {
  return state
}

export function useSystemHealth(): SystemHealthState {
  return useSyncExternalStore(subscribe, getSnapshot, getSnapshot)
}
