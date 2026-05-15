/* @vitest-environment jsdom */

import { describe, expect, it, vi } from 'vitest'
import { readFileSync } from 'fs'
import path from 'path'

// Define mocks BEFORE imports to avoid hoisting issues
vi.mock('../../services/bookingApi', () => ({
  confirmBooking: vi.fn(),
}))

vi.mock('../../services/patientAppointmentsApi', () => ({
  reschedulePatientAppointment: vi.fn(),
}))

vi.mock('../../components/booking/CalendarSyncCard', () => ({
  default: () => <div>Calendar Sync Card Mock</div>,
}))

vi.mock('../../components/common/ErrorBanner', () => ({
  default: () => <div>Error Banner Mock</div>,
}))

vi.mock('../../components/feedback/ToastHost', () => ({
  default: () => <div>Toast Host Mock</div>,
}))

describe('BookingConfirmPage Code Analysis', () => {
  it('contains auto-submit useEffect that calls handleSubmit on slot change', () => {
    const filePath = path.join(__dirname, './BookingConfirmPage.tsx')
    const fileContent = readFileSync(filePath, 'utf-8')

    // Verify the auto-submit effect is present
    expect(fileContent).toContain('// Auto-submit the booking once per slot on mount')
    expect(fileContent).toContain('autoSubmittedSlotIdRef.current = selectedSlot.slotId')
    expect(fileContent).toContain('void handleSubmit(true)')
    expect(fileContent).toContain('latestConfirmation?.slotId === selectedSlot.slotId')
  })

  it('contains guard logic to prevent double-submission', () => {
    const filePath = path.join(__dirname, './BookingConfirmPage.tsx')
    const fileContent = readFileSync(filePath, 'utf-8')

    // Verify guard logic is present
    expect(fileContent).toContain('if (!selectedSlot || latestConfirmation?.slotId === selectedSlot.slotId)')
    expect(fileContent).toContain('if (autoSubmittedSlotIdRef.current === selectedSlot.slotId)')
  })

  it('contains View My Appointments navigation link', () => {
    const filePath = path.join(__dirname, './BookingConfirmPage.tsx')
    const fileContent = readFileSync(filePath, 'utf-8')

    // Verify the navigation link exists
    expect(fileContent).toContain('Link to="/patient/appointments"')
    expect(fileContent).toContain('View My Appointments')
  })

  it('maintains correct action button order', () => {
    const filePath = path.join(__dirname, './BookingConfirmPage.tsx')
    const fileContent = readFileSync(filePath, 'utf-8')

    // Find the action row section
    const actionRowMatch = fileContent.match(
      /<div className="booking-confirm-actions booking-confirm-actions-wide">[\s\S]*?<\/div>/,
    )
    expect(actionRowMatch).toBeTruthy()

    const actionRow = actionRowMatch![0]

    // Verify order: Complete health intake -> View My Appointments -> Back to dashboard
    const intakeIndex = actionRow.indexOf('Complete health intake')
    const appointmentsIndex = actionRow.indexOf('View My Appointments')
    const dashboardIndex = actionRow.indexOf('Back to dashboard')

    expect(intakeIndex).toBeLessThan(appointmentsIndex)
    expect(appointmentsIndex).toBeLessThan(dashboardIndex)
  })

  it('useEffect has correct dependency array to prevent unnecessary re-renders', () => {
    const filePath = path.join(__dirname, './BookingConfirmPage.tsx')
    const fileContent = readFileSync(filePath, 'utf-8')

    // Verify dependency array is minimal
    const effectMatch = fileContent.match(
      /useEffect\s*\(\s*\(\)\s*=>\s*\{[\s\S]*?autoSubmittedSlotIdRef\.current = selectedSlot\.slotId[\s\S]*?\},\s*\[(.*?)\]\s*\)/,
    )
    expect(effectMatch).toBeTruthy()

    // The dependency array should include selectedSlot?.slotId
    const deps = effectMatch![1]
    expect(deps).toContain('selectedSlot?.slotId')

    // Should have eslint-disable for handleSubmit usage
    expect(fileContent).toContain('eslint-disable-next-line react-hooks/exhaustive-deps')
  })
})
