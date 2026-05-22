/* @vitest-environment jsdom */

import { act } from 'react'
import { createRoot } from 'react-dom/client'
import { afterEach, describe, expect, it } from 'vitest'
import { useProfileFormState } from './useProfileFormState'

type HookSnapshot = ReturnType<typeof useProfileFormState>

let latestSnapshot: HookSnapshot | null = null
const mountedContainers: HTMLDivElement[] = []

function HookHarness(): null {
  latestSnapshot = useProfileFormState()
  return null
}

function getSnapshot(): HookSnapshot {
  if (!latestSnapshot) {
    throw new Error('Hook snapshot is not available')
  }

  return latestSnapshot
}

describe('useProfileFormState', () => {
  afterEach(() => {
    latestSnapshot = null
    mountedContainers.splice(0).forEach((container) => {
      container.remove()
    })
  })

  it('keeps mutator callback references stable across value-only updates', () => {
    const container = document.createElement('div')
    document.body.appendChild(container)
    mountedContainers.push(container)

    const root = createRoot(container)

    act(() => {
      root.render(<HookHarness />)
    })

    const initialSnapshot = getSnapshot()
    const initialSetFieldValue = initialSnapshot.setFieldValue
    const initialReplaceWithProfile = initialSnapshot.replaceWithProfile

    act(() => {
      getSnapshot().setFieldValue('firstName', 'Alice')
    })

    const afterFirstNameChange = getSnapshot()

    expect(afterFirstNameChange.values.firstName).toBe('Alice')
    expect(afterFirstNameChange.hasChanges).toBe(true)
    expect(afterFirstNameChange.setFieldValue).toBe(initialSetFieldValue)
    expect(afterFirstNameChange.replaceWithProfile).toBe(initialReplaceWithProfile)

    act(() => {
      getSnapshot().setFieldValue('lastName', 'Walker')
    })

    const afterLastNameChange = getSnapshot()

    expect(afterLastNameChange.values.lastName).toBe('Walker')
    expect(afterLastNameChange.setFieldValue).toBe(initialSetFieldValue)
    expect(afterLastNameChange.replaceWithProfile).toBe(initialReplaceWithProfile)

    act(() => {
      root.unmount()
    })
  })

  it('restores draft values to baseline on resetToBaseline', () => {
    const container = document.createElement('div')
    document.body.appendChild(container)
    mountedContainers.push(container)

    const root = createRoot(container)

    act(() => {
      root.render(<HookHarness />)
    })

    act(() => {
      getSnapshot().replaceWithProfile({
        email: 'patient@example.com',
        firstName: 'Patient',
        lastName: 'User',
        dateOfBirth: null,
        phoneNumber: null,
        biologicalSex: null,
        address: null,
        insuranceProviderName: null,
        insuranceMemberId: null,
        emailRemindersEnabled: true,
        smsRemindersEnabled: false,
      })
    })

    act(() => {
      getSnapshot().setFieldValue('firstName', 'Edited')
    })

    expect(getSnapshot().values.firstName).toBe('Edited')

    act(() => {
      getSnapshot().resetToBaseline()
    })

    expect(getSnapshot().values.firstName).toBe('Patient')
    expect(getSnapshot().hasChanges).toBe(false)

    act(() => {
      root.unmount()
    })
  })
})
