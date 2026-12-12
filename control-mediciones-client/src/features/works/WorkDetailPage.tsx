import { Badge, Button, Checkbox, Group, Loader, Modal, Pagination, Paper, Stack, Text, Textarea, TextInput, Title } from '@mantine/core'
import { useDebouncedValue } from '@mantine/hooks'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ApiError, type AuthSession } from '../../lib/api'
import { TimedAlert } from '../notifications/TimedAlert'
import { useFeedback } from '../notifications/useFeedback'
import { reportingApi } from '../reporting/reportingApi'
import { ObraFormModal } from './ObraFormModal'
import { HabitacionesFormModal, ManoFormModal, PortalFormModal, ViviendaFormModal } from './WorkForms'
import type { EstadoObra, ManoDto, PortalDto, ViviendaDto } from './types'
import { worksApi, type ObraUpdateInput } from './worksApi'

export function WorkDetailPage({ session }: { session: AuthSession }) {
  const { obraId = '' } = useParams()
  const queryClient = useQueryClient()
  const notify = useFeedback()
  const [formOpened, setFormOpened] = useState(false)
  const [portalFormOpened, setPortalFormOpened] = useState(false)
  const [actionError, setActionError] = useState<string | null>(null)
  const [notaContenido, setNotaContenido] = useState('')
  const canManage = session.roles.includes('Administrador') || session.roles.includes('Supervisor')
  const canUpdateChecklist = session.roles.some(role => ['Administrador', 'Supervisor', 'Técnico'].includes(role))

  const obraQuery = useQuery({
    queryKey: ['obra', obraId],
    queryFn: () => worksApi.get(obraId),
    enabled: Boolean(obraId),
  })
  const portalesQuery = useQuery({
    queryKey: ['portales', obraId],
    queryFn: () => worksApi.listPortales(obraId),
    enabled: Boolean(obraId),
  })
  const notasQuery = useQuery({
    queryKey: ['notas-obra', obraId],
    queryFn: () => worksApi.listNotas(obraId),
    enabled: Boolean(obraId),
  })
  const portalStatisticsQuery = useQuery({
    queryKey: ['estadisticas-portales', obraId],
    queryFn: () => reportingApi.portalStatistics(obraId),
    enabled: Boolean(obraId),
  })

  const updateObraMutation = useMutation({
    mutationFn: (input: ObraUpdateInput) => worksApi.update(obraId, input),
    onSuccess: async () => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: ['obra', obraId] }),
        queryClient.invalidateQueries({ queryKey: ['obras'] }),
      ])
      setFormOpened(false)
      setActionError(null)
      notify('Obra actualizada correctamente.', 'success')
    },
    onError: error => setActionError(errorMessage(error)),
  })

  const createPortalMutation = useMutation({
    mutationFn: (input: { nombre: string; observaciones: string | null }) => worksApi.createPortal(obraId, input),
    onSuccess: async () => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: ['portales', obraId] }),
        queryClient.invalidateQueries({ queryKey: ['estadisticas-portales', obraId] }),
        queryClient.invalidateQueries({ queryKey: ['obras'] }),
      ])
      setPortalFormOpened(false)
      setActionError(null)
      notify('Portal creado correctamente.', 'success')
    },
    onError: error => setActionError(errorMessage(error)),
  })

  const createNotaMutation = useMutation({
    mutationFn: (contenido: string) => worksApi.createNota(obraId, contenido),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['notas-obra', obraId] })
      setNotaContenido('')
      notify('Nota guardada correctamente.', 'success')
    },
  })

  if (obraQuery.isPending) {
    return <LoadingState message="Cargando datos de la obra…" />
  }

  if (obraQuery.isError || !obraQuery.data) {
    return <TimedAlert title="No se pudo cargar la obra" resetKey={obraQuery.errorUpdatedAt}>
      {obraQuery.error ? errorMessage(obraQuery.error) : 'La obra solicitada no existe.'}
      <Group mt="md"><Button component={Link} to="/obras" variant="default">Volver a obras</Button>
        <Button variant="subtle" onClick={() => void obraQuery.refetch()}>Reintentar</Button></Group>
    </TimedAlert>
  }

  const obra = obraQuery.data

  return (
    <section className="work-detail-page" aria-labelledby="work-detail-title">
      <Link to="/obras" className="back-link">← Volver a obras</Link>
      <div className="work-detail-heading">
        <div>
          <Text className="eyebrow">ESTRUCTURA DE LA OBRA</Text>
          <div className="work-detail-title-row">
            <Title id="work-detail-title" order={1} className="page-title">{obra.nombre}</Title>
            <Badge variant="light" className={`work-status work-status--${obra.estado.toLowerCase()}`}>{obraStatusLabel(obra.estado)}</Badge>
          </div>
          <Text c="dimmed" mt="xs">{obra.cliente || 'Cliente sin especificar'}{obra.direccion ? ` · ${obra.direccion}` : ''}</Text>
        </div>
        {canManage && <Button variant="default" onClick={() => setFormOpened(true)}>Editar obra</Button>}
      </div>

      <div className="work-detail-summary">
        <Paper className="summary-card" radius="md" p="md" withBorder>
          <Text className="summary-label">Fecha límite</Text>
          <Text className="summary-value">{obra.fechaLimiteEntrega ? formatDate(obra.fechaLimiteEntrega) : 'Sin fecha'}</Text>
        </Paper>
        <Paper className="summary-card" radius="md" p="md" withBorder>
          <Text className="summary-label">Portales</Text>
          <Text className="summary-value">{obra.portalCount}</Text>
        </Paper>
        <Paper className="summary-card" radius="md" p="md" withBorder>
          <Text className="summary-label">Viviendas</Text>
          <Text className="summary-value">{obra.viviendaCount}</Text>
        </Paper>
      </div>

      <section className="work-notes-section" aria-labelledby="work-notes-title">
        <div className="residential-section-heading">
          <div>
            <Title id="work-notes-title" order={2}>Notas de la obra</Title>
            <Text c="dimmed" size="sm" mt={4}>Recordatorios guardados con autor y fecha; no modifican las observaciones generales.</Text>
          </div>
        </div>
        <Paper radius="md" p="md" withBorder>
          <form onSubmit={event => {
            event.preventDefault()
            const contenido = notaContenido.trim()
            if (contenido) createNotaMutation.mutate(contenido)
          }}>
            <Stack gap="sm">
              <Textarea label="Nueva nota" placeholder="Escribe un recordatorio para la obra…" maxLength={2000}
                minRows={3} autosize value={notaContenido} disabled={createNotaMutation.isPending}
                onChange={event => setNotaContenido(event.currentTarget.value)} />
              {createNotaMutation.isError && <TimedAlert>
                No se pudo guardar la nota: {errorMessage(createNotaMutation.error)}
              </TimedAlert>}
              <Group justify="flex-end">
                <Button type="submit" loading={createNotaMutation.isPending}
                  disabled={!notaContenido.trim() || createNotaMutation.isPending}>Guardar nota</Button>
              </Group>
            </Stack>
          </form>
        </Paper>
        <div className="work-notes-history" aria-live="polite">
          {notasQuery.isPending ? <LoadingState message="Cargando notas de la obra…" /> : notasQuery.isError ? (
            <TimedAlert title="No se pudo cargar el historial de notas" resetKey={notasQuery.errorUpdatedAt}>
              {errorMessage(notasQuery.error)}
              <Button variant="subtle" size="xs" mt="xs" onClick={() => void notasQuery.refetch()}>Reintentar</Button>
            </TimedAlert>
          ) : notasQuery.data.length === 0 ? (
            <Paper className="works-empty-state" radius="md" p="md" withBorder>
              <Text c="dimmed">Todavía no hay notas guardadas para esta obra.</Text>
            </Paper>
          ) : (
            <Stack gap="sm">
              {notasQuery.data.map(nota => (
                <Paper key={nota.id} className="work-note" radius="md" p="md" withBorder>
                  <Text>{nota.contenido}</Text>
                  <Text c="dimmed" size="xs" mt="sm">{nota.autor} · {formatDateTime(nota.fechaUtc)}</Text>
                </Paper>
              ))}
            </Stack>
          )}
        </div>
      </section>

      {portalStatisticsQuery.isError && <TimedAlert mb="md" resetKey={portalStatisticsQuery.errorUpdatedAt}>
        No se pudieron cargar las estadísticas por portal: {errorMessage(portalStatisticsQuery.error)}
      </TimedAlert>}
      {portalStatisticsQuery.data && portalStatisticsQuery.data.length > 0 && (
        <section className="portal-statistics-section" aria-labelledby="portal-statistics-title">
          <div className="residential-section-heading"><div>
            <Title id="portal-statistics-title" order={2}>Estado por portal</Title>
            <Text size="sm" c="dimmed" mt={4}>El estado se basa en la última inspección registrada por vivienda.</Text>
          </div></div>
          <div className="portal-statistics-grid">
            {portalStatisticsQuery.data.map(portal => <Paper key={portal.portalId} className="portal-statistics-card" radius="md" p="md" withBorder>
              <Title order={3}>{portal.portalNombre}</Title>
              <Text size="xs" c="dimmed" mt={4}>{portal.viviendasTotales} viviendas</Text>
              <div className="portal-statistics-counts">
                <span>Pendientes <strong>{portal.viviendasPendientes}</strong></span>
                <span>Favorables <strong>{portal.viviendasFavorables}</strong></span>
                <span>Desfavorables <strong>{portal.viviendasDesfavorables}</strong></span>
                <span>Incompletas <strong>{portal.inspeccionesIncompletas}</strong></span>
              </div>
            </Paper>)}
          </div>
        </section>
      )}

      <div className="residential-section-heading">
        <div>
          <Title order={2}>Portales y viviendas</Title>
          <Text c="dimmed" size="sm" mt={4}>Configura manos, escaleras y habitaciones para cada vivienda.</Text>
        </div>
        {canManage && <Button onClick={() => setPortalFormOpened(true)}>Añadir portal</Button>}
      </div>

      {actionError && <TimedAlert mb="md">{actionError}</TimedAlert>}
      {portalesQuery.isPending ? (
        <LoadingState message="Cargando portales…" />
      ) : portalesQuery.isError ? (
        <TimedAlert title="No se pudieron cargar los portales" resetKey={portalesQuery.errorUpdatedAt}>
          {errorMessage(portalesQuery.error)}
          <Button variant="subtle" size="xs" mt="xs" onClick={() => void portalesQuery.refetch()}>Reintentar</Button>
        </TimedAlert>
      ) : portalesQuery.data.length === 0 ? (
        <Paper className="works-empty-state" radius="md" p="xl" withBorder>
          <Text className="empty-mark" aria-hidden="true">PT</Text>
          <Title order={3}>Todavía no hay portales</Title>
          <Text c="dimmed" mt="xs">Añade el primer portal para empezar a organizar manos y viviendas.</Text>
          {canManage && <Button mt="lg" onClick={() => setPortalFormOpened(true)}>Añadir portal</Button>}
        </Paper>
      ) : (
        <div className="portal-list">
          {portalesQuery.data.map(portal => (
            <PortalCard key={portal.id} portal={portal} obraId={obraId} canManage={canManage}
              canUpdateChecklist={canUpdateChecklist}
              onError={setActionError} onChanged={() => {
                void queryClient.invalidateQueries({ queryKey: ['obra', obraId] })
                void queryClient.invalidateQueries({ queryKey: ['obras'] })
                void queryClient.invalidateQueries({ queryKey: ['portales', obraId] })
                void queryClient.invalidateQueries({ queryKey: ['estadisticas-portales', obraId] })
                notify('Estructura residencial actualizada.', 'success')
              }} />
          ))}
        </div>
      )}

      <ObraFormModal opened={formOpened} obra={obra} saving={updateObraMutation.isPending}
        onClose={() => setFormOpened(false)}
        onSubmit={(_id, input) => updateObraMutation.mutate(input as ObraUpdateInput)} />
      <PortalFormModal opened={portalFormOpened} portal={null} saving={createPortalMutation.isPending}
        onClose={() => setPortalFormOpened(false)} onSubmit={input => createPortalMutation.mutate(input)} />
    </section>
  )
}

