import { zodResolver } from '@hookform/resolvers/zod'
import { Alert, Badge, Button, Loader, Paper, Text, TextInput, Title } from '@mantine/core'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link, useParams } from 'react-router-dom'
import { z } from 'zod'
import { ApiError, type AuthSession } from '../../lib/api'
import { TimedAlert } from '../notifications/TimedAlert'
import { useFeedback } from '../notifications/useFeedback'
import { worksApi } from '../works/worksApi'
import { inspectionsApi, type EstadoInspeccion, type InspeccionDto, type InspeccionListDto, type MedicionDto } from './inspectionsApi'

export function InspectionPage({ session }: { session: AuthSession }) {
  const { viviendaId = '' } = useParams()
  const queryClient = useQueryClient()
  const notify = useFeedback()
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [fecha, setFecha] = useState(() => new Date().toISOString().slice(0, 10))
  const [showAudit, setShowAudit] = useState(false)
  const [actionError, setActionError] = useState<string | null>(null)
  const canRecord = session.roles.some(role => ['Administrador', 'Supervisor', 'Técnico'].includes(role))

  const viviendaQuery = useQuery({
    queryKey: ['vivienda', viviendaId],
    queryFn: () => worksApi.getVivienda(viviendaId),
    enabled: Boolean(viviendaId),
  })
  const historyQuery = useQuery({
    queryKey: ['inspecciones', viviendaId],
    queryFn: () => inspectionsApi.listByVivienda(viviendaId),
    enabled: Boolean(viviendaId),
  })

  const activeInspectionId = selectedId ?? historyQuery.data?.[0]?.id ?? null
  const selectedHistoryItem = historyQuery.data?.find(item => item.id === activeInspectionId)
  const inspectionQuery = useQuery({
    queryKey: ['inspeccion', activeInspectionId],
    queryFn: () => inspectionsApi.get(activeInspectionId!),
    enabled: Boolean(activeInspectionId),
  })
  const auditQuery = useQuery({
    queryKey: ['auditoria-inspeccion', activeInspectionId],
    queryFn: () => inspectionsApi.audit(activeInspectionId!),
    enabled: Boolean(activeInspectionId && showAudit),
  })

  const createMutation = useMutation({
    mutationFn: () => inspectionsApi.create(viviendaId, fecha),
    onSuccess: async inspection => {
      setSelectedId(inspection.id)
      setShowAudit(false)
      setActionError(null)
      notify('Inspección iniciada.', 'success')
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: ['inspecciones', viviendaId] }),
        queryClient.invalidateQueries({ queryKey: ['vivienda', viviendaId] }),
      ])
    },
    onError: error => setActionError(errorMessage(error)),
  })

  const updateMutation = useMutation({
    mutationFn: ({ id, valor, observaciones }: { id: string; valor: number | null; observaciones: string | null }) =>
      inspectionsApi.updateMedicion(id, valor, observaciones),
    onSuccess: async inspection => {
      queryClient.setQueryData(['inspeccion', inspection.id], inspection)
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: ['inspecciones', viviendaId] }),
        queryClient.invalidateQueries({ queryKey: ['auditoria-inspeccion', inspection.id] }),
      ])
      setShowAudit(false)
      setActionError(null)
      notify('Medición guardada.', 'success')
    },
    onError: error => setActionError(errorMessage(error)),
  })

  if (viviendaQuery.isPending) return <LoadingState message="Cargando vivienda…" />
  if (viviendaQuery.isError || !viviendaQuery.data) {
    return <TimedAlert title="No se pudo cargar la vivienda" resetKey={viviendaQuery.errorUpdatedAt}>
      {viviendaQuery.error ? errorMessage(viviendaQuery.error) : 'La vivienda solicitada no existe.'}
      <Button component={Link} to="/obras" variant="default" mt="md">Volver a obras</Button>
    </TimedAlert>
  }

  const vivienda = viviendaQuery.data

  return (
    <section className="inspection-page" aria-labelledby="inspection-page-title">
      <Link to={`/obras/${vivienda.obraId}`} className="back-link">← Volver a {vivienda.obraNombre}</Link>
      <div className="work-detail-heading">
        <div>
          <Text className="eyebrow">INSPECCIONES Y MEDICIONES</Text>
          <Title id="inspection-page-title" order={1} className="page-title">Vivienda {vivienda.planta}º {vivienda.puerta}</Title>
          <Text c="dimmed" mt="xs">{vivienda.portalNombre} · {vivienda.manoNombre}</Text>
        </div>
        <Badge color={vivienda.estado === 'Activa' ? 'teal' : 'gray'} variant="light">{vivienda.estado}</Badge>
      </div>

      {actionError && <TimedAlert mb="md">{actionError}</TimedAlert>}

      <div className="inspection-layout">
        <aside className="inspection-history-panel" aria-label="Historial de inspecciones">
          <div className="inspection-panel-heading"><div><Title order={2}>Historial</Title>
            <Text size="xs" c="dimmed">{historyQuery.data?.length ?? 0} inspecciones</Text></div></div>
          {canRecord && <div className="new-inspection-form">
            <TextInput type="date" label="Fecha de inspección" value={fecha} onChange={event => setFecha(event.currentTarget.value)} />
            <Button fullWidth mt="sm" loading={createMutation.isPending} disabled={!fecha}
              onClick={() => createMutation.mutate()}>Iniciar inspección</Button>
          </div>}
          {historyQuery.isPending ? <LoadingState message="Cargando historial…" /> : historyQuery.isError ? (
            <TimedAlert resetKey={historyQuery.errorUpdatedAt}>{errorMessage(historyQuery.error)}</TimedAlert>
          ) : historyQuery.data.length === 0 ? (
            <Text className="portal-empty-note" c="dimmed">Todavía no hay inspecciones.</Text>
          ) : (
            <div className="inspection-history-list">
              {historyQuery.data.map(item => <HistoryCard key={item.id} item={item} selected={activeInspectionId === item.id}
                onSelect={() => { setSelectedId(item.id); setShowAudit(false) }} />)}
            </div>
          )}
        </aside>

        <div className="inspection-details-panel">
          {!selectedHistoryItem ? (
            <Paper className="inspection-empty" radius="md" p="xl" withBorder>
              <Title order={3}>Selecciona o inicia una inspección</Title>
              <Text c="dimmed" mt="xs">Los puntos obligatorios dependen de la versión normativa vigente en la fecha elegida.</Text>
            </Paper>
          ) : inspectionQuery.isPending ? <LoadingState message="Cargando mediciones…" /> : inspectionQuery.isError ? (
            <TimedAlert resetKey={inspectionQuery.errorUpdatedAt}>{errorMessage(inspectionQuery.error)}</TimedAlert>
          ) : inspectionQuery.data ? (
            <InspectionDetails inspection={inspectionQuery.data} canRecord={canRecord}
              showAudit={showAudit} audit={auditQuery.data ?? []} auditLoading={auditQuery.isPending}
              onToggleAudit={() => setShowAudit(!showAudit)} onSave={(id, value, observations) => updateMutation.mutate({ id, valor: value, observaciones: observations })}
              saving={updateMutation.isPending} />
          ) : null}
        </div>
      </div>
    </section>
  )
}

