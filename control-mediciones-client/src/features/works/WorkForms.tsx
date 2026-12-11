import { zodResolver } from '@hookform/resolvers/zod'
import { Alert, Button, Group, Loader, Modal, Select, Stack, Text, TextInput, Textarea } from '@mantine/core'
import { useQuery } from '@tanstack/react-query'
import { useEffect } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { z } from 'zod'
import { ApiError } from '../../lib/api'
import type { EstadoVivienda, HabitacionDto, ManoDto, PortalDto, ViviendaDto } from './types'
import { worksApi } from './worksApi'

const portalSchema = z.object({
  nombre: z.string().trim().min(1, 'El nombre es obligatorio.').max(80, 'Máximo 80 caracteres.'),
  observaciones: z.string().max(1000, 'Máximo 1000 caracteres.'),
})

type PortalValues = z.infer<typeof portalSchema>

export function PortalFormModal({ opened, portal, saving, onClose, onSubmit }: {
  opened: boolean
  portal: PortalDto | null
  saving: boolean
  onClose: () => void
  onSubmit: (values: { nombre: string; observaciones: string | null }) => void
}) {
  const form = useForm<PortalValues>({ resolver: zodResolver(portalSchema), defaultValues: { nombre: '', observaciones: '' } })

  useEffect(() => {
    if (opened) form.reset({ nombre: portal?.nombre ?? '', observaciones: portal?.observaciones ?? '' })
  }, [form, opened, portal])

  return (
    <Modal opened={opened} onClose={onClose} title={portal ? 'Editar portal' : 'Nuevo portal'} centered>
      <form onSubmit={form.handleSubmit(values => onSubmit({
        nombre: values.nombre.trim(), observaciones: optionalText(values.observaciones),
      }))} noValidate>
        <Stack gap="sm">
          <TextInput label="Nombre o número de portal" required {...form.register('nombre')} error={form.formState.errors.nombre?.message} />
          <Textarea label="Observaciones" minRows={2} autosize {...form.register('observaciones')} error={form.formState.errors.observaciones?.message} />
          <FormActions saving={saving} onClose={onClose} submitLabel={portal ? 'Guardar cambios' : 'Crear portal'} />
        </Stack>
      </form>
    </Modal>
  )
}

const manoSchema = z.object({
  nombre: z.string().trim().min(1, 'El nombre es obligatorio.').max(80, 'Máximo 80 caracteres.'),
  numeroHabitacionesPredeterminado: z.coerce.number().int().min(1, 'Debe haber al menos una habitación.').max(20, 'Máximo 20 habitaciones.'),
})

type ManoValuesInput = z.input<typeof manoSchema>
type ManoValues = z.output<typeof manoSchema>

export function ManoFormModal({ opened, mano, saving, onClose, onSubmit }: {
  opened: boolean
  mano: ManoDto | null
  saving: boolean
  onClose: () => void
  onSubmit: (values: { nombre: string; numeroHabitacionesPredeterminado: number }) => void
}) {
  const form = useForm<ManoValuesInput, unknown, ManoValues>({
    resolver: zodResolver(manoSchema),
    defaultValues: { nombre: '', numeroHabitacionesPredeterminado: 3 },
  })

  useEffect(() => {
    if (opened) form.reset({
      nombre: mano?.nombre ?? '',
      numeroHabitacionesPredeterminado: mano?.numeroHabitacionesPredeterminado ?? 3,
    })
  }, [form, mano, opened])

  return (
    <Modal opened={opened} onClose={onClose} title={mano ? 'Editar mano o escalera' : 'Nueva mano o escalera'} centered>
      <form onSubmit={form.handleSubmit(values => onSubmit({
        nombre: values.nombre.trim(), numeroHabitacionesPredeterminado: values.numeroHabitacionesPredeterminado,
      }))} noValidate>
        <Stack gap="sm">
          <TextInput label="Nombre o referencia" required {...form.register('nombre')} error={form.formState.errors.nombre?.message} />
          <TextInput type="number" min={1} max={20} label="Habitaciones predeterminadas" required
            {...form.register('numeroHabitacionesPredeterminado')} error={form.formState.errors.numeroHabitacionesPredeterminado?.message} />
          <Text size="xs" c="dimmed">Las viviendas nuevas heredarán esta configuración; las existentes no se modificarán.</Text>
          <FormActions saving={saving} onClose={onClose} submitLabel={mano ? 'Guardar cambios' : 'Crear mano'} />
        </Stack>
      </form>
    </Modal>
  )
}

const viviendaSchema = z.object({
  planta: z.coerce.number().int().min(-10).max(200),
  puerta: z.string().trim().min(1, 'La puerta es obligatoria.').max(20, 'Máximo 20 caracteres.'),
  observaciones: z.string().max(2000, 'Máximo 2000 caracteres.'),
  estado: z.enum(['Activa', 'Inactiva']),
})

type ViviendaValuesInput = z.input<typeof viviendaSchema>
type ViviendaValues = z.output<typeof viviendaSchema>

