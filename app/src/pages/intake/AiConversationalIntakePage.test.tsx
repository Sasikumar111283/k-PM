/* @vitest-environment jsdom */

import { act } from 'react'
import { createRoot } from 'react-dom/client'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import type { ReactNode } from 'react'
import AiConversationalIntakePage from './AiConversationalIntakePage'
import type { PatientAppointmentItem } from '../../types/patientAppointments'

const useAuthSessionMock = vi.fn()
const useBookingContextMock = vi.fn<() => { appointmentSummaries: PatientAppointmentItem[] }>()
const useSystemHealthMock = vi.fn()

vi.mock('../../context/AuthSessionContext', () => ({
  useAuthSession: () => useAuthSessionMock(),
}))

vi.mock('../../context/BookingContext', () => ({
  useBookingContext: () => useBookingContextMock(),
}))

vi.mock('../../state/systemHealthStore', () => ({
  useSystemHealth: () => useSystemHealthMock(),
}))

vi.mock('../../services/conversationalIntakeApi', () => ({
  extractConversation: vi.fn(),
  submitIntake: vi.fn(),
  switchIntakeToManual: vi.fn(),
}))

vi.mock('../../services/manualIntakeApi', () => ({
  getManualIntakeAvailability: vi.fn(),
}))

const testGlobal = globalThis as typeof globalThis & {
  IS_REACT_ACT_ENVIRONMENT?: boolean
}

testGlobal.IS_REACT_ACT_ENVIRONMENT = true

Object.defineProperty(HTMLElement.prototype, 'scrollIntoView', {
  value: vi.fn(),
  writable: true,
})

function buildAppointment(partial: Partial<PatientAppointmentItem>): PatientAppointmentItem {
  return {
    appointmentId: partial.appointmentId ?? 'appointment-1',
    appointmentType: partial.appointmentType ?? 0,
    appointmentTypeLabel: partial.appointmentTypeLabel ?? 'General Check-up',
    slotStartDateTimeUtc: partial.slotStartDateTimeUtc ?? '2026-01-22T09:00:00.000Z',
    slotEndDateTimeUtc: partial.slotEndDateTimeUtc ?? '2026-01-22T09:30:00.000Z',
    status: partial.status ?? 'Confirmed',
    bookedAtUtc: partial.bookedAtUtc ?? '2025-12-20T10:00:00.000Z',
    cancellationReason: partial.cancellationReason ?? null,
  }
}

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

describe('AiConversationalIntakePage', () => {
  it('renders SCR-008 header metadata, seeded transcript, and save action', () => {
    useAuthSessionMock.mockReturnValue({
      session: null,
      profileSnapshot: {
        email: 'patient@propeliq.dev',
        firstName: 'Sarah',
        lastName: 'Johnson',
      },
    })

    useBookingContextMock.mockReturnValue({
      appointmentSummaries: [
        buildAppointment({
          appointmentId: 'appointment-1',
          appointmentTypeLabel: 'General Check-up',
          slotStartDateTimeUtc: '2026-01-22T09:00:00.000Z',
        }),
      ],
    })

    useSystemHealthMock.mockReturnValue({
      showAiUnavailableBanner: false,
    })

    const text = renderAndReadText(
      <MemoryRouter
        initialEntries={['/patient/intake/appointment-1']}
        future={{ v7_startTransition: true, v7_relativeSplatPath: true }}
      >
        <Routes>
          <Route path="/patient/intake/:appointmentId" element={<AiConversationalIntakePage />} />
        </Routes>
      </MemoryRouter>,
    )

    expect(text).toContain('Health Intake')
    expect(text).toContain('General Check-up')
    expect(text).toContain('Jan 22, 2026')
    expect(text).toContain('Patient')
    expect(text).toContain('SJ')
    expect(text).toContain("Hi Sarah Johnson!")
    expect(text).toContain('What is your primary reason for this visit today?')
    expect(text).toContain('Save intake & return to appointments')
  })

  it('keeps user on AI chat route when forceAi is set even if AI is degraded', () => {
    useAuthSessionMock.mockReturnValue({
      session: null,
      profileSnapshot: {
        email: 'patient@propeliq.dev',
        firstName: 'Sarah',
        lastName: 'Johnson',
      },
    })

    useBookingContextMock.mockReturnValue({
      appointmentSummaries: [
        buildAppointment({
          appointmentId: 'appointment-1',
          appointmentTypeLabel: 'General Check-up',
          slotStartDateTimeUtc: '2026-01-22T09:00:00.000Z',
        }),
      ],
    })

    useSystemHealthMock.mockReturnValue({
      showAiUnavailableBanner: true,
    })

    const text = renderAndReadText(
      <MemoryRouter
        initialEntries={[
          {
            pathname: '/patient/intake/appointment-1',
            state: { forceAi: true },
          },
        ]}
        future={{ v7_startTransition: true, v7_relativeSplatPath: true }}
      >
        <Routes>
          <Route path="/patient/intake/:appointmentId" element={<AiConversationalIntakePage />} />
          <Route path="/patient/intake/:appointmentId/manual" element={<div>Manual Route Sentinel</div>} />
        </Routes>
      </MemoryRouter>,
    )

    expect(text).toContain('AI availability warning')
    expect(text).not.toContain('Manual Route Sentinel')
    expect(text).toContain('Health Intake')
  })
})