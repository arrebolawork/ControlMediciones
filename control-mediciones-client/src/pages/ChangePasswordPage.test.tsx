import { MantineProvider } from '@mantine/core'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { cleanup, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import * as api from '../lib/api'
import { ChangePasswordPage } from './ChangePasswordPage'

describe('ChangePasswordPage', () => {
  afterEach(() => {
    cleanup()
    vi.restoreAllMocks()
  })

  it('changes the password after validating confirmation', async () => {
    const changePassword = vi.spyOn(api, 'apiRequest').mockResolvedValue(undefined as never)
    const user = userEvent.setup()

    renderChangePasswordPage()

    await user.type(screen.getByLabelText(/Contraseña actual/), 'Current-test-2026!')
    await user.type(screen.getByLabelText(/Nueva contraseña/), 'New-password-2026!')
    await user.type(screen.getByLabelText(/Confirmar nueva contraseña/), 'New-password-2026!')
    await user.click(screen.getByRole('button', { name: 'Guardar contraseña' }))

    await waitFor(() => expect(changePassword).toHaveBeenCalledWith('/api/auth/change-password', {
      method: 'POST',
      body: JSON.stringify({
        currentPassword: 'Current-test-2026!',
        newPassword: 'New-password-2026!',
      }),
    }))
    expect(await screen.findByRole('status')).toHaveTextContent('La contraseña se cambió correctamente.')
  })

  it('rejects mismatched new passwords without calling the API', async () => {
    const changePassword = vi.spyOn(api, 'apiRequest').mockResolvedValue(undefined as never)
    const user = userEvent.setup()

    renderChangePasswordPage()

    await user.type(screen.getByLabelText(/Contraseña actual/), 'Current-test-2026!')
    await user.type(screen.getByLabelText(/Nueva contraseña/), 'New-password-2026!')
    await user.type(screen.getByLabelText(/Confirmar nueva contraseña/), 'Other-password-2026!')
    await user.click(screen.getByRole('button', { name: 'Guardar contraseña' }))

    expect(await screen.findByText('Las contraseñas nuevas no coinciden.')).toBeInTheDocument()
    expect(changePassword).not.toHaveBeenCalled()
  })
})

function renderChangePasswordPage() {
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })

  return render(
    <MantineProvider>
      <QueryClientProvider client={queryClient}>
        <ChangePasswordPage />
      </QueryClientProvider>
    </MantineProvider>,
  )
}