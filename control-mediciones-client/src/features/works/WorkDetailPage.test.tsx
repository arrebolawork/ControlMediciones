import { MantineProvider } from '@mantine/core'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { cleanup, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import type { AuthSession } from '../../lib/api'
import { reportingApi } from '../reporting/reportingApi'
import type { ManoDto, NotaObraDto, ObraDto, PortalDto, TareaPuestaMarchaDto, ViviendaDto } from './types'
import { WorkDetailPage } from './WorkDetailPage'
import { worksApi } from './worksApi'

const obra: ObraDto = {
  id: 'obra-1',
  nombre: 'Reforma Norte',
  cliente: 'Acme',
  direccion: 'Calle Mayor 10',
  fechaInicio: null,
  fechaLimiteEntrega: null,
  estado: 'EnCurso',
  observaciones: null,
  portalCount: 1,
  viviendaCount: 1,
}

const portal: PortalDto = {
  id: 'portal-1',
  obraId: obra.id,
  obraNombre: obra.nombre,
  nombre: 'Portal A',
  observaciones: null,
  manoCount: 1,
  viviendaCount: 1,
}

const mano: ManoDto = {
  id: 'mano-1',
  portalId: portal.id,
  portalNombre: portal.nombre,
  escaleraId: 'escalera-1',
  escaleraNombre: 'Escalera 1',
  plantaId: 'planta-1',
  plantaNumero: 1,
  nombre: 'Mano derecha',
  numeroHabitacionesPredeterminado: 2,
  viviendaCount: 1,
}

const vivienda: ViviendaDto = {
  id: 'vivienda-1',
  obraId: obra.id,
  obraNombre: obra.nombre,
  portalId: portal.id,
  portalNombre: portal.nombre,
  escaleraId: 'escalera-1',
  escaleraNombre: 'Escalera 1',
  plantaId: 'planta-1',
  manoId: 'mano-1',
  manoNombre: 'Mano derecha',
  planta: 1,
  puerta: 'A',
  estado: 'Activa',
  observaciones: null,
  habitacionCount: 2,
}

const tarea: TareaPuestaMarchaDto = {
  clave: 'comprobar-filtros',
  titulo: 'Comprobar el estado de los filtros.',
  completada: false,
}

const nota: NotaObraDto = {
  id: 'nota-1',
  obraId: obra.id,
  autor: 'Ana García',
  contenido: 'Revisar el acceso al cuarto técnico.',
  fechaUtc: '2026-12-12T08:30:00Z',
}

const technician: AuthSession = {
  id: 'user-1',
  email: 'tecnico@example.com',
  displayName: 'Técnico',
  roles: ['Técnico'],
}

describe('WorkDetailPage checklist', () => {
  afterEach(() => {
    cleanup()
    vi.restoreAllMocks()
  })

  it('shows pending tasks and persists a completion', async () => {
    let completed = false
    mockWorkDetails()
    const checklistRequest = vi.spyOn(worksApi, 'getChecklistPuestaMarcha')
      .mockImplementation(async () => [{ ...tarea, completada: completed }])
    const updateRequest = vi.spyOn(worksApi, 'updateChecklistPuestaMarcha')
      .mockImplementation(async (_id, _key, value) => { completed = value })
    const user = userEvent.setup()

    renderWorkDetail(technician)
    await user.click(await screen.findByRole('button', { name: /Portal A/ }))

    expect(await screen.findAllByRole('heading', { name: 'Escalera 1' })).toHaveLength(2)
    expect(screen.getAllByRole('heading', { name: 'Planta 1' })).toHaveLength(2)

    const checkbox = await screen.findByRole('checkbox', { name: tarea.titulo })
    expect(checkbox).not.toBeChecked()
    await user.click(checkbox)

    await waitFor(() => expect(updateRequest).toHaveBeenCalledWith(vivienda.id, tarea.clave, true))
    expect(await screen.findByRole('checkbox', { name: tarea.titulo })).toBeChecked()
    expect(checklistRequest).toHaveBeenCalledTimes(2)
  })

  it('keeps the checklist read-only for a consultation user', async () => {
    mockWorkDetails()
    vi.spyOn(worksApi, 'getChecklistPuestaMarcha').mockResolvedValue([tarea])
    const updateRequest = vi.spyOn(worksApi, 'updateChecklistPuestaMarcha').mockResolvedValue()
    const user = userEvent.setup()

    renderWorkDetail({ ...technician, roles: ['Consulta'] })
    await user.click(await screen.findByRole('button', { name: /Portal A/ }))

    expect(await screen.findByRole('checkbox', { name: tarea.titulo })).toBeDisabled()
    expect(updateRequest).not.toHaveBeenCalled()
  })

  it('shows a loading state while the checklist is being fetched', async () => {
    mockWorkDetails()
    vi.spyOn(worksApi, 'getChecklistPuestaMarcha').mockImplementation(() => new Promise<TareaPuestaMarchaDto[]>(() => {}))
    const user = userEvent.setup()

    renderWorkDetail(technician)
    await user.click(await screen.findByRole('button', { name: /Portal A/ }))

    expect(await screen.findByText('Cargando checklist de puesta en marcha…')).toBeInTheDocument()
  })

  it('shows an error and allows retrying the checklist query', async () => {
    mockWorkDetails()
    vi.spyOn(worksApi, 'getChecklistPuestaMarcha')
      .mockRejectedValueOnce(new Error('No hay conexión.'))
      .mockResolvedValue([tarea])
    const user = userEvent.setup()

    renderWorkDetail(technician)
    await user.click(await screen.findByRole('button', { name: /Portal A/ }))

    expect(await screen.findByText('No hay conexión.')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Reintentar' }))

    expect(await screen.findByRole('checkbox', { name: tarea.titulo })).toBeInTheDocument()
  })

  it('shows the history and lets a consultation user add a note without editing earlier notes', async () => {
    const savedNotes = [nota]
    mockWorkDetails()
    vi.spyOn(worksApi, 'listNotas').mockImplementation(async () => [...savedNotes])
    const createNoteRequest = vi.spyOn(worksApi, 'createNota').mockImplementation(async (obraId, contenido) => {
      const created = {
        id: 'nota-2', obraId, autor: 'Consulta', contenido, fechaUtc: '2026-12-12T09:00:00Z',
      }
      savedNotes.unshift(created)
      return created
    })
    const user = userEvent.setup()

    renderWorkDetail({ ...technician, roles: ['Consulta'] })

    expect(await screen.findByText(nota.contenido)).toBeInTheDocument()
    expect(screen.getByText(/Ana García ·/)).toBeInTheDocument()
    await user.type(screen.getByRole('textbox', { name: 'Nueva nota' }), 'Avisar al encargado.')
    await user.click(screen.getByRole('button', { name: 'Guardar nota' }))

    expect(createNoteRequest).toHaveBeenCalledWith(obra.id, 'Avisar al encargado.')
    expect(await screen.findByText('Avisar al encargado.')).toBeInTheDocument()
    expect(screen.getByRole('textbox', { name: 'Nueva nota' })).toHaveValue('')
    expect(screen.getByText(nota.contenido)).toBeInTheDocument()
    expect(screen.getByText(/Consulta ·/)).toBeInTheDocument()
  })

  it('shows an explicit empty history state', async () => {
    mockWorkDetails()
    vi.spyOn(worksApi, 'listNotas').mockResolvedValue([])

    renderWorkDetail(technician)

    expect(await screen.findByText('Todavía no hay notas guardadas para esta obra.')).toBeInTheDocument()
  })

  it('shows note history errors and allows retrying', async () => {
    mockWorkDetails()
    vi.spyOn(worksApi, 'listNotas')
      .mockRejectedValueOnce(new Error('No se pudo consultar el historial.'))
      .mockResolvedValue([nota])
    const user = userEvent.setup()

    renderWorkDetail(technician)

    expect(await screen.findByText('No se pudo consultar el historial.')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Reintentar' }))

    expect(await screen.findByText(nota.contenido)).toBeInTheDocument()
  })

  it('keeps the note draft and reports a save error', async () => {
    mockWorkDetails()
    vi.spyOn(worksApi, 'listNotas').mockResolvedValue([])
    vi.spyOn(worksApi, 'createNota').mockRejectedValue(new Error('No se pudo guardar.'))
    const user = userEvent.setup()

    renderWorkDetail(technician)

    expect(await screen.findByText('Todavía no hay notas guardadas para esta obra.')).toBeInTheDocument()
    const noteInput = screen.getByRole('textbox', { name: 'Nueva nota' })
    await user.type(noteInput, 'Llamar antes de la visita.')
    await user.click(screen.getByRole('button', { name: 'Guardar nota' }))

    expect(await screen.findByText('No se pudo guardar la nota: No se pudo guardar.')).toBeInTheDocument()
    expect(noteInput).toHaveValue('Llamar antes de la visita.')
  })
})

function mockWorkDetails() {
  vi.spyOn(worksApi, 'get').mockResolvedValue(obra)
  vi.spyOn(worksApi, 'listPortales').mockResolvedValue([portal])
  vi.spyOn(worksApi, 'listNotas').mockResolvedValue([])
  vi.spyOn(reportingApi, 'portalStatistics').mockResolvedValue([])
  vi.spyOn(worksApi, 'listManos').mockResolvedValue([mano])
  vi.spyOn(worksApi, 'listViviendasByPortal').mockResolvedValue({
    items: [vivienda], page: 1, pageSize: 10, totalCount: 1, totalPages: 1,
  })
}

function renderWorkDetail(session: AuthSession) {
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })

  return render(
    <MantineProvider>
      <QueryClientProvider client={queryClient}>
        <MemoryRouter initialEntries={[`/obras/${obra.id}`]}>
          <Routes>
            <Route path="/obras/:obraId" element={<WorkDetailPage session={session} />} />
          </Routes>
        </MemoryRouter>
      </QueryClientProvider>
    </MantineProvider>,
  )
}