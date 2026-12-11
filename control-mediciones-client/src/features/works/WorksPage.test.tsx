import { MantineProvider } from '@mantine/core'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { cleanup, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import type { AuthSession } from '../../lib/api'
import type { ObraDto, PagedResult } from './types'
import { WorksPage } from './WorksPage'
import { worksApi } from './worksApi'

const obra: ObraDto = {
  id: 'obra-1',
  nombre: 'Reforma Norte',
  cliente: 'Acme',
  direccion: 'Calle Mayor 10',
  fechaInicio: '2026-01-01',
  fechaLimiteEntrega: '2026-12-31',
  estado: 'EnCurso',
  observaciones: null,
  portalCount: 2,
  viviendaCount: 24,
}

const administrator: AuthSession = {
  id: 'user-1',
  email: 'admin@example.com',
  displayName: 'Administración',
  roles: ['Administrador'],
}

describe('WorksPage', () => {
  afterEach(() => {
    cleanup()
    vi.restoreAllMocks()
  })

  it('shows obra details and management actions to an administrator', async () => {
    vi.spyOn(worksApi, 'list').mockResolvedValue({
      items: [obra], page: 1, pageSize: 12, totalCount: 1, totalPages: 1,
    })

    renderWorksPage(administrator)

    expect(await screen.findByRole('link', { name: 'Reforma Norte' })).toHaveAttribute('href', '/obras/obra-1')
    expect(screen.getByText('Acme')).toBeInTheDocument()
    expect(screen.getByLabelText('2 portales')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Nueva obra' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Editar' })).toBeInTheDocument()
  })

  it('does not expose write actions to a read-only user', async () => {
    vi.spyOn(worksApi, 'list').mockResolvedValue({
      items: [obra], page: 1, pageSize: 12, totalCount: 1, totalPages: 1,
    })

    renderWorksPage({ ...administrator, roles: ['Consulta'] })

    expect(await screen.findByRole('link', { name: 'Reforma Norte' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Nueva obra' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Editar' })).not.toBeInTheDocument()
  })

  it('shows an explicit empty state when no works exist', async () => {
    vi.spyOn(worksApi, 'list').mockResolvedValue({
      items: [], page: 1, pageSize: 12, totalCount: 0, totalPages: 0,
    } satisfies PagedResult<ObraDto>)

    renderWorksPage(administrator)

    expect(await screen.findByRole('heading', { name: 'Aún no hay obras' })).toBeInTheDocument()
  })
})

function renderWorksPage(session: AuthSession) {
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })

  return render(
    <MantineProvider>
      <QueryClientProvider client={queryClient}>
        <MemoryRouter>
          <WorksPage session={session} />
        </MemoryRouter>
      </QueryClientProvider>
    </MantineProvider>,
  )
}