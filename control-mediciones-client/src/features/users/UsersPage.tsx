import { zodResolver } from '@hookform/resolvers/zod'
import { Badge, Button, Group, Loader, Modal, Paper, PasswordInput, Select, Stack, Text, TextInput, Title } from '@mantine/core'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { z } from 'zod'
import { useFeedback } from '../notifications/useFeedback'
import { TimedAlert } from '../notifications/TimedAlert'
import { usersApi, type CreateUserInput, type ManagedUserRole } from './usersApi'

const roleOptions: { value: ManagedUserRole; label: string }[] = [
  { value: 'Supervisor', label: 'Supervisor' },
  { value: 'Técnico', label: 'Técnico' },
  { value: 'Consulta', label: 'Solo consulta' },
]

const roleDescriptions: Record<ManagedUserRole, string> = {
  Supervisor: 'Puede gestionar obras y registrar inspecciones y mediciones.',
  'Técnico': 'Puede registrar inspecciones y mediciones, pero no gestionar obras.',
  Consulta: 'Puede consultar la información sin realizar cambios.',
}

const createUserSchema = z.object({
  email: z.string().trim().email('Introduce un correo electrónico válido.').max(256, 'Máximo 256 caracteres.'),
  displayName: z.string().trim().min(1, 'El nombre es obligatorio.').max(120, 'Máximo 120 caracteres.'),
  password: z.string()
    .min(12, 'La contraseña debe tener al menos 12 caracteres.')
    .max(128, 'La contraseña no puede superar 128 caracteres.')
    .regex(/[A-Z]/, 'Incluye al menos una mayúscula.')
    .regex(/[a-z]/, 'Incluye al menos una minúscula.')
    .regex(/[0-9]/, 'Incluye al menos un número.')
    .regex(/[^A-Za-z0-9]/, 'Incluye al menos un símbolo.'),
  role: z.enum(['Supervisor', 'Técnico', 'Consulta']),
})

const emptyValues: CreateUserInput = {
  email: '',
  displayName: '',
  password: '',
  role: 'Supervisor',
}

export function UsersPage() {
  const [formOpened, setFormOpened] = useState(false)
  const [actionError, setActionError] = useState<string | null>(null)
  const queryClient = useQueryClient()
  const notify = useFeedback()
  const form = useForm<CreateUserInput>({ resolver: zodResolver(createUserSchema), defaultValues: emptyValues })
  const selectedRole = useWatch({ control: form.control, name: 'role' })
  const usersQuery = useQuery({ queryKey: ['users'], queryFn: usersApi.list })

  const createMutation = useMutation({
    mutationFn: usersApi.create,
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['users'] })
      setFormOpened(false)
      setActionError(null)
      form.reset(emptyValues)
      notify('Usuario creado correctamente.', 'success')
    },
    onError: (error) => setActionError(errorMessage(error)),
  })

  const openForm = () => {
    form.reset(emptyValues)
    setActionError(null)
    setFormOpened(true)
  }

  const closeForm = () => {
    setFormOpened(false)
    setActionError(null)
  }

  return (
    <section className="users-page" aria-labelledby="users-title">
      <div className="page-heading">
        <div>
          <Text className="eyebrow">ADMINISTRACIÓN</Text>
          <Title id="users-title" order={1} className="page-title">Usuarios</Title>
          <Text c="dimmed" mt="xs">Crea cuentas y asigna permisos para gestionar obras y registrar mediciones.</Text>
        </div>
        <Button onClick={openForm}>Nuevo usuario</Button>
      </div>

      {actionError && <TimedAlert mb="md">{actionError}</TimedAlert>}
      {usersQuery.isError && <TimedAlert resetKey={usersQuery.errorUpdatedAt} mb="md">No se pudo cargar la lista de usuarios.</TimedAlert>}

      {usersQuery.isError ? null : usersQuery.isPending ? (
        <Group justify="center" py="xl"><Loader aria-label="Cargando usuarios" /></Group>
      ) : usersQuery.data?.length ? (
        <Stack gap="sm">
          {usersQuery.data.map(user => (
            <Paper key={user.id} radius="md" p="md" withBorder>
              <Group justify="space-between" align="flex-start" wrap="wrap">
                <div>
                  <Text fw={600}>{user.displayName}</Text>
                  <Text size="sm" c="dimmed">{user.email}</Text>
                </div>
                <Group gap="xs">
                  {user.roles.map(role => <Badge key={role} variant="light">{role}</Badge>)}
                </Group>
              </Group>
            </Paper>
          ))}
        </Stack>
      ) : (
        <Paper radius="md" p="xl" withBorder>
          <Title order={3}>Aún no hay usuarios</Title>
          <Text c="dimmed" mt="xs">Crea una cuenta para que otra persona pueda acceder a la aplicación.</Text>
        </Paper>
      )}

      <Modal opened={formOpened} onClose={closeForm} title="Crear usuario" centered>
        <form onSubmit={form.handleSubmit(values => createMutation.mutate(values))} noValidate>
          <Stack gap="sm">
            <TextInput label="Nombre" required autoComplete="name" {...form.register('displayName')}
              error={form.formState.errors.displayName?.message} />
            <TextInput label="Correo electrónico" required type="email" autoComplete="email" {...form.register('email')}
              error={form.formState.errors.email?.message} />
            <PasswordInput label="Contraseña inicial" required autoComplete="new-password" {...form.register('password')}
              description="Mínimo 12 caracteres, con mayúscula, minúscula, número y símbolo."
              error={form.formState.errors.password?.message} />
            <Controller
              control={form.control}
              name="role"
              render={({ field, fieldState }) => (
                <Select label="Rol" data={roleOptions} value={field.value}
                  onChange={value => value && field.onChange(value)} error={fieldState.error?.message} />
              )}
            />
            <Text size="sm" c="dimmed">{roleDescriptions[selectedRole]}</Text>
            <Group justify="flex-end" mt="sm">
              <Button type="button" variant="default" onClick={closeForm}>Cancelar</Button>
              <Button type="submit" loading={createMutation.isPending}>Crear usuario</Button>
            </Group>
          </Stack>
        </form>
      </Modal>
    </section>
  )
}

function errorMessage(error: unknown): string {
  return error instanceof Error ? error.message : 'No se pudo crear el usuario.'
}