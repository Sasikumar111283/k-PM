/* @vitest-environment jsdom */

import { afterEach, describe, expect, it, vi } from 'vitest'
import { loadIntakeForEdit, saveIntakeEdit } from './intakeEditApi'

describe('intakeEditApi', () => {
  afterEach(() => {
    vi.restoreAllMocks()
  })

  it('calls load endpoint with /api/v1 prefix', async () => {
    const fetchSpy = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(
        JSON.stringify({
          hasExistingRecord: false,
        }),
        {
          status: 200,
          headers: { 'Content-Type': 'application/json' },
        },
      ),
    )

    const result = await loadIntakeForEdit('token', 'appointment-1')

    expect(fetchSpy).toHaveBeenCalledOnce()
    expect(fetchSpy).toHaveBeenCalledWith(
      '/api/v1/intake-edit/appointment-1',
      expect.objectContaining({ method: 'GET' }),
    )
    expect(result.ok).toBe(true)
  })

  it('calls save endpoint with /api/v1 prefix', async () => {
    const fetchSpy = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(
        JSON.stringify({
          intakeId: 'intake-1',
          lastEditedAt: '2026-01-22T09:30:00.000Z',
          message: 'Updated',
        }),
        {
          status: 200,
          headers: { 'Content-Type': 'application/json' },
        },
      ),
    )

    const result = await saveIntakeEdit('token', 'appointment-1', {
      medicalHistory: 'Hypertension',
      medications: 'General',
      allergies: 'Penicillin',
      vitals: null,
    })

    expect(fetchSpy).toHaveBeenCalledOnce()
    expect(fetchSpy).toHaveBeenCalledWith(
      '/api/v1/intake-edit/appointment-1',
      expect.objectContaining({ method: 'PUT' }),
    )
    expect(result.ok).toBe(true)
  })
})
