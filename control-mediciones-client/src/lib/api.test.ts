import { afterEach, describe, expect, it, vi } from 'vitest'
import { apiRequest } from './api'

describe('apiRequest', () => {
  afterEach(() => {
    vi.restoreAllMocks()
  })

  it('sends cookies and the CSRF token and reads problem-details errors', async () => {
    const fetchSpy = vi.spyOn(globalThis, 'fetch')
      .mockResolvedValueOnce(new Response(JSON.stringify({ token: 'csrf-token' }), {
        headers: { 'Content-Type': 'application/json' },
      }))
      .mockResolvedValueOnce(new Response(JSON.stringify({ title: 'Acceso denegado.' }), {
        status: 401,
        headers: { 'Content-Type': 'application/problem+json' },
      }))

    await expect(apiRequest('/api/protected', { method: 'POST', body: '{}' }))
      .rejects.toMatchObject({ message: 'Acceso denegado.', status: 401 })

    const requestOptions = fetchSpy.mock.calls[1]?.[1]
    const requestHeaders = new Headers(requestOptions?.headers)
    expect(requestOptions?.credentials).toBe('include')
    expect(requestHeaders.get('X-CSRF-TOKEN')).toBe('csrf-token')
  })
})