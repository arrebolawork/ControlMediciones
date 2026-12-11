import { zodResolver } from '@hookform/resolvers/zod'
import { Button, Group, Loader, Modal, Select, Stack, Text, TextInput, Textarea } from '@mantine/core'
import { useQuery } from '@tanstack/react-query'
import { useEffect } from 'react'
import { Controller, useFieldArray, useForm } from 'react-hook-form'
import { z } from 'zod'
import { ApiError } from '../../lib/api'
import { TimedAlert } from '../notifications/TimedAlert'
import type { ManoDto, PortalDto, ViviendaDto } from './types'
import { normativaApi } from '../normativa/normativaApi'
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

const roomConfigSchema = z.object({
  habitaciones: z.array(z.object({
    nombre: z.string().trim().min(1, 'El nombre es obligatorio.').max(80, 'Máximo 80 caracteres.'),
    tipoHabitacionId: z.string(),
  })).min(1, 'Debe haber al menos una habitación.').max(20, 'Máximo 20 habitaciones.'),
}).superRefine((values, context) => {
  const names = values.habitaciones.map(room => room.nombre.trim().toLocaleLowerCase())
  if (new Set(names).size !== names.length) {
    context.addIssue({ code: 'custom', path: ['habitaciones'], message: 'Los nombres de las habitaciones no pueden repetirse.' })
  }
})

type RoomConfigForm = z.infer<typeof roomConfigSchema>

export function HabitacionesFormModal({ opened, viviendaId, viviendaName, onClose, onSubmit, saving }: {
  opened: boolean
  viviendaId: string
  viviendaName: string
  saving: boolean
  onClose: () => void
  onSubmit: (habitaciones: { nombre: string; tipoHabitacionId: string | null }[]) => void
}) {
  const roomsQuery = useQuery({
    queryKey: ['habitaciones', viviendaId],
    queryFn: () => worksApi.listHabitaciones(viviendaId),
    enabled: opened,
  })
  const typesQuery = useQuery({
    queryKey: ['tipos-habitacion'],
    queryFn: normativaApi.listTiposHabitacion,
    enabled: opened,
  })
  const form = useForm<RoomConfigForm>({
    resolver: zodResolver(roomConfigSchema),
    defaultValues: { habitaciones: [{ nombre: '', tipoHabitacionId: '' }] },
  })
  const rooms = useFieldArray({ control: form.control, name: 'habitaciones' })

  useEffect(() => {
    if (opened && roomsQuery.data) {
      form.reset({ habitaciones: roomsQuery.data.map(room => ({
        nombre: room.nombre,
        tipoHabitacionId: room.tipoHabitacionId ?? '',
      })) })
    }
  }, [form, opened, roomsQuery.data])

  const submit = form.handleSubmit(values => onSubmit(values.habitaciones.map(room => ({
    nombre: room.nombre.trim(), tipoHabitacionId: room.tipoHabitacionId || null,
  }))))

  return (
    <Modal opened={opened} onClose={onClose} title={`Habitaciones de ${viviendaName}`} centered>
      {roomsQuery.isPending || typesQuery.isPending ? (
        <div className="works-loading"><Loader color="teal" /><Text c="dimmed">Cargando habitaciones…</Text></div>
      ) : roomsQuery.isError || typesQuery.isError ? (
        <TimedAlert title="No se pudieron cargar los datos" resetKey={roomsQuery.errorUpdatedAt || typesQuery.errorUpdatedAt}>
          {roomsError(roomsQuery.error ?? typesQuery.error)}
        </TimedAlert>
      ) : (
        <form onSubmit={submit} noValidate>
          <Stack gap="sm">
            <div className="room-config-list">
              {rooms.fields.map((field, index) => (
                <div className="room-config-row" key={field.id}>
                  <TextInput label={`Habitación ${index + 1}`} required {...form.register(`habitaciones.${index}.nombre`)}
                    error={form.formState.errors.habitaciones?.[index]?.nombre?.message} />
                  <Controller control={form.control} name={`habitaciones.${index}.tipoHabitacionId`}
                    render={({ field: typeField }) => <Select label="Tipo" clearable placeholder="Sin tipo específico"
                      data={typesQuery.data.filter(type => type.activo).map(type => ({ value: type.id, label: type.nombre }))}
                      value={typeField.value || null} onChange={value => typeField.onChange(value ?? '')} />} />
                  {rooms.fields.length > 1 && <Button className="room-remove-button" type="button" variant="subtle" color="red"
                    aria-label={`Eliminar habitación ${index + 1}`} onClick={() => rooms.remove(index)}>Quitar</Button>}
                </div>
              ))}
            </div>
            {form.formState.errors.habitaciones?.root?.message && <Text c="red" size="xs">{form.formState.errors.habitaciones.root.message}</Text>}
            {form.formState.errors.habitaciones?.message && <Text c="red" size="xs">{form.formState.errors.habitaciones.message}</Text>}
            {rooms.fields.length < 20 && <Button type="button" variant="light" onClick={() => rooms.append({ nombre: '', tipoHabitacionId: '' })}>Añadir habitación</Button>}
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

function roomsError(error: unknown): string {
  if (error instanceof ApiError) return error.message
  return 'Inténtalo de nuevo más tarde.'
}
