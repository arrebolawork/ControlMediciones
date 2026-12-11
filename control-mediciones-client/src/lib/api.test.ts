import { afterEach, describe, expect, it, vi } from 'vitest'

describe('apiRequest', () => {
  afterEach(() => {
    vi.restoreAllMocks()
  })

  it('fetches a fresh CSRF token after the authenticated identity changes', async () => {
    vi.resetModules()
    const { apiRequest } = await import('./api')
    const fetchSpy = vi.spyOn(globalThis, 'fetch')
      .mockResolvedValueOnce(new Response(JSON.stringify({ token: 'anonymous-token' }), {
        headers: { 'Content-Type': 'application/json' },
      }))
      .mockResolvedValueOnce(new Response(JSON.stringify({ id: 'user-1' }), {
        headers: { 'Content-Type': 'application/json' },
      }))
      .mockResolvedValueOnce(new Response(JSON.stringify({ token: 'authenticated-token' }), {
        headers: { 'Content-Type': 'application/json' },
      }))
      .mockResolvedValueOnce(new Response(null, { status: 204 }))

    await apiRequest('/api/auth/login', { method: 'POST', body: '{}' })
    await apiRequest('/api/auth/logout', { method: 'POST' })

    expect(fetchSpy.mock.calls.map(([url]) => url)).toEqual([
      '/api/auth/csrf',
      '/api/auth/login',
      '/api/auth/csrf',
      '/api/auth/logout',
    ])
    const logoutHeaders = new Headers(fetchSpy.mock.calls[3]?.[1]?.headers)
    expect(logoutHeaders.get('X-CSRF-TOKEN')).toBe('authenticated-token')
  })

  it('sends cookies and the CSRF token and reads problem-details errors', async () => {
    vi.resetModules()
    const { apiRequest } = await import('./api')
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