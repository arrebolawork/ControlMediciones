import { zodResolver } from '@hookform/resolvers/zod'
import { Badge, Button, Checkbox, Group, Loader, Modal, Paper, Select, Stack, Tabs, Text, TextInput, Title } from '@mantine/core'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect, useState } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { z } from 'zod'
import { ApiError, type AuthSession } from '../../lib/api'
import { TimedAlert } from '../notifications/TimedAlert'
import { useFeedback } from '../notifications/useFeedback'
import type { PuntoMedicionDto, ReglaNormativaDto, TipoHabitacionDto, TipoPuntoMedicion, VersionNormativaDto, VersionRuleInput } from './normativaApi'
import { normativaApi } from './normativaApi'

export function NormativaPage({ session }: { session: AuthSession }) {
  const [tab, setTab] = useState<string | null>('versiones')
  const [actionError, setActionError] = useState<string | null>(null)
  const [tipoHabitacionForm, setTipoHabitacionForm] = useState<TipoHabitacionDto | null | false>(false)
  const [puntoForm, setPuntoForm] = useState<PuntoMedicionDto | null | false>(false)
  const [versionForm, setVersionForm] = useState<VersionNormativaDto | null | false>(false)
  const [reglaForm, setReglaForm] = useState<{ versionId: string; regla: ReglaNormativaDto | null } | false>(false)
  const queryClient = useQueryClient()
  const notify = useFeedback()
  const canManage = session.roles.includes('Administrador') || session.roles.includes('Supervisor')

  const tiposQuery = useQuery({ queryKey: ['tipos-habitacion'], queryFn: normativaApi.listTiposHabitacion })
  const puntosQuery = useQuery({ queryKey: ['puntos-medicion'], queryFn: normativaApi.listPuntosMedicion })
  const versionesQuery = useQuery({ queryKey: ['versiones-normativa'], queryFn: normativaApi.listVersiones })

  const tipoMutation = useMutation({
    mutationFn: ({ id, values }: { id: string | null; values: { codigo: string; nombre: string; activo: boolean } }) =>
      id ? normativaApi.updateTipoHabitacion(id, values) : normativaApi.createTipoHabitacion(values),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['tipos-habitacion'] })
      setTipoHabitacionForm(false)
      setActionError(null)
      notify('Tipo de habitación guardado.', 'success')
    },
    onError: error => setActionError(errorMessage(error)),
  })
  const puntoMutation = useMutation({
    mutationFn: ({ id, values }: { id: string | null; values: {
      codigo: string; nombre: string; tipo: TipoPuntoMedicion; unidad: string; tipoHabitacionId: string | null; activo: boolean
    } }) => id ? normativaApi.updatePuntoMedicion(id, values) : normativaApi.createPuntoMedicion(values),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['puntos-medicion'] })
      setPuntoForm(false)
      setActionError(null)
      notify('Punto de medición guardado.', 'success')
    },
    onError: error => setActionError(errorMessage(error)),
  })
  const versionMutation = useMutation({
    mutationFn: ({ id, values }: { id: string | null; values: {
      codigo: string; nombre: string; vigenteDesde: string; vigenteHasta: string | null; reglas: VersionRuleInput[]
    } }) => id
      ? normativaApi.updateVersion(id, values)
      : normativaApi.createVersion(values),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['versiones-normativa'] })
      setVersionForm(false)
      setActionError(null)
      notify('Versión normativa guardada.', 'success')
    },
    onError: error => setActionError(errorMessage(error)),
  })
  const reglaMutation = useMutation({
    mutationFn: ({ versionId, regla, values }: {
      versionId: string; regla: ReglaNormativaDto | null; values: VersionRuleInput
    }) => regla
      ? normativaApi.updateRegla(regla.id, values)
      : normativaApi.addRegla(versionId, values),
    onSuccess: async (_, variables) => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: ['reglas-version', variables.versionId] }),
        queryClient.invalidateQueries({ queryKey: ['versiones-normativa'] }),
      ])
      setReglaForm(false)
      setActionError(null)
      notify('Regla normativa guardada.', 'success')
    },
    onError: error => setActionError(errorMessage(error)),
  })
  const statusMutation = useMutation({
    mutationFn: ({ id, action }: { id: string; action: 'activar' | 'archivar' }) =>
      action === 'activar' ? normativaApi.activateVersion(id) : normativaApi.archiveVersion(id),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['versiones-normativa'] })
      setActionError(null)
      notify('Estado de versión normativa actualizado.', 'success')
    },
    onError: error => setActionError(errorMessage(error)),
  })

  return (
    <section className="normativa-page" aria-labelledby="normativa-title">
      <div className="page-heading">
        <div>
          <Text className="eyebrow">CONFIGURACIÓN TÉCNICA</Text>
          <Title id="normativa-title" order={1} className="page-title">Normativa y puntos de medida</Title>
          <Text c="dimmed" mt="xs">Versiona mínimos y unidades; las inspecciones guardan el criterio aplicado.</Text>
        </div>
      </div>
      {actionError && <TimedAlert mb="md">{actionError}</TimedAlert>}
      <Tabs value={tab} onChange={setTab} keepMounted={false}>
        <Tabs.List className="normativa-tabs">
          <Tabs.Tab value="versiones">Versiones</Tabs.Tab>
          <Tabs.Tab value="puntos">Puntos de medición</Tabs.Tab>
          <Tabs.Tab value="habitaciones">Tipos de habitación</Tabs.Tab>
        </Tabs.List>

        <Tabs.Panel value="versiones" pt="md">
          <div className="normativa-section-heading">
            <div><Title order={2}>Versiones normativas</Title><Text size="sm" c="dimmed">Las versiones activas no se editan por regla: crea un borrador para cambiar mínimos.</Text></div>
            {canManage && <Button onClick={() => setVersionForm(null)}>Nueva versión</Button>}
          </div>
          {versionesQuery.isPending ? <LoadingState /> : versionesQuery.isError ? (
            <TimedAlert resetKey={versionesQuery.errorUpdatedAt}>{errorMessage(versionesQuery.error)}</TimedAlert>
          ) : versionesQuery.data.length === 0 ? (
            <EmptyState title="No hay versiones normativas" detail="Crea un borrador y añade reglas para activarlo." />
          ) : (
            <div className="normativa-list">
              {versionesQuery.data.map(version => (
                <VersionCard key={version.id} version={version} canManage={canManage}
                  onEdit={() => setVersionForm(version)} onAddRule={() => setReglaForm({ versionId: version.id, regla: null })}
                  onEditRule={regla => setReglaForm({ versionId: version.id, regla })}
                  onActivate={() => statusMutation.mutate({ id: version.id, action: 'activar' })}
                  onArchive={() => statusMutation.mutate({ id: version.id, action: 'archivar' })}
                  updating={statusMutation.isPending} />
              ))}
            </div>
          )}
        </Tabs.Panel>

        <Tabs.Panel value="puntos" pt="md">
          <div className="normativa-section-heading">
            <div><Title order={2}>Puntos de medición</Title><Text size="sm" c="dimmed">Catálogo de admisión y extracción, opcionalmente asociado a un tipo de habitación.</Text></div>
            {canManage && <Button onClick={() => setPuntoForm(null)}>Nuevo punto</Button>}
          </div>
          {puntosQuery.isPending ? <LoadingState /> : puntosQuery.isError ? (
            <TimedAlert resetKey={puntosQuery.errorUpdatedAt}>{errorMessage(puntosQuery.error)}</TimedAlert>
          ) : puntosQuery.data.length === 0 ? (
            <EmptyState title="No hay puntos configurados" detail="Añade los puntos que se medirán en las inspecciones." />
          ) : (
            <div className="normativa-grid">
              {puntosQuery.data.map(point => (
                <Paper className="normativa-card" radius="md" p="md" withBorder key={point.id}>
                  <div className="normativa-card-heading"><strong>{point.nombre}</strong><Badge variant="light">{point.tipo}</Badge></div>
                  <Text size="xs" c="dimmed" mt="xs">{point.codigo} · Unidad base: {point.unidad}</Text>
                  <Text size="xs" c="dimmed">{point.tipoHabitacionNombre ?? 'Aplicable a toda la vivienda'}</Text>
                  <Group justify="space-between" mt="md">
                    <Badge color={point.activo ? 'teal' : 'gray'} variant="light">{point.activo ? 'Activo' : 'Inactivo'}</Badge>
                    {canManage && <Button size="xs" variant="default" onClick={() => setPuntoForm(point)}>Editar</Button>}
                  </Group>
                </Paper>
              ))}
            </div>
          )}
        </Tabs.Panel>

        <Tabs.Panel value="habitaciones" pt="md">
          <div className="normativa-section-heading">
            <div><Title order={2}>Tipos de habitación</Title><Text size="sm" c="dimmed">Los puntos pueden aplicarse a toda la vivienda o solo a un tipo.</Text></div>
            {canManage && <Button onClick={() => setTipoHabitacionForm(null)}>Nuevo tipo</Button>}
          </div>
          {tiposQuery.isPending ? <LoadingState /> : tiposQuery.isError ? (
            <TimedAlert resetKey={tiposQuery.errorUpdatedAt}>{errorMessage(tiposQuery.error)}</TimedAlert>
          ) : tiposQuery.data.length === 0 ? (
            <EmptyState title="No hay tipos de habitación" detail="Crea tipos como dormitorio, salón o baño para asociar puntos." />
          ) : (
            <div className="normativa-grid">
              {tiposQuery.data.map(tipo => (
                <Paper className="normativa-card" radius="md" p="md" withBorder key={tipo.id}>
                  <div className="normativa-card-heading"><strong>{tipo.nombre}</strong><Badge variant="light">{tipo.codigo}</Badge></div>
                  <Group justify="space-between" mt="md">
                    <Badge color={tipo.activo ? 'teal' : 'gray'} variant="light">{tipo.activo ? 'Activo' : 'Inactivo'}</Badge>
                    {canManage && <Button size="xs" variant="default" onClick={() => setTipoHabitacionForm(tipo)}>Editar</Button>}
                  </Group>
                </Paper>
              ))}
            </div>
          )}
        </Tabs.Panel>
      </Tabs>

      <TipoHabitacionModal opened={tipoHabitacionForm !== false} tipo={tipoHabitacionForm || null}
        saving={tipoMutation.isPending} onClose={() => setTipoHabitacionForm(false)} onSubmit={values =>
          tipoMutation.mutate({ id: tipoHabitacionForm ? tipoHabitacionForm.id : null, values })} />
      <PuntoMedicionModal opened={puntoForm !== false} punto={puntoForm || null} tipos={tiposQuery.data ?? []}
        saving={puntoMutation.isPending} onClose={() => setPuntoForm(false)} onSubmit={values =>
          puntoMutation.mutate({ id: puntoForm ? puntoForm.id : null, values })} />
      <VersionModal opened={versionForm !== false} version={versionForm || null}
        saving={versionMutation.isPending} onClose={() => setVersionForm(false)} onSubmit={values =>
          versionMutation.mutate({ id: versionForm ? versionForm.id : null, values })} />
      {reglaForm && <ReglaModal opened regla={reglaForm.regla}
        puntos={puntosQuery.data ?? []} saving={reglaMutation.isPending} onClose={() => setReglaForm(false)}
        onSubmit={values => reglaMutation.mutate({ ...reglaForm, values })} />}
    </section>
  )
}

