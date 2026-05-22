/* @vitest-environment jsdom */

import { act } from 'react'
import { createRoot } from 'react-dom/client'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import WalkInBookingPage, { generateCompliantTemporaryPassword } from './WalkInBookingPage'

const {
  requestQueueRefreshMock,
  createWalkInBookingMock,
  searchWalkInPatientMatchesMock,
} = vi.hoisted(() => ({
  requestQueueRefreshMock: vi.fn(),
  createWalkInBookingMock: vi.fn(),
  searchWalkInPatientMatchesMock: vi.fn(),
}))

const mountedContainers: HTMLDivElement[] = []
const testGlobal = globalThis as typeof globalThis & {
  IS_REACT_ACT_ENVIRONMENT?: boolean
}

testGlobal.IS_REACT_ACT_ENVIRONMENT = true

vi.mock('../../context/AuthSessionContext', () => ({
  useAuthSession: () => ({
    session: {
      accessToken: 'test-token',
      role: 'Staff',
    },
    sessionTimeout: {
      staySignedIn: vi.fn().mockResolvedValue(undefined),
    },
    signOut: vi.fn(),
  }),
}))

vi.mock('../../context/StaffQueueContext', () => ({
  useStaffQueue: () => ({
    requestQueueRefresh: requestQueueRefreshMock,
  }),
}))

vi.mock('../../services/walkInBookingApi', () => ({
  createWalkInBooking: createWalkInBookingMock,
  searchWalkInPatientMatches: searchWalkInPatientMatchesMock,
}))

function renderAtPath(path: string): { container: HTMLDivElement; unmount: () => void } {
  const container = document.createElement('div')
  document.body.appendChild(container)
  mountedContainers.push(container)

  const root = createRoot(container)

  act(() => {
    root.render(
      <MemoryRouter initialEntries={[path]}>
        <Routes>
          <Route path="/staff/walkin-booking" element={<WalkInBookingPage />} />
        </Routes>
      </MemoryRouter>,
    )
  })

  return {
    container,
    unmount: () => {
      act(() => {
        root.unmount()
      })
    },
  }
}

describe('WalkInBookingPage Figma parity', () => {
  beforeEach(() => {
    window.sessionStorage.clear()
    requestQueueRefreshMock.mockReset()
    createWalkInBookingMock.mockReset()
    searchWalkInPatientMatchesMock.mockReset()
  })

  afterEach(() => {
    mountedContainers.splice(0).forEach((container) => {
      container.remove()
    })
  })

  it('renders SCR-014 wireframe copy and section order', () => {
    const { container, unmount } = renderAtPath('/staff/walkin-booking')

    const text = container.textContent ?? ''

    expect(text).toContain('Walk-in Booking')
    expect(text).toContain('Register a patient and book a same-day slot.')
    expect(text).toContain('Patient lookup')
    expect(text).toContain('Search existing patient')
    expect(text).toContain('Leave blank to create a new patient record.')
    expect(text).toContain('Appointment details')
    expect(text).toContain('Staff notes')
    expect(text).toContain('Insurance')
    expect(text).toContain('Confirm walk-in')
    expect(text).not.toContain('link-or-create patient handling')
    expect(text).not.toContain('Queue-only mode')
    expect(text).not.toContain('Optional patient account')

    unmount()
  })

  it('generates an identity-compliant temporary account password', () => {
    const password = generateCompliantTemporaryPassword()

    expect(password.length).toBeGreaterThanOrEqual(8)
    expect(password).toMatch(/[A-Z]/)
    expect(password).toMatch(/[a-z]/)
    expect(password).toMatch(/[0-9]/)
    expect(password).toMatch(/[^A-Za-z0-9]/)
  })

})
