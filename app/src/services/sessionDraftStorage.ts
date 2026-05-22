const draftIndexKey = 'propeliq.session.drafts.index.v1'
const draftKeyPrefix = 'propeliq.session.draft.v1:'

export interface SessionDraftEntry {
  routePath: string
  storageKey: string
  capturedAtUtc: string
  fieldCount: number
}

interface SessionDraftPayload {
  routePath: string
  capturedAtUtc: string
  fields: Record<string, string | boolean | string[]>
}

export interface DraftSaveResult {
  saved: boolean
  partial: boolean
  warning: string | null
  entry: SessionDraftEntry | null
}

function isQuotaExceededError(error: unknown): boolean {
  if (!(error instanceof DOMException)) {
    return false
  }

  return error.name === 'QuotaExceededError' || error.name === 'NS_ERROR_DOM_QUOTA_REACHED'
}

function buildStorageKey(routePath: string): string {
  return `${draftKeyPrefix}${routePath}`
}

function readIndex(): SessionDraftEntry[] {
  const raw = sessionStorage.getItem(draftIndexKey)
  if (!raw) {
    return []
  }

  try {
    const parsed = JSON.parse(raw) as SessionDraftEntry[]
    return Array.isArray(parsed) ? parsed : []
  } catch {
    return []
  }
}

function writeIndex(entries: SessionDraftEntry[]): void {
  sessionStorage.setItem(draftIndexKey, JSON.stringify(entries))
}

function collectPageFields(): Record<string, string | boolean | string[]> {
  const fields: Record<string, string | boolean | string[]> = {}
  const elements = document.querySelectorAll<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>(
    'input, textarea, select',
  )

  for (const element of Array.from(elements)) {
    if (element instanceof HTMLInputElement && element.type === 'password') {
      continue
    }

    const key = element.name || element.id
    if (!key) {
      continue
    }

    if (element instanceof HTMLInputElement && (element.type === 'checkbox' || element.type === 'radio')) {
      if (element.type === 'radio') {
        if (!element.checked) {
          continue
        }

        fields[key] = element.value
        continue
      }

      fields[key] = element.checked
      continue
    }

    if (element instanceof HTMLSelectElement && element.multiple) {
      fields[key] = Array.from(element.selectedOptions).map((option) => option.value)
      continue
    }

    fields[key] = element.value
  }

  return fields
}

function savePayloadWithFallback(storageKey: string, payload: SessionDraftPayload): DraftSaveResult {
  const allFields = Object.entries(payload.fields)
  let currentFields = { ...payload.fields }

  while (true) {
    try {
      sessionStorage.setItem(
        storageKey,
        JSON.stringify({
          ...payload,
          fields: currentFields,
        }),
      )

      const entry: SessionDraftEntry = {
        routePath: payload.routePath,
        storageKey,
        capturedAtUtc: payload.capturedAtUtc,
        fieldCount: Object.keys(currentFields).length,
      }

      return {
        saved: true,
        partial: Object.keys(currentFields).length < allFields.length,
        warning:
          Object.keys(currentFields).length < allFields.length
            ? 'Storage quota reached. A partial draft was saved.'
            : null,
        entry,
      }
    } catch (error) {
      if (!isQuotaExceededError(error) || Object.keys(currentFields).length <= 1) {
        return {
          saved: false,
          partial: false,
          warning: 'Storage quota reached. Unable to save draft data for this page.',
          entry: null,
        }
      }

      const reducedCount = Math.floor(Object.keys(currentFields).length / 2)
      currentFields = Object.fromEntries(allFields.slice(0, Math.max(1, reducedCount)))
    }
  }
}

function upsertIndexEntry(entry: SessionDraftEntry): void {
  const existing = readIndex().filter((item) => item.routePath !== entry.routePath)
  existing.push(entry)
  existing.sort((a, b) => (a.capturedAtUtc < b.capturedAtUtc ? 1 : -1))
  writeIndex(existing)
}

export function saveCurrentRouteDraft(routePath: string): DraftSaveResult {
  const payload: SessionDraftPayload = {
    routePath,
    capturedAtUtc: new Date().toISOString(),
    fields: collectPageFields(),
  }

  const storageKey = buildStorageKey(routePath)
  const result = savePayloadWithFallback(storageKey, payload)

  if (result.entry) {
    upsertIndexEntry(result.entry)
  }

  return result
}

export function getDraftEntries(): SessionDraftEntry[] {
  return readIndex()
}

export function getLatestDraftEntry(): SessionDraftEntry | null {
  const entries = readIndex()
  return entries.length > 0 ? entries[0] : null
}

export function clearDraftByRoute(routePath: string): void {
  sessionStorage.removeItem(buildStorageKey(routePath))
  const nextEntries = readIndex().filter((entry) => entry.routePath !== routePath)
  writeIndex(nextEntries)
}

export function clearAllDrafts(): void {
  const entries = readIndex()
  for (const entry of entries) {
    sessionStorage.removeItem(entry.storageKey)
  }

  sessionStorage.removeItem(draftIndexKey)
}
