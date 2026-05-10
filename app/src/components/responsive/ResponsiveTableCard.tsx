import type { ReactNode } from 'react'
import './ResponsiveTableCard.css'

interface ResponsiveTableCardField {
  label: string
  value: ReactNode
}

interface ResponsiveTableCardProps {
  title?: ReactNode
  subtitle?: ReactNode
  badge?: ReactNode
  fields: ResponsiveTableCardField[]
  actions?: ReactNode
  className?: string
}

export default function ResponsiveTableCard({
  title,
  subtitle,
  badge,
  fields,
  actions,
  className,
}: ResponsiveTableCardProps) {
  const cardClassName = className
    ? `responsive-table-card ${className}`
    : 'responsive-table-card'

  return (
    <article className={cardClassName}>
      {(title || subtitle || badge) && (
        <header className="responsive-table-card-header">
          <div>
            {title ? <h3 className="responsive-table-card-title">{title}</h3> : null}
            {subtitle ? <p className="responsive-table-card-subtitle">{subtitle}</p> : null}
          </div>
          {badge ? <div className="responsive-table-card-badge">{badge}</div> : null}
        </header>
      )}

      <dl className="responsive-table-card-grid">
        {fields.map((field, index) => (
          <div key={`${field.label}-${index}`} className="responsive-table-card-row">
            <dt className="responsive-table-card-label">{field.label}</dt>
            <dd className="responsive-table-card-value">{field.value}</dd>
          </div>
        ))}
      </dl>

      {actions ? <div className="responsive-table-card-actions">{actions}</div> : null}
    </article>
  )
}
