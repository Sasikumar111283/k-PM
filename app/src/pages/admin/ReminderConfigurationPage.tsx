import { useCallback, useEffect, useMemo, useState } from 'react'
import ToastHost, { type ToastItem } from '../../components/feedback/ToastHost'
import LoadingSkeleton from '../../components/common/LoadingSkeleton'
import ReminderConfigTable from '../../components/reminders/ReminderConfigTable'
import ReminderTemplateEditor from '../../components/reminders/ReminderTemplateEditor'
import { useAuthSession } from '../../context/AuthSessionContext'
import { useMinimumSkeletonDisplay } from '../../hooks/useMinimumSkeletonDisplay'
import {
  createReminderConfiguration,
  deleteReminderConfiguration,
  getReminderConfigurations,
  getReminderTokenCatalog,
  updateReminderConfiguration,
} from '../../services/reminderConfigurationApi'
import type {
  ReminderConfigurationGroup,
  ReminderConfigurationItem,
  ReminderTokenDefinition,
} from '../../types/reminderConfiguration'
import {
  appointmentTypeOptions,
  reminderChannelOptions,
  toAppointmentTypeLabel,
} from '../../types/reminderConfiguration'
import '../../styles/accessibility.css'
import './../../components/admin/admin-user-management.css'
import '../../components/reminders/reminder-config.css'

type FormMode = 'create' | 'edit'

interface ReminderFormValues {
  appointmentType: number
  reminderIntervalHours: string
  channel: number
  messageTemplate: string
  isActive: boolean
}

const defaultFormValues: ReminderFormValues = {
  appointmentType: 0,
  reminderIntervalHours: '24',
  channel: 1,
  messageTemplate: 'Hello {{patient_name}}, reminder: {{appointment_type}} on {{appointment_date}} at {{appointment_time}}. Cancel: {{cancellation_link}}',
  isActive: true,
}

function parseSupportedTokenKeys(tokens: ReminderTokenDefinition[]): Set<string> {
  return new Set(
    tokens
      .map((item) => item.token.match(/^\{\{\s*([a-zA-Z0-9_]+)\s*\}\}$/)?.[1]?.toLowerCase())
      .filter((value): value is string => Boolean(value)),
  )
}

function extractTemplateTokenKeys(template: string): string[] {
  const matches = template.matchAll(/\{\{\s*([a-zA-Z0-9_]+)\s*\}\}/g)
  const keys = new Set<string>()

  for (const match of matches) {
    if (match[1]) {
      keys.add(match[1].toLowerCase())
    }
  }

  return Array.from(keys)
}

function createToast(message: string, tone: ToastItem['tone'] = 'success'): ToastItem {
  return {
    id: `${Date.now()}-${Math.random().toString(16).slice(2)}`,
    message,
    tone,
    durationMs: 4000,
  }
}

