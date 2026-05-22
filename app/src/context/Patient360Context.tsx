import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react'
import { acknowledgeClinicalConflict, getClinicalConflicts } from '../services/clinicalConflictApi'
import { getPatient360TabbedProfile } from '../services/patient360TabbedApi'
import {
  patient360TabOrder,
  type Patient360Category,
  type Patient360TabItem,
  type Patient360TabbedProfile,
} from '../types/patient360Tabbed'
import type {
  ClinicalConflictApiResult,
  ClinicalConflictRecord,
} from '../types/clinicalConflict'
import { isAcknowledgedConflict } from '../types/clinicalConflict'
import type {
  AiCircuitState,
  AiCircuitUIStatus,
} from '../types/aiCircuitStatus'

interface Patient360ContextValue {
  profile: Patient360TabbedProfile | null
  isLoading: boolean
  errorMessage: string | null
  activeTab: Patient360Category
  setActiveTab: (category: Patient360Category) => void
  expandedSourceByDataPointId: Record<string, boolean>
  toggleSourcePanel: (dataPointId: string) => void
  tabDataPoints: Patient360TabItem[]
  conflicts: ClinicalConflictRecord[]
  activeConflicts: ClinicalConflictRecord[]
  acknowledgedConflicts: ClinicalConflictRecord[]
  conflictWarningMessage: string | null
  isConflictRefreshing: boolean
  isAcknowledgingConflictId: string | null
  acknowledgeConflict: (conflictId: string) => Promise<ClinicalConflictApiResult<ClinicalConflictRecord>>
  // Circuit breaker status
  circuitState: AiCircuitState | null
  circuitUIStatus: AiCircuitUIStatus | null
  isLoadingCircuitStatus: boolean
  refreshCircuitStatus: () => Promise<void>
  refresh: () => Promise<void>
}

const Patient360Context = createContext<Patient360ContextValue | undefined>(undefined)

const activeTabStorageKey = 'propeliq.patient360.active-tab.v1'
const expandedSourceStorageKey = 'propeliq.patient360.expanded-source-panels.v1'

function readStoredActiveTab(): Patient360Category {
  if (typeof window === 'undefined') {
    return 'Vitals'
  }

  const storedValue = window.sessionStorage.getItem(activeTabStorageKey)
  if (!storedValue) {
    return 'Vitals'
  }

  return (patient360TabOrder as readonly string[]).includes(storedValue) ? (storedValue as Patient360Category) : 'Vitals'
}

function readStoredExpandedState(): Record<string, boolean> {
  if (typeof window === 'undefined') {
    return {}
  }

  const storedValue = window.sessionStorage.getItem(expandedSourceStorageKey)
  if (!storedValue) {
    return {}
  }

  try {
    const parsed = JSON.parse(storedValue) as Record<string, boolean>
    return Object.fromEntries(Object.entries(parsed).filter(([, value]) => Boolean(value)))
  } catch {
    return {}
  }
}

function dedupeOneLevel(items: Patient360TabItem[]): Patient360TabItem[] {
  const seenDuplicateIds = new Set<string>()

  items.forEach((item) => {
    item.citation.relatedSourceDocumentIds.forEach((relatedId) => {
      if (relatedId && relatedId !== item.citation.sourceDocumentId) {
        seenDuplicateIds.add(relatedId)
      }
    })
  })

  return items.filter((item) => !seenDuplicateIds.has(item.citation.sourceDocumentId))
}

interface Patient360ProviderProps {
  accessToken: string
  patientId: string
  children: ReactNode
}