function HistoryCard({ item, selected, onSelect }: { item: InspeccionListDto; selected: boolean; onSelect: () => void }) {
  return (
    <button className={`inspection-history-card${selected ? ' inspection-history-card--selected' : ''}`} onClick={onSelect}>
      <div><strong>{formatDate(item.fecha)}</strong><Badge size="xs" color={statusColor(item.estado)} variant="light">{item.estado}</Badge></div>
      <span>{item.medicionesRegistradas}/{item.totalMediciones} mediciones · {item.versionNormativa}</span>
    </button>
  )
}

function InspectionDetails({ inspection, canRecord, showAudit, audit, auditLoading, onToggleAudit, onSave, saving }: {
  inspection: InspeccionDto
  canRecord: boolean
  showAudit: boolean
  audit: Awaited<ReturnType<typeof inspectionsApi.audit>>
  auditLoading: boolean
  onToggleAudit: () => void
  onSave: (id: string, value: number | null, observations: string | null) => void
  saving: boolean
}) {
  const totalRequired = inspection.mediciones.filter(item => item.obligatoria).length
  const enteredRequired = inspection.mediciones.filter(item => item.obligatoria && item.valor !== null).length

  return (
    <div className="inspection-detail-content">
      <div className="inspection-detail-heading">
        <div><Text className="eyebrow">{inspection.versionNormativa}</Text>
          <Title order={2}>Inspección del {formatDate(inspection.fecha)}</Title>
          <Text c="dimmed" size="xs" mt={4}>Técnico {inspection.tecnicoId} · {enteredRequired}/{totalRequired} obligatorias completadas</Text></div>
        <div className="inspection-detail-actions">
          <Badge color={statusColor(inspection.estado)} variant="light">{inspection.estado}</Badge>
          <Button size="xs" variant="default" onClick={onToggleAudit}>{showAudit ? 'Ocultar auditoría' : 'Ver auditoría'}</Button>
        </div>
      </div>

      {inspection.estado === 'Incompleta' && <Alert color="yellow" mb="md">
        Esta inspección está incompleta y no puede considerarse favorable.
      </Alert>}

      {showAudit && <Paper className="audit-panel" radius="md" p="md" withBorder>
        <Title order={3}>Trazabilidad</Title>
        {auditLoading ? <LoadingState message="Cargando auditoría…" /> : audit.length === 0 ? (
          <Text c="dimmed" size="sm" mt="sm">No hay cambios registrados.</Text>
        ) : audit.map(entry => <div className="audit-row" key={entry.id}>
          <span><strong>{entry.actorId}</strong> · {entry.field}</span>
          <span>{entry.oldValue ?? '—'} → {entry.newValue ?? '—'}</span>
          <time>{formatDateTime(entry.occurredAtUtc)}</time>
        </div>)}
      </Paper>}

      <div className="measurement-list">
        {inspection.mediciones.map(measurement => <MeasurementForm key={`${measurement.id}-${measurement.valor ?? ''}`}
          measurement={measurement} canRecord={canRecord} saving={saving} onSave={onSave} />)}
      </div>
    </div>
  )
}