function VersionCard({ version, canManage, onEdit, onAddRule, onEditRule, onActivate, onArchive, updating }: {
  version: VersionNormativaDto
  canManage: boolean
  onEdit: () => void
  onAddRule: () => void
  onEditRule: (rule: ReglaNormativaDto) => void
  onActivate: () => void
  onArchive: () => void
  updating: boolean
}) {
  const [expanded, setExpanded] = useState(false)
  const rulesQuery = useQuery({
    queryKey: ['reglas-version', version.id],
    queryFn: () => normativaApi.listReglas(version.id),
    enabled: expanded,
  })

  return (
    <article className="normativa-version-card">
      <div className="normativa-version-top">
        <button className="normativa-version-toggle" aria-expanded={expanded} onClick={() => setExpanded(!expanded)}>
          <span className="portal-expand-icon" aria-hidden="true">{expanded ? '−' : '+'}</span>
          <span><strong>{version.codigo} · {version.nombre}</strong><small>{version.reglaCount} reglas · Vigencia desde {formatDate(version.vigenteDesde)}</small></span>
        </button>
        <div className="normativa-version-actions">
          <Badge color={version.estado === 'Vigente' ? 'teal' : version.estado === 'Archivada' ? 'gray' : 'yellow'} variant="light">{version.estado}</Badge>
          {canManage && version.estado !== 'Archivada' && <Button size="xs" variant="default" onClick={onEdit}>Editar vigencia</Button>}
          {canManage && version.estado === 'Borrador' && <Button size="xs" loading={updating} disabled={version.reglaCount === 0} onClick={onActivate}>Activar</Button>}
          {canManage && version.estado === 'Vigente' && <Button size="xs" variant="subtle" color="red" loading={updating} onClick={onArchive}>Archivar</Button>}
        </div>
      </div>
      {expanded && <div className="normativa-version-rules">
        <div className="normativa-section-heading normativa-section-heading--compact">
          <div><Title order={3}>Reglas de la versión</Title><Text size="xs" c="dimmed">Cada regla queda copiada en las nuevas inspecciones.</Text></div>
          {canManage && version.estado === 'Borrador' && <Button size="xs" onClick={onAddRule}>Añadir regla</Button>}
        </div>
        {rulesQuery.isPending ? <LoadingState /> : rulesQuery.isError ? <TimedAlert resetKey={rulesQuery.errorUpdatedAt}>{errorMessage(rulesQuery.error)}</TimedAlert> : rulesQuery.data.length === 0 ? (
          <Text size="sm" c="dimmed">Esta versión todavía no tiene reglas.</Text>
        ) : (
          <div className="normativa-rules-list">
            {rulesQuery.data.map(rule => <div className="normativa-rule-row" key={rule.id}>
              <span><strong>{rule.puntoCodigo} · {rule.puntoNombre}</strong><small>Mínimo {rule.minimo} {rule.unidad} · {rule.obligatoria ? 'Obligatoria' : 'Opcional'}</small></span>
              {canManage && version.estado === 'Borrador' && <Button size="xs" variant="default" onClick={() => onEditRule(rule)}>Editar</Button>}
            </div>)}
          </div>
        )}
      </div>}
    </article>
  )
}

