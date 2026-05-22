/* @vitest-environment jsdom */

import { act } from 'react'
import { createRoot } from 'react-dom/client'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import PrimaryNav from './PrimaryNav'
import type { UserRole } from '../../types/authSession'

const signOutSpy = vi.fn()
const mountedContainers: HTMLDivElement[] = []
const testGlobal = globalThis as typeof globalThis & {
  IS_REACT_ACT_ENVIRONMENT?: boolean
}

testGlobal.IS_REACT_ACT_ENVIRONMENT = true

vi.mock('../../context/AuthSessionContext', () => ({
  useAuthSession: () => ({
    signOut: signOutSpy,
  }),
}))

vi.mock('../../context/NotificationContext', () => ({
  useNotificationContext: () => ({
    unreadCount: 0,
  }),
}))

function getNavLabels(role: UserRole): string[] {
  const container = document.createElement('div')
  document.body.appendChild(container)
  mountedContainers.push(container)

  const root = createRoot(container)

  act(() => {
    root.render(
      <MemoryRouter future={{ v7_startTransition: true, v7_relativeSplatPath: true }}>
        <PrimaryNav role={role} />
      </MemoryRouter>,
    )
  })

  const labels = Array.from(container.querySelectorAll('.primary-nav-link'))
    .map((link) => link.querySelector('.primary-nav-link-label')?.textContent?.trim() ?? '')
    .filter((label) => label.length > 0)

  act(() => {
    root.unmount()
  })

  return labels
}

function getHealthIntakeLinkClass(role: UserRole, currentPath: string): string {
  const container = document.createElement('div')
  document.body.appendChild(container)
  mountedContainers.push(container)

  const root = createRoot(container)

  act(() => {
    root.render(
      <MemoryRouter
        initialEntries={[currentPath]}
        future={{ v7_startTransition: true, v7_relativeSplatPath: true }}
      >
        <PrimaryNav role={role} />
      </MemoryRouter>,
    )
  })

  const links = Array.from(container.querySelectorAll('.primary-nav-link'))
  const target = links.find((link) => link.textContent?.includes('Health Intake'))
  const className = target?.getAttribute('class') ?? ''

  act(() => {
    root.unmount()
  })

  return className
}

describe('PrimaryNav', () => {
  beforeEach(() => {
    signOutSpy.mockReset()
  })

  afterEach(() => {
    mountedContainers.splice(0).forEach((container) => {
      container.remove()
    })
  })

  it('renders patient navigation in the expected wireframe order', () => {
    expect(getNavLabels('Patient')).toEqual([
      'Dashboard',
      'Book Appointment',
      'My Appointments',
      'Health Intake',
      'Documents',
      'My Profile',
    ])
  })

  it('keeps the shared documents link in the staff navigation sequence', () => {
    expect(getNavLabels('Staff')).toEqual([
      'Documents',
      'Staff Dashboard',
      'Walk-in Booking',
      'Same-Day Queue',
      'Reminder Configuration',
    ])
  })

  it('keeps the admin navigation sequence unchanged', () => {
    expect(getNavLabels('Admin')).toEqual([
      'User Management',
      'Reminder Configuration',
      'Audit Log',
      'AI Report',
    ])
  })

  it('marks Health Intake as active on appointment-scoped intake routes', () => {
    const className = getHealthIntakeLinkClass('Patient', '/patient/intake/appointment-123')
    expect(className).toContain('primary-nav-link-active')
  })
})