export function ViviendaFormModal({ opened, vivienda, saving, onClose, onSubmit }: {
  opened: boolean
  vivienda: ViviendaDto | null
  saving: boolean
  onClose: () => void
  onSubmit: (values: ViviendaValues) => void
}) {
  const form = useForm<ViviendaValuesInput, unknown, ViviendaValues>({
    resolver: zodResolver(viviendaSchema),
    defaultValues: { planta: 0, puerta: '', observaciones: '', estado: 'Activa' },
  })

  useEffect(() => {
    if (opened) form.reset({
      planta: vivienda?.planta ?? 0,
      puerta: vivienda?.puerta ?? '',
      observaciones: vivienda?.observaciones ?? '',
      estado: vivienda?.estado ?? 'Activa',
    })
  }, [form, opened, vivienda])

  return (
    <Modal opened={opened} onClose={onClose} title={vivienda ? 'Editar vivienda' : 'Nueva vivienda'} centered>
      <form onSubmit={form.handleSubmit(values => onSubmit({ ...values, puerta: values.puerta.trim() }))} noValidate>
        <Stack gap="sm">
          <div className="dwelling-form-grid">
            <TextInput type="number" label="Planta" required {...form.register('planta')} error={form.formState.errors.planta?.message} />
            <TextInput label="Puerta" required {...form.register('puerta')} error={form.formState.errors.puerta?.message} />
          </div>
          {vivienda && (
            <Controller control={form.control} name="estado" render={({ field, fieldState }) => (
              <Select label="Estado" data={[
                { value: 'Activa', label: 'Activa' },
                { value: 'Inactiva', label: 'Inactiva' },
              ]} value={field.value} onChange={value => value && field.onChange(value)} error={fieldState.error?.message} />
            )} />
          )}
          <Textarea label="Observaciones" minRows={2} autosize {...form.register('observaciones')} error={form.formState.errors.observaciones?.message} />
          <FormActions saving={saving} onClose={onClose} submitLabel={vivienda ? 'Guardar cambios' : 'Crear vivienda'} />
        </Stack>
      </form>
    </Modal>
  )
}

const roomNamesSchema = z.string().superRefine((value, context) => {
  const names = normalizedNames(value)
  if (names.length < 1 || names.length > 20) {
    context.addIssue({ code: 'custom', message: 'Introduce entre 1 y 20 habitaciones.' })
  }
  if (new Set(names.map(name => name.toLocaleLowerCase())).size !== names.length) {
    context.addIssue({ code: 'custom', message: 'Los nombres de las habitaciones no pueden repetirse.' })
  }
  if (names.some(name => name.length > 80)) {
    context.addIssue({ code: 'custom', message: 'Cada nombre admite hasta 80 caracteres.' })
  }
})

export function HabitacionesFormModal({ opened, viviendaId, viviendaName, onClose, onSubmit, saving }: {
  opened: boolean
  viviendaId: string
  viviendaName: string
  saving: boolean
  onClose: () => void
  onSubmit: (names: string[]) => void
}) {
  const roomsQuery = useQuery({
    queryKey: ['habitaciones', viviendaId],
    queryFn: () => worksApi.listHabitaciones(viviendaId),
    enabled: opened,
  })
  const form = useForm<{ nombres: string }>({ resolver: zodResolver(z.object({ nombres: roomNamesSchema })) })

  useEffect(() => {
    if (opened && roomsQuery.data) {
      form.reset({ nombres: roomsQuery.data.map(room => room.nombre).join('\n') })
    }
  }, [form, opened, roomsQuery.data])

  const submit = form.handleSubmit(values => onSubmit(normalizedNames(values.nombres)))

  return (
    <Modal opened={opened} onClose={onClose} title={`Habitaciones de ${viviendaName}`} centered>
      {roomsQuery.isPending ? (
        <div className="works-loading"><Loader color="teal" /><Text c="dimmed">Cargando habitaciones…</Text></div>
      ) : roomsQuery.isError ? (
        <Alert color="red" role="alert" title="No se pudieron cargar las habitaciones">{roomsError(roomsQuery.error)}</Alert>
      ) : (
        <form onSubmit={submit} noValidate>
          <Stack gap="sm">
            <Textarea label="Una habitación por línea" minRows={5} autosize {...form.register('nombres')}
              error={form.formState.errors.nombres?.message} />
            <Text size="xs" c="dimmed">Cambiar esta lista no modifica las mediciones históricas ya registradas.</Text>
            <FormActions saving={saving} onClose={onClose} submitLabel="Guardar habitaciones" />
          </Stack>
        </form>
      )}
    </Modal>
  )
}

function FormActions({ saving, onClose, submitLabel }: { saving: boolean; onClose: () => void; submitLabel: string }) {
  return (
    <Group justify="flex-end" mt="sm" wrap="wrap">
      <Button type="button" variant="default" onClick={onClose}>Cancelar</Button>
      <Button type="submit" loading={saving}>{submitLabel}</Button>
    </Group>
  )
}

function optionalText(value: string): string | null {
  const trimmed = value.trim()
  return trimmed || null
}

function normalizedNames(value: string): string[] {
  return value.split('\n').map(name => name.trim()).filter(Boolean)
}

function roomsError(error: unknown): string {
  if (error instanceof ApiError) return error.message
  return 'Inténtalo de nuevo más tarde.'
}

export type { EstadoVivienda, HabitacionDto }