function PortalCard({ portal, obraId, canManage, canUpdateChecklist, onError, onChanged }: {
  portal: PortalDto
  obraId: string
  canManage: boolean
  canUpdateChecklist: boolean
  onError: (message: string) => void
  onChanged: () => void
}) {
  const queryClient = useQueryClient()
  const [expanded, setExpanded] = useState(false)
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const [editPortalOpened, setEditPortalOpened] = useState(false)
  const [portalDeleteOpened, setPortalDeleteOpened] = useState(false)
  const [editingMano, setEditingMano] = useState<ManoDto | null>(null)
  const [manoFormOpened, setManoFormOpened] = useState(false)
  const [manoDelete, setManoDelete] = useState<ManoDto | null>(null)
  const [viviendaForm, setViviendaForm] = useState<{ manoId: string; vivienda: ViviendaDto | null } | null>(null)
  const [roomsVivienda, setRoomsVivienda] = useState<ViviendaDto | null>(null)
  const [viviendaDelete, setViviendaDelete] = useState<ViviendaDto | null>(null)
  const [debouncedSearch] = useDebouncedValue(search, 250)
  const pageSize = 10

  const manosQuery = useQuery({
    queryKey: ['manos', portal.id],
    queryFn: () => worksApi.listManos(portal.id),
    enabled: expanded,
  })
  const viviendasQuery = useQuery({
    queryKey: ['viviendas', portal.id, debouncedSearch, page],
    queryFn: () => worksApi.listViviendasByPortal(portal.id, debouncedSearch, '', page, pageSize),
    enabled: expanded,
  })

  const portalMutation = useMutation({
    mutationFn: (input: { nombre: string; observaciones: string | null }) => worksApi.updatePortal(portal.id, input),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['portales', obraId] })
      setEditPortalOpened(false)
      onChanged()
    },
    onError: error => onError(errorMessage(error)),
  })
  const manoMutation = useMutation({
    mutationFn: ({ id, input }: { id: string | null; input: { nombre: string; numeroHabitacionesPredeterminado: number } }) =>
      id ? worksApi.updateMano(id, input) : worksApi.createMano(portal.id, input),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['manos', portal.id] })
      setManoFormOpened(false)
      setEditingMano(null)
      onChanged()
    },
    onError: error => onError(errorMessage(error)),
  })
  const viviendaMutation = useMutation({
    mutationFn: ({ manoId, vivienda, input }: {
      manoId: string
      vivienda: ViviendaDto | null
      input: { planta: number; puerta: string; observaciones: string | null; estado: 'Activa' | 'Inactiva' }
    }) => vivienda
      ? worksApi.updateVivienda(vivienda.id, input)
      : worksApi.createVivienda(manoId, {
        planta: input.planta,
        puerta: input.puerta,
        observaciones: input.observaciones,
      }),
    onSuccess: async () => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: ['viviendas', portal.id] }),
        queryClient.invalidateQueries({ queryKey: ['manos', portal.id] }),
      ])
      setViviendaForm(null)
      onChanged()
    },
    onError: error => onError(errorMessage(error)),
  })
  const roomsMutation = useMutation({
    mutationFn: ({ id, habitaciones }: {
      id: string
      habitaciones: { nombre: string; tipoHabitacionId: string | null }[]
    }) => worksApi.updateHabitaciones(id, habitaciones),
    onSuccess: async () => {
      await Promise.all([
        ...(roomsVivienda ? [queryClient.invalidateQueries({ queryKey: ['habitaciones', roomsVivienda.id] })] : []),
        queryClient.invalidateQueries({ queryKey: ['viviendas', portal.id] }),
      ])
      setRoomsVivienda(null)
      onChanged()
    },
    onError: error => onError(errorMessage(error)),
  })
  const deleteMutation = useMutation({
    mutationFn: ({ type, id }: { type: 'portal' | 'mano' | 'vivienda'; id: string }) => {
      if (type === 'portal') return worksApi.deletePortal(id)
      if (type === 'mano') return worksApi.deleteMano(id)
      return worksApi.deleteVivienda(id)
    },
    onSuccess: async () => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: ['portales', obraId] }),
        queryClient.invalidateQueries({ queryKey: ['manos', portal.id] }),
        queryClient.invalidateQueries({ queryKey: ['viviendas', portal.id] }),
      ])
      setPortalDeleteOpened(false)
      setManoDelete(null)
      setViviendaDelete(null)
      onChanged()
    },
    onError: error => onError(errorMessage(error)),
  })

  const manosPorEstructura = groupByResidentialLevels(manosQuery.data ?? [], mano => mano.plantaNumero)
  const viviendasPorEstructura = groupByResidentialLevels(viviendasQuery.data?.items ?? [], vivienda => vivienda.planta)

  return (
    <article className={`portal-card${expanded ? ' portal-card--expanded' : ''}`}>
      <div className="portal-card-header">
        <button className="portal-expand-button" aria-expanded={expanded} aria-controls={`portal-panel-${portal.id}`}
          onClick={() => setExpanded(!expanded)}>
          <span className="portal-expand-icon" aria-hidden="true">{expanded ? '−' : '+'}</span>
          <span className="portal-header-copy">
            <strong>{portal.nombre}</strong>
            <span>{portal.manoCount} manos · {portal.viviendaCount} viviendas</span>
          </span>
        </button>
        {canManage && (
          <div className="portal-header-actions">
            <Button size="xs" variant="default" onClick={() => setEditPortalOpened(true)}>Editar</Button>
            <Button size="xs" variant="subtle" color="red" onClick={() => setPortalDeleteOpened(true)}>Eliminar</Button>
          </div>
        )}
      </div>

      {expanded && (
        <div id={`portal-panel-${portal.id}`} className="portal-card-body">
          <div className="residential-section-heading residential-section-heading--compact">
            <div><Title order={3}>Manos y escaleras</Title><Text size="xs" c="dimmed">Las viviendas nuevas heredan las habitaciones predeterminadas.</Text></div>
            {canManage && <Button size="xs" onClick={() => { setEditingMano(null); setManoFormOpened(true) }}>Añadir mano</Button>}
          </div>
          {manosQuery.isPending ? <LoadingState message="Cargando manos…" /> : manosQuery.isError ? (
            <TimedAlert resetKey={manosQuery.errorUpdatedAt}>{errorMessage(manosQuery.error)}</TimedAlert>
          ) : manosQuery.data.length === 0 ? (
            <Text className="portal-empty-note" c="dimmed">Este portal aún no tiene manos.</Text>
          ) : (
            <div className="mano-list">
                {manosPorEstructura.map(escalera => (
                <section className="residential-staircase-group" key={escalera.id}>
                  <Title order={4}>{escalera.nombre}</Title>
                  {escalera.plantas.map(planta => (
                    <section className="residential-floor-group" key={planta.id}>
                      <Title order={5}>Planta {planta.numero}</Title>
                      <div className="mano-list">
                        {planta.items.map(mano => (
                          <div className="mano-row" key={mano.id}>
                            <div className="mano-copy"><strong>{mano.nombre}</strong><span>{mano.numeroHabitacionesPredeterminado} habitaciones predeterminadas · {mano.viviendaCount} viviendas</span></div>
                            {canManage && <div className="mano-actions">
                              <Button size="xs" variant="light" onClick={() => setViviendaForm({ manoId: mano.id, vivienda: null })}>Añadir vivienda</Button>
                              <Button size="xs" variant="default" onClick={() => { setEditingMano(mano); setManoFormOpened(true) }}>Editar</Button>
                              <Button size="xs" variant="subtle" color="red" onClick={() => setManoDelete(mano)}>Eliminar</Button>
                            </div>}
                          </div>
                        ))}
                      </div>
                    </section>
                  ))}
                </section>
              ))}
            </div>
          )}

          <div className="residential-section-heading residential-section-heading--compact housing-heading">
            <div><Title order={3}>Viviendas</Title><Text size="xs" c="dimmed">Listado paginado del portal.</Text></div>
            <TextInput className="housing-search" aria-label="Buscar viviendas" placeholder="Planta, puerta o mano" value={search}
              onChange={event => { setSearch(event.currentTarget.value); setPage(1) }} />
          </div>
          {viviendasQuery.isPending ? <LoadingState message="Cargando viviendas…" /> : viviendasQuery.isError ? (
            <TimedAlert resetKey={viviendasQuery.errorUpdatedAt}>{errorMessage(viviendasQuery.error)}</TimedAlert>
          ) : viviendasQuery.data.items.length === 0 ? (
            <Text className="portal-empty-note" c="dimmed">No hay viviendas que coincidan con esta búsqueda.</Text>
          ) : (
            <>
              <div className="dwelling-grid">
                {viviendasPorEstructura.map(escalera => (
                  <section className="residential-staircase-group" key={escalera.id}>
                    <Title order={4}>{escalera.nombre}</Title>
                    {escalera.plantas.map(planta => (
                      <section className="residential-floor-group" key={planta.id}>
                        <Title order={5}>Planta {planta.numero}</Title>
                        <div className="dwelling-grid">
                          {planta.items.map(vivienda => (
                            <DwellingCard key={vivienda.id} vivienda={vivienda} canManage={canManage}
                              canUpdateChecklist={canUpdateChecklist}
                              onEdit={() => setViviendaForm({ manoId: vivienda.manoId, vivienda })}
                              onEditRooms={() => setRoomsVivienda(vivienda)}
                              onDelete={() => setViviendaDelete(vivienda)} />
                          ))}
                        </div>
                      </section>
                    ))}
                  </section>
                ))}
              </div>
              {viviendasQuery.data.totalPages > 1 && <div className="works-pagination">
                <Pagination value={page} total={viviendasQuery.data.totalPages} onChange={setPage} withEdges />
              </div>}
            </>
          )}
        </div>
      )}

      <PortalFormModal opened={editPortalOpened} portal={portal} saving={portalMutation.isPending}
        onClose={() => setEditPortalOpened(false)} onSubmit={input => portalMutation.mutate(input)} />
      <ManoFormModal opened={manoFormOpened} mano={editingMano} saving={manoMutation.isPending}
        onClose={() => { setManoFormOpened(false); setEditingMano(null) }}
        onSubmit={input => manoMutation.mutate({ id: editingMano?.id ?? null, input })} />
      <ViviendaFormModal opened={viviendaForm !== null} vivienda={viviendaForm?.vivienda ?? null}
        saving={viviendaMutation.isPending} onClose={() => setViviendaForm(null)} onSubmit={values => {
          if (viviendaForm) viviendaMutation.mutate({ manoId: viviendaForm.manoId, vivienda: viviendaForm.vivienda, input: {
            planta: values.planta, puerta: values.puerta, observaciones: optionalText(values.observaciones), estado: values.estado,
          } })
        }} />
      {roomsVivienda && <HabitacionesFormModal opened viviendaId={roomsVivienda.id}
        viviendaName={`${roomsVivienda.planta}º ${roomsVivienda.puerta}`} saving={roomsMutation.isPending}
        onClose={() => setRoomsVivienda(null)} onSubmit={habitaciones => roomsMutation.mutate({ id: roomsVivienda.id, habitaciones })} />}
      <ConfirmDeleteModal opened={portalDeleteOpened} title="Eliminar portal" description={`¿Eliminar ${portal.nombre}? No se puede si tiene manos asociadas.`}
        loading={deleteMutation.isPending} onClose={() => setPortalDeleteOpened(false)} onConfirm={() => deleteMutation.mutate({ type: 'portal', id: portal.id })} />
      <ConfirmDeleteModal opened={manoDelete !== null} title="Eliminar mano" description={`¿Eliminar ${manoDelete?.nombre}? No se puede si tiene viviendas asociadas.`}
        loading={deleteMutation.isPending} onClose={() => setManoDelete(null)} onConfirm={() => manoDelete && deleteMutation.mutate({ type: 'mano', id: manoDelete.id })} />
      <ConfirmDeleteModal opened={viviendaDelete !== null} title="Eliminar vivienda" description={`¿Eliminar ${viviendaDelete?.planta}º ${viviendaDelete?.puerta}? Las habitaciones asociadas se eliminarán.`}
        loading={deleteMutation.isPending} onClose={() => setViviendaDelete(null)} onConfirm={() => viviendaDelete && deleteMutation.mutate({ type: 'vivienda', id: viviendaDelete.id })} />
    </article>
  )
}