function TipoHabitacionModal({ opened, tipo, saving, onClose, onSubmit }: {
  opened: boolean
  tipo: TipoHabitacionDto | null
  saving: boolean
  onClose: () => void
  onSubmit: (values: { codigo: string; nombre: string; activo: boolean }) => void
}) {
  const form = useForm({ resolver: zodResolver(z.object({
    codigo: z.string().trim().min(1, 'Introduce un código.').max(40),
    nombre: z.string().trim().min(1, 'Introduce un nombre.').max(100),
    activo: z.boolean(),
  })), defaultValues: { codigo: '', nombre: '', activo: true } })
  useEffect(() => {
    if (opened) form.reset({ codigo: tipo?.codigo ?? '', nombre: tipo?.nombre ?? '', activo: tipo?.activo ?? true })
  }, [form, opened, tipo])
  return <Modal opened={opened} onClose={onClose} title={tipo ? 'Editar tipo de habitación' : 'Nuevo tipo de habitación'} centered>
    <form onSubmit={form.handleSubmit(values => onSubmit({ ...values, codigo: values.codigo.trim(), nombre: values.nombre.trim() }))} noValidate>
      <Stack gap="sm"><TextInput label="Código" required {...form.register('codigo')} error={form.formState.errors.codigo?.message} />
        <TextInput label="Nombre" required {...form.register('nombre')} error={form.formState.errors.nombre?.message} />
        {tipo && <Controller control={form.control} name="activo" render={({ field }) => <Checkbox label="Activo" checked={field.value} onChange={event => field.onChange(event.currentTarget.checked)} />} />}
        <FormActions saving={saving} onClose={onClose} submitLabel={tipo ? 'Guardar cambios' : 'Crear tipo'} /></Stack>
    </form>
  </Modal>
}