export default function ReminderConfigurationPage() {
  const { session } = useAuthSession()
  const [groups, setGroups] = useState<ReminderConfigurationGroup[]>([])
  const [tokens, setTokens] = useState<ReminderTokenDefinition[]>([])
  const [isLoading, setIsLoading] = useState(true)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [formMode, setFormMode] = useState<FormMode>('create')
  const [editingConfigId, setEditingConfigId] = useState<string | null>(null)
  const [globalError, setGlobalError] = useState<string | null>(null)
  const [templateError, setTemplateError] = useState<string | null>(null)
  const [toasts, setToasts] = useState<ToastItem[]>([])
  const [formValues, setFormValues] = useState<ReminderFormValues>(defaultFormValues)
  const showLoadingSkeleton = useMinimumSkeletonDisplay(isLoading)

  const supportedTokenKeys = useMemo(() => parseSupportedTokenKeys(tokens), [tokens])

  const handleDismissToast = useCallback((id: string) => {
    setToasts((previous) => previous.filter((item) => item.id !== id))
  }, [])

  const pushToast = useCallback((message: string, tone: ToastItem['tone'] = 'success') => {
    setToasts((previous) => [...previous, createToast(message, tone)])
  }, [])

  const resetForm = useCallback(() => {
    setFormMode('create')
    setEditingConfigId(null)
    setFormValues(defaultFormValues)
    setTemplateError(null)
  }, [])

  const loadData = useCallback(async () => {
    if (!session?.accessToken) {
      setGlobalError('You must be signed in as Admin or Staff to manage reminder settings.')
      setIsLoading(false)
      return
    }

    setIsLoading(true)

    const [groupsResult, tokenResult] = await Promise.all([
      getReminderConfigurations(session.accessToken),
      getReminderTokenCatalog(session.accessToken),
    ])

    if (!groupsResult.ok) {
      setGlobalError(groupsResult.error.message)
      setIsLoading(false)
      return
    }

    setGroups(groupsResult.data)

    if (tokenResult.ok) {
      setTokens(tokenResult.data)
    } else {
      setTokens([])
      setToasts((previous) => [
        ...previous,
        createToast(tokenResult.error.message, 'warning'),
      ])
    }

    setGlobalError(null)
    setIsLoading(false)
  }, [session?.accessToken])

  useEffect(() => {
    document.title = 'Reminder Configuration | PatientAccess'
  }, [])

  useEffect(() => {
    void loadData()
  }, [loadData])

  function setFieldValue<K extends keyof ReminderFormValues>(field: K, value: ReminderFormValues[K]): void {
    setFormValues((previous) => ({
      ...previous,
      [field]: value,
    }))

    if (field === 'messageTemplate') {
      setTemplateError(null)
    }
  }

  function validateTemplate(template: string): string | null {
    if (!template.trim()) {
      return 'Template is required.'
    }

    const templateTokens = extractTemplateTokenKeys(template)

    if (templateTokens.length === 0) {
      return null
    }

    const unsupported = templateTokens.filter((token) => !supportedTokenKeys.has(token))
    if (unsupported.length > 0) {
      return `Unsupported token(s): ${unsupported.map((token) => `{{${token}}}`).join(', ')}`
    }

    return null
  }

  async function handleSubmit(): Promise<void> {
    if (!session?.accessToken || isSubmitting) {
      return
    }

    const intervalValue = Number(formValues.reminderIntervalHours)
    if (!Number.isFinite(intervalValue) || intervalValue < 1 || intervalValue > 720) {
      setTemplateError('Reminder interval must be between 1 and 720 hours.')
      return
    }

    const validationMessage = validateTemplate(formValues.messageTemplate)
    if (validationMessage) {
      setTemplateError(validationMessage)
      return
    }

    setIsSubmitting(true)
    setGlobalError(null)

    const payload = {
      appointmentType: formValues.appointmentType,
      reminderIntervalHours: intervalValue,
      channel: formValues.channel,
      messageTemplate: formValues.messageTemplate.trim(),
      isActive: formValues.isActive,
    }

    const result = formMode === 'edit' && editingConfigId
      ? await updateReminderConfiguration(session.accessToken, editingConfigId, {
          reminderIntervalHours: payload.reminderIntervalHours,
          channel: payload.channel,
          messageTemplate: payload.messageTemplate,
          isActive: payload.isActive,
        })
      : await createReminderConfiguration(session.accessToken, payload)

    setIsSubmitting(false)

    if (!result.ok) {
      setGlobalError(result.error.message)
      return
    }

    pushToast(result.data.message, 'success')
    resetForm()
    await loadData()
  }

  async function handleDelete(item: ReminderConfigurationItem): Promise<void> {
    if (!session?.accessToken || isSubmitting) {
      return
    }

    const confirmed = window.confirm('Delete this reminder configuration row?')
    if (!confirmed) {
      return
    }

    setIsSubmitting(true)
    const result = await deleteReminderConfiguration(session.accessToken, item.configId)
    setIsSubmitting(false)

    if (!result.ok) {
      setGlobalError(result.error.message)
      return
    }

    pushToast(result.data.message, 'success')
    if (editingConfigId === item.configId) {
      resetForm()
    }

    await loadData()
  }

  function handleEdit(item: ReminderConfigurationItem): void {
    setFormMode('edit')
    setEditingConfigId(item.configId)
    setTemplateError(null)
    setFormValues({
      appointmentType: item.appointmentType === 1 || item.appointmentType === 'Telehealth' ? 1 : 0,
      reminderIntervalHours: String(item.reminderIntervalHours),
      channel: item.channel === 0 || item.channel === 'SMS' ? 0 : 1,
      messageTemplate: item.messageTemplate,
      isActive: item.isActive,
    })
  }

  return (
    <section className="reminder-config-page" aria-labelledby="reminder-config-title">
      <header className="reminder-config-page-header">
        <h1 id="reminder-config-title">Reminder Configuration</h1>
        <p>Configure reminder timing, channels, and templates grouped by appointment type.</p>
      </header>

      {globalError && (
        <div className="admin-alert" role="alert">
          <p>{globalError}</p>
          <button type="button" aria-label="Dismiss error" onClick={() => setGlobalError(null)}>
            ×
          </button>
        </div>
      )}

      <div className="reminder-grid">
        <section className="reminder-form-card" aria-labelledby="reminder-form-heading">
          <h2 id="reminder-form-heading">
            {formMode === 'edit' ? 'Edit reminder row' : 'Add reminder row'}
          </h2>

          <form
            className="reminder-form"
            onSubmit={(event) => {
              event.preventDefault()
              void handleSubmit()
            }}
            noValidate
          >
            <div className="reminder-form-grid">
              <div className="reminder-form-group">
                <label htmlFor="reminder-appointment-type">Appointment type</label>
                <select
                  id="reminder-appointment-type"
                  value={formValues.appointmentType}
                  onChange={(event) => setFieldValue('appointmentType', Number(event.target.value))}
                  disabled={isSubmitting || formMode === 'edit'}
                >
                  {appointmentTypeOptions.map((option) => (
                    <option key={option.value} value={option.value}>
                      {option.label}
                    </option>
                  ))}
                </select>
              </div>

              <div className="reminder-form-group">
                <label htmlFor="reminder-channel">Channel</label>
                <select
                  id="reminder-channel"
                  value={formValues.channel}
                  onChange={(event) => setFieldValue('channel', Number(event.target.value))}
                  disabled={isSubmitting}
                >
                  {reminderChannelOptions.map((option) => (
                    <option key={option.value} value={option.value}>
                      {option.label}
                    </option>
                  ))}
                </select>
              </div>
            </div>

            <div className="reminder-form-group">
              <label htmlFor="reminder-interval-hours">Reminder interval (hours)</label>
              <input
                id="reminder-interval-hours"
                type="number"
                min={1}
                max={720}
                value={formValues.reminderIntervalHours}
                onChange={(event) => setFieldValue('reminderIntervalHours', event.target.value)}
                disabled={isSubmitting}
              />
            </div>

            <ReminderTemplateEditor
              id="reminder-template"
              label="Message template"
              value={formValues.messageTemplate}
              onChange={(value) => setFieldValue('messageTemplate', value)}
              tokens={tokens}
              error={templateError}
            />

            <div className="reminder-form-group">
              <label htmlFor="reminder-active">Status</label>
              <select
                id="reminder-active"
                value={formValues.isActive ? 'active' : 'inactive'}
                onChange={(event) => setFieldValue('isActive', event.target.value === 'active')}
                disabled={isSubmitting}
              >
                <option value="active">Active</option>
                <option value="inactive">Inactive</option>
              </select>
            </div>

            <div className="reminder-form-actions">
              <button type="button" className="admin-button-secondary" onClick={resetForm} disabled={isSubmitting}>
                Clear
              </button>
              <button type="submit" className="admin-button-primary" disabled={isSubmitting || isLoading}>
                {isSubmitting
                  ? formMode === 'edit'
                    ? 'Saving...'
                    : 'Creating...'
                  : formMode === 'edit'
                    ? 'Save Changes'
                    : 'Add Interval'}
              </button>
            </div>
          </form>
        </section>

        <section className="reminder-form-card" aria-labelledby="reminder-summary-heading">
          <h2 id="reminder-summary-heading">Current context</h2>
          <p>
            Changes apply to future reminder jobs. In-flight reminder attempts keep their queued template snapshot.
          </p>
          <p>
            Editing: {formMode === 'edit' && editingConfigId ? 'Yes' : 'No'}
          </p>
          {formMode === 'edit' && (
            <p>
              Appointment type: {toAppointmentTypeLabel(formValues.appointmentType)}
            </p>
          )}
        </section>
      </div>

      {showLoadingSkeleton ? (
        <LoadingSkeleton variant="table" rows={3} columns={5} />
      ) : (
        <ReminderConfigTable groups={groups} onEdit={handleEdit} onDelete={(item) => { void handleDelete(item) }} />
      )}

      <ToastHost items={toasts} onDismiss={handleDismissToast} />
    </section>
  )
}
