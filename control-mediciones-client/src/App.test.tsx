import { cleanup, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import App from './App'

describe('App authentication flow', () => {
  afterEach(() => {
    cleanup()
    vi.restoreAllMocks()
    window.history.replaceState(null, '', '/')
  })

  it('renews CSRF after login and closes the session when signing out', async () => {
    const session = {
      id: 'user-1',
      email: 'admin@example.com',
      displayName: 'Administración',
      roles: ['Administrador'],
    }
    let authenticated = false
    const fetchSpy = vi.spyOn(globalThis, 'fetch').mockImplementation(async input => {
      const path = new URL(String(input), window.location.origin).pathname
      if (path === '/api/auth/me') {
        return authenticated
          ? jsonResponse(session)
          : new Response(null, { status: 401 })
      }
      if (path === '/api/auth/csrf') {
        return jsonResponse({ token: authenticated ? 'authenticated-token' : 'anonymous-token' })
      }
      if (path === '/api/auth/login') {
        authenticated = true
        return jsonResponse(session)
      }
      if (path === '/api/auth/logout') {
        authenticated = false
        return new Response(null, { status: 204 })
      }
      if (path === '/api/notificaciones/no-leidas/count') {
        return jsonResponse({ count: 0 })
      }
      return new Response(null, { status: 404 })
    })
    window.history.replaceState(null, '', '/inspecciones')
    const user = userEvent.setup()

    render(<App />)

    await user.type(await screen.findByRole('textbox', { name: 'Correo electrónico' }), 'admin@example.com')
    await user.type(screen.getByLabelText(/Contraseña/), 'Temporary-password-2026!')
    await user.click(screen.getByRole('button', { name: 'Entrar' }))
    await screen.findByRole('button', { name: 'Salir' })
    await user.click(screen.getByRole('button', { name: 'Salir' }))

    expect(await screen.findByRole('heading', { name: 'Iniciar sesión' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Salir' })).not.toBeInTheDocument()

    const logoutCall = fetchSpy.mock.calls.find(([input]) =>
      new URL(String(input), window.location.origin).pathname === '/api/auth/logout')
    expect(new Headers(logoutCall?.[1]?.headers).get('X-CSRF-TOKEN')).toBe('authenticated-token')
  })
})

function jsonResponse(body: unknown): Response {
  return new Response(JSON.stringify(body), { headers: { 'Content-Type': 'application/json' } })
}