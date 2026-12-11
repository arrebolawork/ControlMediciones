import { zodResolver } from '@hookform/resolvers/zod'
import { Button, Group, Modal, Select, Stack, TextInput, Textarea } from '@mantine/core'
import { useEffect } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { z } from 'zod'
import type { EstadoObra, ObraDto } from './types'
import type { ObraInput, ObraUpdateInput } from './worksApi'

const estados: { value: EstadoObra; label: string }[] = [
  { value: 'Planificada', label: 'Planificada' },
  { value: 'EnCurso', label: 'En curso' },
  { value: 'Completada', label: 'Completada' },
  { value: 'Cancelada', label: 'Cancelada' },
]

const obraSchema = z.object({
  nombre: z.string().trim().min(1, 'El nombre es obligatorio.').max(160, 'Máximo 160 caracteres.'),
  cliente: z.string().max(160, 'Máximo 160 caracteres.'),
  direccion: z.string().max(300, 'Máximo 300 caracteres.'),
  fechaInicio: z.string(),
  fechaLimiteEntrega: z.string(),
  estado: z.enum(['Planificada', 'EnCurso', 'Completada', 'Cancelada']),
  observaciones: z.string().max(2000, 'Máximo 2000 caracteres.'),
}).superRefine((values, context) => {
  if (values.fechaInicio && values.fechaLimiteEntrega && values.fechaLimiteEntrega < values.fechaInicio) {
    context.addIssue({
      code: 'custom',
      path: ['fechaLimiteEntrega'],
      message: 'La fecha límite no puede ser anterior a la fecha de inicio.',
    })
  }
})

type ObraFormValues = z.infer<typeof obraSchema>

interface ObraFormModalProps {
  opened: boolean
  obra: ObraDto | null
  saving: boolean
  onClose: () => void
  onSubmit: (id: string | null, input: ObraInput | ObraUpdateInput) => void
}

export function ObraFormModal({ opened, obra, saving, onClose, onSubmit }: ObraFormModalProps) {
  const form = useForm<ObraFormValues>({
    resolver: zodResolver(obraSchema),
    defaultValues: emptyValues,
  })

  useEffect(() => {
    if (opened) {
      form.reset(obra ? {
        nombre: obra.nombre,
        cliente: obra.cliente ?? '',
        direccion: obra.direccion ?? '',
        fechaInicio: obra.fechaInicio ?? '',
        fechaLimiteEntrega: obra.fechaLimiteEntrega ?? '',
        estado: obra.estado,
        observaciones: obra.observaciones ?? '',
      } : emptyValues)
    }
  }, [form, obra, opened])

  const handleSubmit = form.handleSubmit((values) => {
    const input: ObraInput = {
      nombre: values.nombre.trim(),
      cliente: normalizeOptional(values.cliente),
      direccion: normalizeOptional(values.direccion),
      fechaInicio: normalizeOptional(values.fechaInicio),
      fechaLimiteEntrega: normalizeOptional(values.fechaLimiteEntrega),
      observaciones: normalizeOptional(values.observaciones),
    }
    onSubmit(obra?.id ?? null, obra ? { ...input, estado: values.estado } : input)
  })

  return (
    <Modal opened={opened} onClose={onClose} title={obra ? 'Editar obra' : 'Nueva obra'} centered>
      <form onSubmit={handleSubmit} noValidate>
        <Stack gap="sm">
          <TextInput label="Nombre de la obra" required {...form.register('nombre')}
            error={form.formState.errors.nombre?.message} />
          <TextInput label="Cliente" {...form.register('cliente')}
            error={form.formState.errors.cliente?.message} />
          <TextInput label="Dirección" {...form.register('direccion')}
            error={form.formState.errors.direccion?.message} />
          <div className="work-form-date-grid">
            <TextInput type="date" label="Fecha de inicio" {...form.register('fechaInicio')} />
            <TextInput type="date" label="Fecha límite de entrega" {...form.register('fechaLimiteEntrega')}
              error={form.formState.errors.fechaLimiteEntrega?.message} />
          </div>
          {obra && (
            <Controller
              control={form.control}
              name="estado"
              render={({ field, fieldState }) => (
                <Select label="Estado" data={estados} value={field.value} onChange={(value) => value && field.onChange(value)}
                  error={fieldState.error?.message} />
              )}
            />
          )}
          <Textarea label="Observaciones" minRows={3} autosize {...form.register('observaciones')}
            error={form.formState.errors.observaciones?.message} />
          <Group justify="flex-end" mt="sm" wrap="wrap">
            <Button type="button" variant="default" onClick={onClose}>Cancelar</Button>
            <Button type="submit" loading={saving}>{obra ? 'Guardar cambios' : 'Crear obra'}</Button>
          </Group>
        </Stack>
      </form>
    </Modal>
  )
}

const emptyValues: ObraFormValues = {
  nombre: '',
  cliente: '',
  direccion: '',
  fechaInicio: '',
  fechaLimiteEntrega: '',
  estado: 'Planificada',
  observaciones: '',
}

function normalizeOptional(value: string): string | null {
  const trimmed = value.trim()
  return trimmed || null
}