function PuntoMedicionModal({ opened, punto, tipos, saving, onClose, onSubmit }: {
  opened: boolean
  punto: PuntoMedicionDto | null
  tipos: TipoHabitacionDto[]
  saving: boolean
  onClose: () => void
  onSubmit: (values: { codigo: string; nombre: string; tipo: TipoPuntoMedicion; unidad: string; tipoHabitacionId: string | null; activo: boolean }) => void
}) {
  const form = useForm({ resolver: zodResolver(z.object({
    codigo: z.string().trim().min(1, 'Introduce un código.').max(40),
    nombre: z.string().trim().min(1, 'Introduce un nombre.').max(120),
    tipo: z.enum(['Admision', 'Extraccion']),
    unidad: z.string().trim().min(1, 'Introduce una unidad.').max(24),
    tipoHabitacionId: z.string(),
    activo: z.boolean(),
  })), defaultValues: { codigo: '', nombre: '', tipo: 'Admision' as TipoPuntoMedicion, unidad: 'l/s', tipoHabitacionId: '', activo: true } })
  useEffect(() => {
    if (opened) form.reset({
      codigo: punto?.codigo ?? '', nombre: punto?.nombre ?? '', tipo: punto?.tipo ?? 'Admision',
      unidad: punto?.unidad ?? 'l/s', tipoHabitacionId: punto?.tipoHabitacionId ?? '', activo: punto?.activo ?? true,
    })
  }, [form, opened, punto])
  return <Modal opened={opened} onClose={onClose} title={punto ? 'Editar punto de medición' : 'Nuevo punto de medición'} centered>
    <form onSubmit={form.handleSubmit(values => onSubmit({ ...values, codigo: values.codigo.trim(), nombre: values.nombre.trim(), unidad: values.unidad.trim(), tipoHabitacionId: values.tipoHabitacionId || null }))} noValidate>
      <Stack gap="sm"><TextInput label="Código" required {...form.register('codigo')} error={form.formState.errors.codigo?.message} />
        <TextInput label="Nombre" required {...form.register('nombre')} error={form.formState.errors.nombre?.message} />
        <Controller control={form.control} name="tipo" render={({ field }) => <Select label="Tipo de flujo" data={[
          { value: 'Admision', label: 'Admisión' }, { value: 'Extraccion', label: 'Extracción' },
        ]} value={field.value} onChange={value => value && field.onChange(value)} />} />
        <TextInput label="Unidad" required {...form.register('unidad')} error={form.formState.errors.unidad?.message} />
        <Controller control={form.control} name="tipoHabitacionId" render={({ field }) => <Select label="Tipo de habitación" clearable placeholder="Toda la vivienda" data={tipos.filter(item => item.activo).map(item => ({ value: item.id, label: item.nombre }))} value={field.value || null} onChange={value => field.onChange(value ?? '')} />} />
        {punto && <Controller control={form.control} name="activo" render={({ field }) => <Checkbox label="Activo" checked={field.value} onChange={event => field.onChange(event.currentTarget.checked)} />} />}
        <FormActions saving={saving} onClose={onClose} submitLabel={punto ? 'Guardar cambios' : 'Crear punto'} /></Stack>
    </form>
  </Modal>
}

