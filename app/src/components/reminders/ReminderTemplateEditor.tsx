import InlineFieldError from '../common/InlineFieldError'
import type { ReminderTokenDefinition } from '../../types/reminderConfiguration'

interface ReminderTemplateEditorProps {
  id: string
  label: string
  value: string
  onChange: (value: string) => void
  tokens: ReminderTokenDefinition[]
  error: string | null
}

export default function ReminderTemplateEditor({
  id,
  label,
  value,
  onChange,
  tokens,
  error,
}: ReminderTemplateEditorProps) {
  const describedById = `${id}-help`
  const errorId = `${id}-error`

  return (
    <div className="reminder-form-group">
      <label htmlFor={id}>{label}</label>
      <textarea
        id={id}
        value={value}
        onChange={(event) => onChange(event.target.value)}
        className={error ? 'field-invalid' : undefined}
        aria-invalid={Boolean(error)}
        aria-describedby={error ? `${describedById} ${errorId}` : describedById}
        rows={6}
      />
      <p id={describedById} className="reminder-token-help">
        Supported merge tokens:{' '}
        {tokens.length === 0
          ? 'Loading token catalog...'
          : tokens.map((token) => token.token).join(', ')}
      </p>
      {error && <InlineFieldError id={errorId} message={error} className="reminder-field-error" />}
    </div>
  )
}
