/* @vitest-environment jsdom */

import { act } from 'react'
import { createRoot } from 'react-dom/client'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import CodeVerificationPage from './CodeVerificationPage'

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
  }),
}))

vi.mock('../../state/systemHealthStore', () => ({
  useSystemHealth: () => ({
    showAiUnavailableBanner: false,
  }),
}))

vi.mock('../../services/clinicalCodeSuggestionApi', () => ({
  getCodeSuggestionReviewCards: vi.fn(),
  getCodeSuggestionFullSnippet: vi.fn(),
  reviewCodeSuggestion: vi.fn(),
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
          <Route path="/staff/code-verification" element={<CodeVerificationPage />} />
          <Route
            path="/staff/patients/:patientId/code-verification"
            element={<CodeVerificationPage />}
          />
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

describe('CodeVerificationPage Figma parity fallback', () => {
  beforeEach(() => {
    window.sessionStorage.clear()
  })

  afterEach(() => {
    mountedContainers.splice(0).forEach((container) => {
      container.remove()
    })
  })

  it('renders SCR-018 default copy for generic route access', () => {
    const { container, unmount } = renderAtPath('/staff/code-verification')

    const text = container.textContent ?? ''

    expect(text).toContain('Code Verification — Sarah Johnson')
    expect(text).toContain('Provider')
    expect(text).toContain('MC')
    expect(text).toContain('AI Code Suggestions')
    expect(text).toContain('3 of 5 reviewed')
    expect(text).toContain('Session agreement rate')
    expect(text).toContain('60%')
    expect(text).toContain('CPT codes')
    expect(text).not.toContain('Patient context required')

    unmount()
  })
})