function VersionModal({ opened, version, saving, onClose, onSubmit }: {
  opened: boolean
  version: VersionNormativaDto | null
  saving: boolean
  onClose: () => void
  onSubmit: (values: { codigo: string; nombre: string; vigenteDesde: string; vigenteHasta: string | null; reglas: VersionRuleInput[] }) => void
}) {
  const schema = z.object({
    codigo: z.string().trim().min(1, 'Introduce un código.').max(40),
    nombre: z.string().trim().min(1, 'Introduce un nombre.').max(160),
    vigenteDesde: z.string().min(1, 'Indica la fecha de inicio.'),
    vigenteHasta: z.string(),
  }).refine(values => !values.vigenteHasta || values.vigenteHasta >= values.vigenteDesde, {
    path: ['vigenteHasta'], message: 'La fecha final no puede ser anterior a la inicial.',
  })
  const form = useForm<z.infer<typeof schema>>({ resolver: zodResolver(schema), defaultValues: {
    codigo: '', nombre: '', vigenteDesde: '', vigenteHasta: '',
  } })
  useEffect(() => {
    if (opened) form.reset({ codigo: version?.codigo ?? '', nombre: version?.nombre ?? '',
      vigenteDesde: version?.vigenteDesde ?? '', vigenteHasta: version?.vigenteHasta ?? '' })
  }, [form, opened, version])
  return <Modal opened={opened} onClose={onClose} title={version ? 'Editar versión normativa' : 'Nueva versión normativa'} centered>
    <form onSubmit={form.handleSubmit(values => onSubmit({ ...values, codigo: values.codigo.trim(), nombre: values.nombre.trim(), vigenteHasta: values.vigenteHasta || null, reglas: [] }))} noValidate>
      <Stack gap="sm"><TextInput label="Código de versión" required {...form.register('codigo')} error={form.formState.errors.codigo?.message} />
        <TextInput label="Nombre" required {...form.register('nombre')} error={form.formState.errors.nombre?.message} />
        <div className="work-form-date-grid"><TextInput type="date" label="Vigente desde" required {...form.register('vigenteDesde')} error={form.formState.errors.vigenteDesde?.message} />
          <TextInput type="date" label="Vigente hasta" {...form.register('vigenteHasta')} error={form.formState.errors.vigenteHasta?.message} /></div>
        <Text size="xs" c="dimmed">La versión se crea como borrador; añade reglas y actívala cuando esté completa.</Text>
        <FormActions saving={saving} onClose={onClose} submitLabel={version ? 'Guardar cambios' : 'Crear borrador'} /></Stack>
    </form>
  </Modal>
}

