interface PasswordRulesHintProps {
  password: string
}

function meetsLengthRule(password: string): boolean {
  return password.length >= 8
}

function meetsDigitRule(password: string): boolean {
  return /\d/.test(password)
}

function meetsUppercaseRule(password: string): boolean {
  return /[A-Z]/.test(password)
}

function meetsSpecialCharRule(password: string): boolean {
  return /[^a-zA-Z0-9]/.test(password)
}

export default function PasswordRulesHint({ password }: PasswordRulesHintProps) {
  const rules = [
    {
      id: 'length',
      label: 'At least 8 characters',
      met: meetsLengthRule(password),
    },
    {
      id: 'digit',
      label: 'At least one number',
      met: meetsDigitRule(password),
    },
    {
      id: 'uppercase',
      label: 'At least one uppercase letter',
      met: meetsUppercaseRule(password),
    },
    {
      id: 'special',
      label: 'At least one special character',
      met: meetsSpecialCharRule(password),
    },
  ]

  return (
    <ul className="password-rules" aria-live="polite">
      {rules.map((rule) => (
        <li key={rule.id} className={rule.met ? 'is-valid' : 'is-pending'}>
          <span aria-hidden="true">{rule.met ? '✓' : '•'}</span>
          <span>{rule.label}</span>
        </li>
      ))}
    </ul>
  )
}
