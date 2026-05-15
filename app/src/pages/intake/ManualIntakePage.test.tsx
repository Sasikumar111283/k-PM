/* @vitest-environment jsdom */

import { act } from 'react'
import { createRoot } from 'react-dom/client'
import type { ReactNode } from 'react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi, beforeEach, afterEach } from 'vitest'
import ManualIntakePage from './ManualIntakePage'
import type { PatientAppointmentItem } from '../../types/patientAppointments'

const useAuthSessionMock = vi.fn()
const useBookingContextMock = vi.fn<() => { appointmentSummaries: PatientAppointmentItem[] }>()
const loadManualIntakeMock = vi.fn()
const submitManualIntakeMock = vi.fn()
const getManualIntakeAvailabilityMock = vi.fn()
const loadIntakeForEditMock = vi.fn()
const saveIntakeEditMock = vi.fn()

vi.mock('../../context/AuthSessionContext', () => ({
  useAuthSession: () => useAuthSessionMock(),
}))

vi.mock('../../context/BookingContext', () => ({
  useBookingContext: () => useBookingContextMock(),
}))

vi.mock('../../services/manualIntakeApi', () => ({
  getManualIntakeAvailability: (...args: unknown[]) => getManualIntakeAvailabilityMock(...args),
  loadManualIntake: (...args: unknown[]) => loadManualIntakeMock(...args),
  submitManualIntake: (...args: unknown[]) => submitManualIntakeMock(...args),
}))

vi.mock('../../services/intakeEditApi', () => ({
  loadIntakeForEdit: (...args: unknown[]) => loadIntakeForEditMock(...args),
  saveIntakeEdit: (...args: unknown[]) => saveIntakeEditMock(...args),
}))

const testGlobal = globalThis as typeof globalThis & {
  IS_REACT_ACT_ENVIRONMENT?: boolean
}

testGlobal.IS_REACT_ACT_ENVIRONMENT = true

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

async function flushEffects() {
  await act(async () => {
    await Promise.resolve()
    await Promise.resolve()
  })
}

function renderPage(view: ReactNode) {
  const container = document.createElement('div')
  document.body.appendChild(container)
  const root = createRoot(container)

  act(() => {
    root.render(view)
  })

  return {
    container,
    unmount: () => {
      act(() => {
        root.unmount()
      })
      container.remove()
    },
  }
}

describe('ManualIntakePage', () => {
  beforeEach(() => {
    useAuthSessionMock.mockReturnValue({
      session: { accessToken: 'token' },
      profileSnapshot: {
        email: 'patient@propeliq.dev',
        firstName: 'Sarah',
        lastName: 'Johnson',
      },
    })

    useBookingContextMock.mockReturnValue({
      appointmentSummaries: [buildAppointment({ appointmentId: 'appointment-1' })],
    })

    loadIntakeForEditMock.mockResolvedValue({
      ok: true,
      data: { hasExistingRecord: false },
    })

    loadManualIntakeMock.mockResolvedValue({
      ok: true,
      data: {
        data: {
          medicalHistory: 'Asthma',
          medications: '',
          allergies: 'Peanuts',
          symptoms: 'Headache',
          vitals: '',
        },
        availability: {
          activeMode: 'manual',
          isAiAvailable: false,
          message: 'AI assistant is temporarily unavailable.',
          fallbackCta: 'Use Manual Form',
        },
      },
    })

    submitManualIntakeMock.mockResolvedValue({
      ok: true,
      data: {
        intakeId: 'intake-1',
        source: 'Manual',
        isConfirmedByPatient: true,
        submittedAt: '2026-01-22T09:00:00.000Z',
        lastEditedAt: '2026-01-22T09:00:00.000Z',
        isEditMode: false,
      },
    })

    getManualIntakeAvailabilityMock.mockResolvedValue({
      ok: true,
      data: {
        activeMode: 'manual',
        isAiAvailable: false,
        message: 'AI assistant is temporarily unavailable.',
        fallbackCta: 'Use Manual Form',
      },
    })

    saveIntakeEditMock.mockResolvedValue({ ok: true, data: { intakeId: 'intake-1', lastEditedAt: '', message: 'ok' } })
  })

  afterEach(() => {
    vi.clearAllMocks()
  })

  it('blocks submit locally and shows the medications validation error before calling the API', async () => {
    const view = renderPage(
      <MemoryRouter initialEntries={['/patient/intake/appointment-1/manual']}>
        <Routes>
          <Route path="/patient/intake/:appointmentId/manual" element={<ManualIntakePage />} />
        </Routes>
      </MemoryRouter>,
    )

    await flushEffects()

    const submitButton = view.container.querySelector('button[type="submit"]')
    if (!(submitButton instanceof HTMLButtonElement)) {
      throw new Error('Submit button not found')
    }

    await act(async () => {
      submitButton.click()
    })

    expect(submitManualIntakeMock).not.toHaveBeenCalled()
    expect(view.container.textContent).toContain('Current medications are required.')

    view.unmount()
  })
})