export function Patient360Provider({ accessToken, patientId, children }: Patient360ProviderProps) {
  const [profile, setProfile] = useState<Patient360TabbedProfile | null>(null)
  const [isLoading, setIsLoading] = useState(true)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)
  const [activeTab, setActiveTab] = useState<Patient360Category>(() => readStoredActiveTab())
  const [expandedSourceByDataPointId, setExpandedSourceByDataPointId] = useState<Record<string, boolean>>(() =>
    readStoredExpandedState(),
  )
  const [conflicts, setConflicts] = useState<ClinicalConflictRecord[]>([])
  const [conflictWarningMessage, setConflictWarningMessage] = useState<string | null>(null)
  const [isConflictRefreshing, setIsConflictRefreshing] = useState(false)
  const [isAcknowledgingConflictId, setIsAcknowledgingConflictId] = useState<string | null>(null)
  const circuitState: AiCircuitState | null = null
  const circuitUIStatus: AiCircuitUIStatus | null = null
  const isLoadingCircuitStatus = false

  const refreshCircuitStatus = useCallback(async () => {
    return
  }, [])

  const refreshProfile = useCallback(async () => {
    setIsLoading(true)
    setErrorMessage(null)

    const result = await getPatient360TabbedProfile(accessToken, patientId)

    if (!result.ok) {
      setProfile(null)
      setErrorMessage(result.error.message)
      setIsLoading(false)
      return
    }

    setProfile(result.data)
    setIsLoading(false)
  }, [accessToken, patientId])

  const refreshConflicts = useCallback(async () => {
    setIsConflictRefreshing(true)

    const result = await getClinicalConflicts(accessToken, patientId)

    if (!result.ok) {
      setConflictWarningMessage('Conflict alerts could not be refreshed right now. You can continue reviewing the profile.')
      setIsConflictRefreshing(false)
      return
    }

    setConflicts(result.data.conflicts)
    setConflictWarningMessage(result.data.warningMessage)
    setIsConflictRefreshing(false)
  }, [accessToken, patientId])

  const refresh = useCallback(async () => {
    await Promise.all([refreshProfile(), refreshConflicts()])
  }, [refreshConflicts, refreshProfile])

  useEffect(() => {
    void refresh()
  }, [refresh])

  useEffect(() => {
    if (typeof window === 'undefined') {
      return
    }

    window.sessionStorage.setItem(activeTabStorageKey, activeTab)
  }, [activeTab])

  useEffect(() => {
    if (typeof window === 'undefined') {
      return
    }

    window.sessionStorage.setItem(expandedSourceStorageKey, JSON.stringify(expandedSourceByDataPointId))
  }, [expandedSourceByDataPointId])

  useEffect(() => {
    if (!profile?.processingInProgress) {
      return
    }

    const handle = window.setInterval(() => {
      void refresh()
    }, 10000)

    return () => {
      window.clearInterval(handle)
    }
  }, [profile?.processingInProgress, refresh])

  const toggleSourcePanel = useCallback((dataPointId: string) => {
    setExpandedSourceByDataPointId((previous) => ({
      ...previous,
      [dataPointId]: !previous[dataPointId],
    }))
  }, [])

  const acknowledgeConflict = useCallback(
    async (conflictId: string): Promise<ClinicalConflictApiResult<ClinicalConflictRecord>> => {
      setIsAcknowledgingConflictId(conflictId)

      const result = await acknowledgeClinicalConflict(accessToken, conflictId)

      if (result.ok) {
        setConflicts((previous) =>
          previous.map((item) => (item.conflictId === result.data.conflictId ? result.data : item)),
        )
      }

      setIsAcknowledgingConflictId((previous) => (previous === conflictId ? null : previous))
      return result
    },
    [accessToken],
  )

  const activeConflicts = useMemo(
    () => conflicts.filter((item) => !isAcknowledgedConflict(item)),
    [conflicts],
  )

  const acknowledgedConflicts = useMemo(() => conflicts.filter(isAcknowledgedConflict), [conflicts])

  const tabDataPoints = useMemo(() => {
    if (!profile) {
      return []
    }

    return dedupeOneLevel(profile.tabs[activeTab].items)
  }, [activeTab, profile])

  const contextValue = useMemo<Patient360ContextValue>(
    () => ({
      profile,
      isLoading,
      errorMessage,
      activeTab,
      setActiveTab,
      expandedSourceByDataPointId,
      toggleSourcePanel,
      tabDataPoints,
      conflicts,
      activeConflicts,
      acknowledgedConflicts,
      conflictWarningMessage,
      isConflictRefreshing,
      isAcknowledgingConflictId,
      acknowledgeConflict,
      circuitState,
      circuitUIStatus,
      isLoadingCircuitStatus,
      refreshCircuitStatus,
      refresh,
    }),
    [
      acknowledgedConflicts,
      acknowledgeConflict,
      activeConflicts,
      activeTab,
      conflictWarningMessage,
      conflicts,
      errorMessage,
      expandedSourceByDataPointId,
      isAcknowledgingConflictId,
      isConflictRefreshing,
      isLoading,
      isLoadingCircuitStatus,
      profile,
      refreshCircuitStatus,
      refresh,
      tabDataPoints,
      toggleSourcePanel,
      circuitState,
      circuitUIStatus,
    ],
  )

  return <Patient360Context.Provider value={contextValue}>{children}</Patient360Context.Provider>
}

export function usePatient360Context(): Patient360ContextValue {
  const context = useContext(Patient360Context)

  if (!context) {
    throw new Error('usePatient360Context must be used within Patient360Provider')
  }

  return context
}