interface ResidentialHierarchyItem {
  escaleraId: string
  escaleraNombre: string
  plantaId: string
}

function groupByResidentialLevels<T extends ResidentialHierarchyItem>(
  items: T[],
  floorNumber: (item: T) => number,
) {
  const staircases = new Map<string, {
    id: string
    nombre: string
    plantas: Map<string, { id: string; numero: number; items: T[] }>
  }>()

  for (const item of items) {
    let staircase = staircases.get(item.escaleraId)
    if (!staircase) {
      staircase = { id: item.escaleraId, nombre: item.escaleraNombre, plantas: new Map() }
      staircases.set(item.escaleraId, staircase)
    }

    let floor = staircase.plantas.get(item.plantaId)
    if (!floor) {
      floor = { id: item.plantaId, numero: floorNumber(item), items: [] }
      staircase.plantas.set(item.plantaId, floor)
    }
    floor.items.push(item)
  }

  return Array.from(staircases.values()).map(staircase => ({
    ...staircase,
    plantas: Array.from(staircase.plantas.values()).sort((left, right) => left.numero - right.numero),
  }))
}

function DwellingCard({ vivienda, canManage, canUpdateChecklist, onEdit, onEditRooms, onDelete }: {
  vivienda: ViviendaDto
  canManage: boolean
  canUpdateChecklist: boolean
  onEdit: () => void
  onEditRooms: () => void
  onDelete: () => void
}) {
  const queryClient = useQueryClient()
  const checklistQuery = useQuery({
    queryKey: ['puesta-marcha', vivienda.id],
    queryFn: () => worksApi.getChecklistPuestaMarcha(vivienda.id),
  })
  const updateChecklistMutation = useMutation({
    mutationFn: ({ clave, completada }: { clave: string; completada: boolean }) =>
      worksApi.updateChecklistPuestaMarcha(vivienda.id, clave, completada),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['puesta-marcha', vivienda.id] })
    },
  })

  return (
    <div className="dwelling-card">
      <div className="dwelling-card-top">
        <div><strong>{vivienda.planta}º {vivienda.puerta}</strong><span>{vivienda.manoNombre}</span></div>
        <Badge size="sm" color={vivienda.estado === 'Activa' ? 'teal' : 'gray'} variant="light">{vivienda.estado}</Badge>
      </div>
      <div className="dwelling-card-rooms"><span>{vivienda.habitacionCount}</span> habitaciones configuradas</div>
      <Button component={Link} to={`/viviendas/${vivienda.id}/inspecciones`} size="xs" variant="light" fullWidth>
        Inspecciones
      </Button>
      <section className="dwelling-checklist" aria-label={`Puesta en marcha de la vivienda ${vivienda.planta}º ${vivienda.puerta}`}>
        <Title order={4}>Checklist de puesta en marcha</Title>
        {checklistQuery.isPending ? <LoadingState message="Cargando checklist de puesta en marcha…" /> : checklistQuery.isError ? (
          <TimedAlert title="No se pudo cargar el checklist" resetKey={checklistQuery.errorUpdatedAt}>
            {errorMessage(checklistQuery.error)}
            <Button variant="subtle" size="xs" mt="xs" onClick={() => void checklistQuery.refetch()}>Reintentar</Button>
          </TimedAlert>
        ) : checklistQuery.data.length === 0 ? (
          <Text c="dimmed" size="sm">No hay tareas de puesta en marcha disponibles.</Text>
        ) : (
          <Stack gap="xs">
            {checklistQuery.data.map(tarea => (
              <Checkbox key={tarea.clave} label={tarea.titulo} checked={tarea.completada}
                disabled={!canUpdateChecklist || updateChecklistMutation.isPending}
                onChange={event => updateChecklistMutation.mutate({
                  clave: tarea.clave,
                  completada: event.currentTarget.checked,
                })} />
            ))}
            <Text size="xs" c="dimmed">Guía operativa inicial; no sustituye la normativa aplicable.</Text>
          </Stack>
        )}
        {updateChecklistMutation.isError && <TimedAlert mt="xs">
          No se pudo guardar la tarea: {errorMessage(updateChecklistMutation.error)}
        </TimedAlert>}
      </section>
      {canManage && <div className="dwelling-card-actions">
        <Button size="xs" variant="light" onClick={onEditRooms}>Habitaciones</Button>
        <Button size="xs" variant="default" onClick={onEdit}>Editar</Button>
        <Button size="xs" variant="subtle" color="red" onClick={onDelete}>Eliminar</Button>
      </div>}
    </div>
  )
}