const measurementSchema = z.object({
  valor: z.string().refine(value => value === '' || (Number.isFinite(Number(value)) && Number(value) >= 0),
    'Introduce un valor numérico igual o mayor que cero.'),
  observaciones: z.string().max(2000, 'Máximo 2000 caracteres.'),
})

function MeasurementForm({ measurement, canRecord, saving, onSave }: {
  measurement: MedicionDto
  canRecord: boolean
  saving: boolean
  onSave: (id: string, value: number | null, observations: string | null) => void
}) {
  const form = useForm<z.infer<typeof measurementSchema>>({
    resolver: zodResolver(measurementSchema),
    defaultValues: { valor: measurement.valor?.toString() ?? '', observaciones: measurement.observaciones ?? '' },
  })

  return (
    <Paper className="measurement-card" radius="md" p="md" withBorder>
      <div className="measurement-card-heading">
        <div><Text className="eyebrow">{measurement.codigoPunto} · {measurement.tipoPunto}</Text>
          <Title order={3}>{measurement.nombrePunto}</Title>
          <Text c="dimmed" size="xs">{measurement.habitacionNombre ?? 'Medición general'} · Mínimo {measurement.minimoAplicado} {measurement.unidadAplicada}
            {measurement.obligatoria ? ' · Obligatoria' : ' · Opcional'}</Text></div>
        <Badge color={resultColor(measurement.resultado)} variant="light">{measurement.resultado}</Badge>
      </div>
      {canRecord ? (
        <form onSubmit={form.handleSubmit(values => onSave(measurement.id,
          values.valor === '' ? null : Number(values.valor), optionalText(values.observaciones)))} noValidate>
          <div className="measurement-input-grid">
            <TextInput type="number" step="0.001" min={0} label={`Valor (${measurement.unidadAplicada})`}
              {...form.register('valor')} error={form.formState.errors.valor?.message} />
            <TextInput label="Observaciones" {...form.register('observaciones')} error={form.formState.errors.observaciones?.message} />
          </div>
          <div className="measurement-save-row"><Button type="submit" size="xs" loading={saving}>Guardar medición</Button></div>
        </form>
      ) : <Text size="sm" mt="md">Valor registrado: {measurement.valor ?? 'Pendiente'} {measurement.valor !== null ? measurement.unidadAplicada : ''}</Text>}
    </Paper>
  )
}

function LoadingState({ message }: { message: string }) {
  return <div className="works-loading" aria-live="polite"><Loader color="teal" /><Text c="dimmed">{message}</Text></div>
}

function statusColor(status: EstadoInspeccion): string {
  if (status === 'Favorable') return 'teal'
  if (status === 'Desfavorable') return 'red'
  return 'yellow'
}

function resultColor(result: MedicionDto['resultado']): string {
  if (result === 'Favorable') return 'teal'
  if (result === 'Desfavorable') return 'red'
  return 'yellow'
}

function formatDate(value: string): string {
  const [year, month, day] = value.split('-').map(Number)
  return new Date(year, month - 1, day).toLocaleDateString('es-ES', { day: '2-digit', month: 'short', year: 'numeric' })
}

function formatDateTime(value: string): string {
  return new Date(value).toLocaleString('es-ES', { dateStyle: 'short', timeStyle: 'short' })
}

function optionalText(value: string): string | null {
  const trimmed = value.trim()
  return trimmed || null
}

function errorMessage(error: unknown): string {
  if (error instanceof ApiError && error.status === 409) {
    return 'No se puede completar la operación por un conflicto con datos existentes.'
  }
  return error instanceof Error ? error.message : 'Se produjo un error inesperado.'
}