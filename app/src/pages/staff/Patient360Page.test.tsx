/* @vitest-environment jsdom */

import { act } from 'react'
import { createRoot } from 'react-dom/client'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { afterEach, describe, expect, it } from 'vitest'
import Patient360Page from './Patient360Page'

const mountedContainers: HTMLDivElement[] = []
const testGlobal = globalThis as typeof globalThis & {
  IS_REACT_ACT_ENVIRONMENT?: boolean
}

testGlobal.IS_REACT_ACT_ENVIRONMENT = true

function renderAtPath(path: string): { container: HTMLDivElement; unmount: () => void } {
  const container = document.createElement('div')
  document.body.appendChild(container)
  mountedContainers.push(container)

  const root = createRoot(container)

  act(() => {
    root.render(
      <MemoryRouter initialEntries={[path]}>
        <Routes>
          <Route path="/staff/patients/:patientId/360" element={<Patient360Page />} />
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

afterEach(() => {
  mountedContainers.splice(0).forEach((container) => {
    container.remove()
  })
})

describe('Patient360Page strict parity content', () => {
  it('renders only the required Patient 360 detail contract labels', () => {
    const { container, unmount } = renderAtPath('/staff/patients/PAT-0000123/360')

    const text = container.textContent ?? ''

    expect(text).toContain('← Back')
    expect(text).toContain('Patient 360° — Sarah Johnson')
    expect(text).toContain('✓ Code Verification')
    expect(text).toContain('Provider')
    expect(text).toContain('MC')
    expect(text).toContain('PAT-0000123 · DOB Apr 15, 1990 (35 yrs) · Female')
    expect(text).toContain('BCBS BCB123456789')
    expect(text).toContain('Vitals')
    expect(text).toContain('Medications')
    expect(text).toContain('Diagnoses')
    expect(text).toContain('Allergies')
    expect(text).toContain('Blood Pressure')
    expect(text).toContain('118/76')
    expect(text).toContain('🤖 = AI-extracted from documents · ✓ = Staff-confirmed · ⏳ = Pending review')

    unmount()
  })
})
