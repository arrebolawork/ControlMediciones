import { Badge, Button, Group, Loader, Modal, Pagination, Paper, Select, Stack, Text, TextInput, Title } from '@mantine/core'
import { useDebouncedValue } from '@mantine/hooks'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { ApiError, type AuthSession } from '../../lib/api'
import { useFeedback } from '../notifications/useFeedback'
import { TimedAlert } from '../notifications/TimedAlert'
import type { EstadoObra, ObraDto } from './types'
import { ObraEstructuraForm } from './ObraEstructuraForm'
import { ObraFormModal } from './ObraFormModal'
import { worksApi, type ObraInput, type ObraUpdateInput } from './worksApi'

const estadoOptions = [
  { value: 'Planificada', label: 'Planificada' },
  { value: 'EnCurso', label: 'En curso' },
  { value: 'Completada', label: 'Completada' },
  { value: 'Cancelada', label: 'Cancelada' },
]

const estadoLabels: Record<EstadoObra, string> = {
  Planificada: 'Planificada',
  EnCurso: 'En curso',
  Completada: 'Completada',
  Cancelada: 'Cancelada',
}

export function WorksPage({ session }: { session: AuthSession }) {
  const [search, setSearch] = useState('')
  const [cliente, setCliente] = useState('')
  const [estado, setEstado] = useState<EstadoObra | ''>('')
  const [page, setPage] = useState(1)
  const [formOpened, setFormOpened] = useState(false)
  const [editingObra, setEditingObra] = useState<ObraDto | null>(null)
  const [deletingObra, setDeletingObra] = useState<ObraDto | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)
  const [debouncedSearch] = useDebouncedValue(search, 250)
  const queryClient = useQueryClient()
  const notify = useFeedback()
  const canManage = session.roles.includes('Administrador') || session.roles.includes('Supervisor')
  const pageSize = 12

  const obrasQuery = useQuery({
    queryKey: ['obras', debouncedSearch, cliente, estado, page, pageSize],
    queryFn: () => worksApi.list({ search: debouncedSearch, cliente, estado, page, pageSize }),
  })

  const saveMutation = useMutation({
    mutationFn: ({ id, input }: { id: string | null; input: ObraInput | ObraUpdateInput }) => {
      if (id) {
        if (!('estado' in input)) {
          throw new Error('Falta el estado de la obra que se va a actualizar.')
        }
        return worksApi.update(id, input)
      }
      return worksApi.create(input as ObraInput)
    },
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['obras'] })
      setFormOpened(false)
      setEditingObra(null)
      setActionError(null)
      notify('Obra guardada correctamente.', 'success')
    },
    onError: (error) => setActionError(getErrorMessage(error)),
  })

  const createStructureMutation = useMutation({
    mutationFn: worksApi.createWithStructure,
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['obras'] })
      setFormOpened(false)
      setEditingObra(null)
      setActionError(null)
      notify('Obra y viviendas creadas correctamente.', 'success')
    },
    onError: (error) => setActionError(getErrorMessage(error)),
  })

  const deleteMutation = useMutation({
    mutationFn: (id: string) => worksApi.delete(id),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['obras'] })
      setDeletingObra(null)
      setActionError(null)
      notify('Obra eliminada.', 'success')
    },
    onError: (error) => {
      setDeletingObra(null)
      setActionError(getErrorMessage(error))
    },
  })

  const openCreateForm = () => {
    setEditingObra(null)
    setActionError(null)
    setFormOpened(true)
  }

  const openEditForm = (obra: ObraDto) => {
    setEditingObra(obra)
    setActionError(null)
    setFormOpened(true)
  }

  return (
    <section className="works-page" aria-labelledby="works-title">
      <div className="page-heading">
        <div>
          <Text className="eyebrow">GESTIÓN DE PROYECTOS</Text>
          <Title id="works-title" order={1} className="page-title">Obras</Title>
          <Text c="dimmed" mt="xs">Consulta plazos, portales y avance residencial.</Text>
        </div>
        {canManage && <Button onClick={openCreateForm}>Nueva obra</Button>}
      </div>

      {actionError && <TimedAlert mb="md">{actionError}</TimedAlert>}

      <Paper className="works-filter-panel" radius="md" p="md" withBorder>
        <div className="works-filters">
          <TextInput label="Buscar" placeholder="Nombre, cliente o dirección" value={search}
            onChange={(event) => { setSearch(event.currentTarget.value); setPage(1) }} />
          <TextInput label="Cliente" placeholder="Filtrar por cliente" value={cliente}
            onChange={(event) => { setCliente(event.currentTarget.value); setPage(1) }} />
          <Select label="Estado" placeholder="Todos los estados" clearable data={estadoOptions}
            value={estado || null} onChange={(value) => { setEstado((value as EstadoObra | null) ?? ''); setPage(1) }} />
        </div>
      </Paper>

      {obrasQuery.isPending ? (
        <div className="works-loading" aria-live="polite"><Loader color="teal" /><Text c="dimmed">Cargando obras…</Text></div>
      ) : obrasQuery.isError ? (
        <TimedAlert title="No se pudieron cargar las obras" resetKey={obrasQuery.errorUpdatedAt}>
          {getErrorMessage(obrasQuery.error)}
          <Button variant="subtle" size="xs" mt="xs" onClick={() => void obrasQuery.refetch()}>Reintentar</Button>
        </TimedAlert>
      ) : obrasQuery.data.items.length === 0 ? (
        <Paper className="works-empty-state" radius="md" p="xl" withBorder>
          <Text className="empty-mark" aria-hidden="true">OB</Text>
          <Title order={3}>{search || cliente || estado ? 'No hay resultados' : 'Aún no hay obras'}</Title>
          <Text c="dimmed" mt="xs">
            {search || cliente || estado
              ? 'Prueba a cambiar o borrar los filtros.'
              : 'Crea la primera obra para empezar a organizar portales y viviendas.'}
          </Text>
          {canManage && !search && !cliente && !estado && <Button mt="lg" onClick={openCreateForm}>Crear obra</Button>}
        </Paper>
      ) : (
        <>
          <div className="works-results-heading">
            <Text size="sm" c="dimmed">{obrasQuery.data.totalCount} {obrasQuery.data.totalCount === 1 ? 'obra' : 'obras'}</Text>
            <Text size="xs" c="dimmed">Ordenadas por fecha límite</Text>
          </div>
          <div className="works-grid">
            {obrasQuery.data.items.map((obra) => (
              <article className="work-card" key={obra.id}>
                <div className="work-card-main">
                  <div className="work-card-heading">
                    <Badge className={`work-status work-status--${obra.estado.toLowerCase()}`} variant="light">
                      {estadoLabels[obra.estado]}
                    </Badge>
                    <span className="work-deadline">
                      {obra.fechaLimiteEntrega ? `Entrega ${formatDate(obra.fechaLimiteEntrega)}` : 'Sin fecha límite'}
                    </span>
                  </div>
                  <Link className="work-card-link" to={`/obras/${obra.id}`}>
                    <h2>{obra.nombre}</h2>
                  </Link>
                  <p className="work-client">{obra.cliente || 'Cliente sin especificar'}</p>
                  {obra.direccion && <p className="work-address">{obra.direccion}</p>}
                  <div className="work-card-stats">
                    <span aria-label={`${obra.portalCount} ${obra.portalCount === 1 ? 'portal' : 'portales'}`}>
                      <strong>{obra.portalCount}</strong> {obra.portalCount === 1 ? 'portal' : 'portales'}
                    </span>
                    <span aria-label={`${obra.viviendaCount} ${obra.viviendaCount === 1 ? 'vivienda' : 'viviendas'}`}>
                      <strong>{obra.viviendaCount}</strong> {obra.viviendaCount === 1 ? 'vivienda' : 'viviendas'}
                    </span>
                  </div>
                </div>
                {canManage && (
                  <div className="work-card-actions">
                    <Button size="xs" variant="default" onClick={() => openEditForm(obra)}>Editar</Button>
                    <Button size="xs" variant="subtle" color="red" onClick={() => setDeletingObra(obra)}>Eliminar</Button>
                  </div>
                )}
              </article>
            ))}
          </div>
          {obrasQuery.data.totalPages > 1 && (
            <div className="works-pagination">
              <Pagination value={page} total={obrasQuery.data.totalPages} onChange={setPage} withEdges />
            </div>
          )}
        </>
      )}

      {editingObra ? (
        <ObraFormModal opened={formOpened} obra={editingObra} saving={saveMutation.isPending}
          onClose={() => { setFormOpened(false); setEditingObra(null) }}
          onSubmit={(id, input) => saveMutation.mutate({ id, input })} />
      ) : (
        <ObraEstructuraForm key={formOpened ? 'open' : 'closed'} opened={formOpened} saving={createStructureMutation.isPending}
          onClose={() => { setFormOpened(false); setEditingObra(null) }}
          onSubmit={(input) => createStructureMutation.mutate(input)} />
      )}
      <Modal opened={deletingObra !== null} onClose={() => setDeletingObra(null)} title="Eliminar obra" centered>
        <Stack gap="md">
          <Text>¿Quieres eliminar <strong>{deletingObra?.nombre}</strong>? Solo se podrá si no tiene portales asociados.</Text>
          <Group justify="flex-end" wrap="wrap">
            <Button variant="default" onClick={() => setDeletingObra(null)}>Cancelar</Button>
            <Button color="red" loading={deleteMutation.isPending}
              onClick={() => deletingObra && deleteMutation.mutate(deletingObra.id)}>Eliminar obra</Button>
          </Group>
        </Stack>
      </Modal>
    </section>
  )
}

function formatDate(value: string): string {
  const [year, month, day] = value.split('-').map(Number)
  return new Date(year, month - 1, day).toLocaleDateString('es-ES', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
  })
}

function getErrorMessage(error: unknown): string {
  if (error instanceof ApiError && error.status === 409) {
    return 'No se puede completar la operación porque la obra tiene registros asociados o ya existe una obra similar.'
  }
  return error instanceof Error ? error.message : 'Se produjo un error inesperado. Inténtalo de nuevo.'
}