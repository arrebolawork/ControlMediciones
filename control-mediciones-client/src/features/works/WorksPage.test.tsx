import { MantineProvider } from '@mantine/core'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { cleanup, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import type { AuthSession } from '../../lib/api'
import type { ObraDto, PagedResult } from './types'
import { WorksPage } from './WorksPage'
import { worksApi } from './worksApi'
import { normativaApi } from '../normativa/normativaApi'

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

  it('lets a manager configure the structure, preview it and submit it once', async () => {
    const user = userEvent.setup()
    vi.spyOn(worksApi, 'list').mockResolvedValue({
      items: [], page: 1, pageSize: 12, totalCount: 0, totalPages: 0,
    })
    vi.spyOn(normativaApi, 'listTiposHabitacion').mockResolvedValue([
      { id: 'room-type-1', codigo: 'DORM', nombre: 'Dormitorio', activo: true },
    ])
    const preview = vi.spyOn(worksApi, 'previewStructure').mockImplementation(async (input) => ({
      fechaNormativa: '2026-06-01',
      versionNormativaCodigo: 'RITE-2026',
      portalCount: input.portales.length,
      escaleraCount: input.portales.reduce((total, portal) => total + portal.escaleras.length, 0),
      plantaCount: input.portales.reduce((total, portal) => total
        + portal.escaleras.reduce((stairTotal, stair) => stairTotal + stair.plantas.length, 0), 0),
      manoCount: input.portales.reduce((total, portal) => total
        + portal.escaleras.reduce((stairTotal, stair) => stairTotal
          + stair.plantas.reduce((floorTotal, floor) => floorTotal + floor.manos.length, 0), 0), 0),
      viviendaCount: input.portales.reduce((total, portal) => total
        + portal.escaleras.reduce((stairTotal, stair) => stairTotal
          + stair.plantas.reduce((floorTotal, floor) => floorTotal + floor.manos.length, 0), 0), 0),
      habitacionCount: input.portales.reduce((total, portal) => total
        + portal.escaleras.reduce((stairTotal, stair) => stairTotal
          + stair.plantas.reduce((floorTotal, floor) => floorTotal
            + floor.manos.reduce((handTotal, hand) => handTotal
              + hand.habitaciones.reduce((roomTotal, room) => roomTotal + room.cantidad, 0), 0), 0), 0), 0),
      puntosMedicionEstimados: 14,
      estimacionDisponible: true,
    }))
    const create = vi.spyOn(worksApi, 'createWithStructure').mockResolvedValue(obra)

    renderWorksPage(administrator)
    await user.click(await screen.findByRole('button', { name: 'Nueva obra' }))
    await user.type(await screen.findByLabelText(/Nombre de la obra/), 'Obra estructurada')
    await waitFor(() => expect(preview).toHaveBeenCalled())
    await user.click(screen.getByRole('button', { name: 'Añadir portal' }))
    await user.click(screen.getAllByRole('button', { name: 'Añadir escalera' })[0])
    await user.click(screen.getAllByRole('button', { name: 'Añadir planta' })[0])
    await user.click(screen.getAllByRole('button', { name: 'Añadir mano' })[0])
    await waitFor(() => {
      const latestPreview = preview.mock.calls.at(-1)?.[0]
      expect(latestPreview?.portales).toHaveLength(2)
      expect(latestPreview?.portales.reduce((total, portal) => total + portal.escaleras.length, 0)).toBe(3)
      expect(latestPreview?.portales.reduce((total, portal) => total
        + portal.escaleras.reduce((stairTotal, stair) => stairTotal + stair.plantas.length, 0), 0)).toBe(4)
    })
    await user.click(screen.getAllByRole('button', { name: 'Quitar mano' })[1])
    await user.click(screen.getAllByRole('button', { name: 'Quitar planta' })[1])
    await user.click(screen.getAllByRole('button', { name: 'Quitar escalera' })[1])
    await user.click(screen.getAllByRole('button', { name: 'Quitar portal' })[1])
    await waitFor(() => {
      const latestPreview = preview.mock.calls.at(-1)?.[0]
      expect(latestPreview?.portales).toHaveLength(1)
      expect(latestPreview?.portales[0].escaleras).toHaveLength(1)
      expect(latestPreview?.portales[0].escaleras[0].plantas).toHaveLength(1)
    })
    await waitFor(() => expect(screen.getByRole('button', { name: 'Crear obra y viviendas' })).toBeEnabled())
    await user.click(screen.getByRole('button', { name: 'Crear obra y viviendas' }))

    await waitFor(() => expect(create).toHaveBeenCalledTimes(1))
    const submitted = create.mock.calls[0][0]
    expect(submitted.nombre).toBe('Obra estructurada')
    expect(submitted.portales).toHaveLength(1)
    expect(submitted.portales[0].escaleras).toHaveLength(1)
    expect(submitted.portales[0].escaleras[0].plantas[0].manos).toHaveLength(1)
    expect(submitted.portales[0].escaleras[0].plantas[0].manos[0].habitaciones).toEqual([
      { tipoHabitacionId: 'room-type-1', cantidad: 1 },
    ])
  }, 15000)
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