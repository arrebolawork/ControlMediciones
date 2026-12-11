import { MantineProvider } from '@mantine/core'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { LoginPage } from './LoginPage'

describe('LoginPage', () => {
  it('shows field validation errors before sending a request', async () => {
    const fetchSpy = vi.spyOn(globalThis, 'fetch')
    const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })

    render(
      <MantineProvider>
        <QueryClientProvider client={queryClient}>
          <MemoryRouter>
            <LoginPage />
          </MemoryRouter>
        </QueryClientProvider>
      </MantineProvider>,
    )

    fireEvent.change(screen.getByRole('textbox', { name: /Correo electrónico/ }), { target: { value: 'no-es-email' } })
    fireEvent.click(screen.getByRole('button', { name: 'Entrar' }))

    expect(await screen.findByText('Introduce un correo electrónico válido.')).toBeInTheDocument()
    expect(fetchSpy).not.toHaveBeenCalled()
  })
})