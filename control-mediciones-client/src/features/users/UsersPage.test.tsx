import { MantineProvider } from '@mantine/core'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { cleanup, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { FeedbackProvider } from '../notifications/FeedbackProvider'
import { UsersPage } from './UsersPage'
import { usersApi, type UserSummary } from './usersApi'

const supervisor: UserSummary = {
  id: 'user-1',
  email: 'supervisor@example.com',
  displayName: 'Supervisión de obra',
  roles: ['Supervisor'],
}

describe('UsersPage', () => {
  afterEach(() => {
    cleanup()
    vi.restoreAllMocks()
  })

  it('lists users and their assigned roles', async () => {
    vi.spyOn(usersApi, 'list').mockResolvedValue([supervisor])

    renderUsersPage()

    expect(await screen.findByText('Supervisión de obra')).toBeInTheDocument()
    expect(screen.getByText('supervisor@example.com')).toBeInTheDocument()
    expect(screen.getByText('Supervisor')).toBeInTheDocument()
  })

  it('does not present a load failure as an empty user list', async () => {
    vi.spyOn(usersApi, 'list').mockRejectedValue(new Error('API no disponible'))

    renderUsersPage()

    expect(await screen.findByRole('alert')).toHaveTextContent('No se pudo cargar la lista de usuarios.')
    expect(screen.queryByRole('heading', { name: 'Aún no hay usuarios' })).not.toBeInTheDocument()
  })

  it('creates a supervisor account and confirms success', async () => {
    vi.spyOn(usersApi, 'list').mockResolvedValue([])
    const createUser = vi.spyOn(usersApi, 'create').mockResolvedValue(supervisor)
    const user = userEvent.setup()

    renderUsersPage()
    await user.click(await screen.findByRole('button', { name: 'Nuevo usuario' }))
    await user.type(await screen.findByRole('textbox', { name: /Nombre/ }), supervisor.displayName)
    await user.type(screen.getByRole('textbox', { name: /Correo electrónico/ }), supervisor.email)
    await user.type(screen.getByLabelText(/Contraseña inicial/), 'Strong-test-2026!')
    await user.click(screen.getByRole('button', { name: 'Crear usuario' }))

    await waitFor(() => expect(createUser.mock.calls[0]?.[0]).toEqual({
      displayName: supervisor.displayName,
      email: supervisor.email,
      password: 'Strong-test-2026!',
      role: 'Supervisor',
    }))
    expect(await screen.findByRole('status')).toHaveTextContent('Usuario creado correctamente.')
  })
})

function renderUsersPage() {
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })

  return render(
    <MantineProvider>
      <FeedbackProvider>
        <QueryClientProvider client={queryClient}>
          <UsersPage />
        </QueryClientProvider>
      </FeedbackProvider>
    </MantineProvider>,
  )
}