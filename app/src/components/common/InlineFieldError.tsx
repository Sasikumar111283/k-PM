interface InlineFieldErrorProps {
  id: string
  message: string
  className?: string
}

export default function InlineFieldError({ id, message, className }: InlineFieldErrorProps) {
  return (
    <p id={id} className={className ?? 'field-error'} role="alert">
      {message}
    </p>
  )
}
