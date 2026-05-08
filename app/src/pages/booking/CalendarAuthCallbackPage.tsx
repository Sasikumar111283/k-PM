import { useEffect } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { useBookingContext } from '../../context/BookingContext'
import type { CalendarProvider } from '../../types/calendarSync'

function parseProvider(value: string | null): CalendarProvider | null {
  if (!value) {
    return null
  }

  const normalized = value.toLowerCase()
  if (normalized === 'google') {
    return 'Google'
  }

  if (normalized === 'microsoft' || normalized === 'outlook') {
    return 'Microsoft'
  }

  return null
}

export default function CalendarAuthCallbackPage() {
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const { patchCalendarSync } = useBookingContext()

  useEffect(() => {
    const provider = parseProvider(searchParams.get('provider'))
    const code = searchParams.get('code')
    const message = searchParams.get('message')

    patchCalendarSync({
      selectedProvider: provider,
      callbackState: {
        provider,
        code,
        message,
      },
      lastUpdatedAtUtc: new Date().toISOString(),
    })

    navigate('/patient/appointments/confirm', { replace: true })
  }, [navigate, patchCalendarSync, searchParams])

  return (
    <section className="slot-search-page" aria-live="polite">
      <p className="slot-helper-text">Finalizing calendar authorization...</p>
    </section>
  )
}
