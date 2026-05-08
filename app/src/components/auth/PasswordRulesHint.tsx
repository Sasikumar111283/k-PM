interface PasswordRulesHintProps {
  password: string
}

function meetsLengthRule(password: string): boolean {
  return password.length >= 8
}

function meetsDigitRule(password: string): boolean {
  return /\d/.test(password)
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
