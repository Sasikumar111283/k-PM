/* @vitest-environment jsdom */

import { afterEach, describe, expect, it, vi } from 'vitest'
import { submitManualIntake } from './manualIntakeApi'

describe('manualIntakeApi', () => {
  afterEach(() => {
    vi.restoreAllMocks()
  })

  it('normalizes ValidationProblemDetails field dictionaries into validationErrors', async () => {
    const fetchSpy = vi
      .spyOn(globalThis, 'fetch')
      .mockResolvedValue(
        new Response(
          JSON.stringify({
            title: 'One or more validation errors occurred.',
            status: 400,
            errors: {
              Medications: [
                'Current medications are required.',
                'Medications must be at least 5 characters.',
              ],
            },
          }),
          {
            status: 400,
            headers: { 'Content-Type': 'application/json' },
          },
        ),
      )

    const result = await submitManualIntake('token', 'appointment-1', {
      medicalHistory: 'History',
      medications: '',
      allergies: 'Peanuts',
      symptoms: 'Headache',
      vitals: '',
    })

    expect(fetchSpy).toHaveBeenCalledOnce()
    expect(result.ok).toBe(false)
    if (result.ok) {
      throw new Error('Expected submitManualIntake to fail')
    }

    expect(result.error.message).toBe('One or more validation errors occurred.')
    expect(result.error.validationErrors).toEqual([
      {
        code: 'VALIDATION_ERROR',
        field: 'medications',
        message: 'Current medications are required.',
      },
      {
        code: 'VALIDATION_ERROR',
        field: 'medications',
        message: 'Medications must be at least 5 characters.',
      },
    ])
  })
})