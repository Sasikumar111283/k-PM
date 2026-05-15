/* @vitest-environment jsdom */

import { act } from 'react'
import { createRoot } from 'react-dom/client'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import PatientIntakeEntryPage from './PatientIntakeEntryPage'
import { resolveNextIntakeAppointmentId } from './patientIntakeEntry'
import type { PatientAppointmentItem } from '../../types/patientAppointments'
import type { ReactNode } from 'react'

const useBookingContextMock = vi.fn<() => { appointmentSummaries: PatientAppointmentItem[] }>()

vi.mock('../../context/BookingContext', () => ({
  useBookingContext: () => useBookingContextMock(),
}))

const testGlobal = globalThis as typeof globalThis & {
  IS_REACT_ACT_ENVIRONMENT?: boolean
}

testGlobal.IS_REACT_ACT_ENVIRONMENT = true

function renderAndReadText(view: ReactNode): string {
  const container = document.createElement('div')
  document.body.appendChild(container)
  const root = createRoot(container)

  act(() => {
    root.render(view)
  })

  const snapshot = container.textContent ?? ''

  act(() => {
    root.unmount()
  })

  container.remove()
  return snapshot
}

function buildAppointment(partial: Partial<PatientAppointmentItem>): PatientAppointmentItem {
  return {
    appointmentId: partial.appointmentId ?? 'appointment-1',
    appointmentType: partial.appointmentType ?? 0,
    appointmentTypeLabel: partial.appointmentTypeLabel ?? 'In-person',
    slotStartDateTimeUtc: partial.slotStartDateTimeUtc ?? '2026-01-01T09:00:00.000Z',
    slotEndDateTimeUtc: partial.slotEndDateTimeUtc ?? '2026-01-01T09:30:00.000Z',
    status: partial.status ?? 'Confirmed',
    bookedAtUtc: partial.bookedAtUtc ?? '2025-12-20T10:00:00.000Z',
    cancellationReason: partial.cancellationReason ?? null,
  }
}

describe('resolveNextIntakeAppointmentId', () => {
  it('returns the earliest upcoming non-cancelled appointment id', () => {
    const appointments: PatientAppointmentItem[] = [
      buildAppointment({
        appointmentId: 'later',
        slotStartDateTimeUtc: '2026-01-02T10:00:00.000Z',
        slotEndDateTimeUtc: '2026-01-02T10:30:00.000Z',
      }),
      buildAppointment({
        appointmentId: 'earlier',
        slotStartDateTimeUtc: '2026-01-01T10:00:00.000Z',
        slotEndDateTimeUtc: '2026-01-01T10:30:00.000Z',
      }),
      buildAppointment({
        appointmentId: 'cancelled',
        status: 'Cancelled',
        slotStartDateTimeUtc: '2026-01-01T09:00:00.000Z',
        slotEndDateTimeUtc: '2026-01-01T09:30:00.000Z',
      }),
    ]

    expect(resolveNextIntakeAppointmentId(appointments, Date.parse('2026-01-01T08:00:00.000Z'))).toBe(
      'earlier',
    )
  })

  it('returns null when no upcoming eligible appointment exists', () => {
    const appointments: PatientAppointmentItem[] = [
      buildAppointment({
        appointmentId: 'past',
        slotStartDateTimeUtc: '2026-01-01T08:00:00.000Z',
        slotEndDateTimeUtc: '2026-01-01T08:30:00.000Z',
      }),
      buildAppointment({
        appointmentId: 'cancelled',
        status: 'Cancelled',
      }),
    ]

    expect(resolveNextIntakeAppointmentId(appointments, Date.parse('2026-01-01T12:00:00.000Z'))).toBeNull()
  })
})

describe('PatientIntakeEntryPage', () => {
  it('navigates to appointment-scoped intake route when appointment exists', () => {
    useBookingContextMock.mockReturnValue({
      appointmentSummaries: [
        buildAppointment({
          appointmentId: 'next-apt',
          slotStartDateTimeUtc: '2099-05-01T10:00:00.000Z',
          slotEndDateTimeUtc: '2099-05-01T10:30:00.000Z',
        }),
      ],
    })

    const text = renderAndReadText(
      <MemoryRouter
        initialEntries={['/patient/intake']}
        future={{ v7_startTransition: true, v7_relativeSplatPath: true }}
      >
        <Routes>
          <Route path="/patient/intake" element={<PatientIntakeEntryPage />} />
          <Route path="/patient/intake/:appointmentId" element={<div>Intake destination</div>} />
          <Route path="/patient/appointments" element={<div>Appointments destination</div>} />
        </Routes>
      </MemoryRouter>
    )

    expect(text).toContain('Intake destination')
    expect(text).not.toContain('Appointments destination')
  })

  it('shows fallback actions when no intake-eligible appointment exists', () => {
    useBookingContextMock.mockReturnValue({
      appointmentSummaries: [],
    })

    const text = renderAndReadText(
      <MemoryRouter
        initialEntries={['/patient/intake']}
        future={{ v7_startTransition: true, v7_relativeSplatPath: true }}
      >
        <Routes>
          <Route path="/patient/intake" element={<PatientIntakeEntryPage />} />
        </Routes>
      </MemoryRouter>
    )

    expect(text).toContain('Health Intake')
    expect(text).toContain('Book appointment')
    expect(text).toContain('View appointments')
  })
})