function ReglaModal({ opened, regla, puntos, saving, onClose, onSubmit }: {
  opened: boolean
  regla: ReglaNormativaDto | null
  puntos: PuntoMedicionDto[]
  saving: boolean
  onClose: () => void
  onSubmit: (values: VersionRuleInput) => void
}) {
  const form = useForm({ resolver: zodResolver(z.object({
    puntoMedicionId: z.string().min(1, 'Selecciona un punto.'),
    minimo: z.coerce.number().min(0).max(1_000_000),
    unidad: z.string().trim().min(1, 'Indica una unidad.').max(24),
    obligatoria: z.boolean(),
  })), defaultValues: { puntoMedicionId: '', minimo: 0, unidad: 'l/s', obligatoria: true } })
  useEffect(() => {
    if (opened) form.reset({ puntoMedicionId: regla?.puntoMedicionId ?? '', minimo: regla?.minimo ?? 0,
      unidad: regla?.unidad ?? 'l/s', obligatoria: regla?.obligatoria ?? true })
  }, [form, opened, regla])
  return <Modal opened={opened} onClose={onClose} title={regla ? 'Editar regla' : 'Añadir regla a la versión'} centered>
    <form onSubmit={form.handleSubmit(values => onSubmit({ ...values, unidad: values.unidad.trim() }))} noValidate>
      <Stack gap="sm"><Controller control={form.control} name="puntoMedicionId" render={({ field, fieldState }) => <Select label="Punto de medición" disabled={Boolean(regla)} data={puntos.filter(point => point.activo).map(point => ({ value: point.id, label: `${point.codigo} · ${point.nombre}` }))} value={field.value || null} onChange={value => value && field.onChange(value)} error={fieldState.error?.message} />} />
        <div className="rule-value-grid"><TextInput type="number" step="0.001" min={0} label="Valor mínimo" required {...form.register('minimo')} error={form.formState.errors.minimo?.message} />
          <TextInput label="Unidad" required {...form.register('unidad')} error={form.formState.errors.unidad?.message} /></div>
        <Controller control={form.control} name="obligatoria" render={({ field }) => <Checkbox label="Medición obligatoria" checked={field.value} onChange={event => field.onChange(event.currentTarget.checked)} />} />
        <FormActions saving={saving} onClose={onClose} submitLabel={regla ? 'Guardar regla' : 'Añadir regla'} /></Stack>
    </form>
  </Modal>
}

function FormActions({ saving, onClose, submitLabel }: { saving: boolean; onClose: () => void; submitLabel: string }) {
  return <Group justify="flex-end" mt="sm" wrap="wrap"><Button type="button" variant="default" onClick={onClose}>Cancelar</Button><Button type="submit" loading={saving}>{submitLabel}</Button></Group>
}

function LoadingState() {
  return <div className="works-loading" aria-live="polite"><Loader color="teal" /><Text c="dimmed">Cargando normativa…</Text></div>
}

function EmptyState({ title, detail }: { title: string; detail: string }) {
  return <Paper className="works-empty-state" radius="md" p="xl" withBorder><Title order={3}>{title}</Title><Text c="dimmed" mt="xs">{detail}</Text></Paper>
}

function formatDate(value: string): string {
  const [year, month, day] = value.split('-').map(Number)
  return new Date(year, month - 1, day).toLocaleDateString('es-ES', { day: '2-digit', month: 'short', year: 'numeric' })
}

function errorMessage(error: unknown): string {
  if (error instanceof ApiError && error.status === 409) return 'La operación entra en conflicto con otra versión o con datos existentes.'
  return error instanceof Error ? error.message : 'Se produjo un error inesperado.'
}