function ConfirmDeleteModal({ opened, title, description, loading, onClose, onConfirm }: {
  opened: boolean
  title: string
  description: string
  loading: boolean
  onClose: () => void
  onConfirm: () => void
}) {
  return (
    <Modal opened={opened} onClose={onClose} title={title} centered>
      <Stack gap="md">
        <Text>{description}</Text>
        <Group justify="flex-end" wrap="wrap">
          <Button variant="default" onClick={onClose}>Cancelar</Button>
          <Button color="red" loading={loading} onClick={onConfirm}>Eliminar</Button>
        </Group>
      </Stack>
    </Modal>
  )
}

function LoadingState({ message }: { message: string }) {
  return <div className="works-loading" aria-live="polite"><Loader color="teal" /><Text c="dimmed">{message}</Text></div>
}

function obraStatusLabel(estado: EstadoObra): string {
  return estado === 'EnCurso' ? 'En curso' : estado
}

function formatDate(value: string): string {
  const [year, month, day] = value.split('-').map(Number)
  return new Date(year, month - 1, day).toLocaleDateString('es-ES', { day: '2-digit', month: 'short', year: 'numeric' })
}

function formatDateTime(value: string): string {
  return new Date(value).toLocaleString('es-ES', { dateStyle: 'medium', timeStyle: 'short' })
}

function optionalText(value: string): string | null {
  const trimmed = value.trim()
  return trimmed || null
}

function errorMessage(error: unknown): string {
  if (error instanceof ApiError && error.status === 409) {
    return 'No se puede completar la operación porque hay registros dependientes o datos duplicados.'
  }
  return error instanceof Error ? error.message : 'Se produjo un error inesperado. Inténtalo de nuevo.'
}