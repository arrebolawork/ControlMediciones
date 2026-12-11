import { zodResolver } from '@hookform/resolvers/zod'
import { Alert, Button, Paper, PasswordInput, Stack, Text, Title } from '@mantine/core'
import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { TimedAlert } from '../features/notifications/TimedAlert'
import { apiRequest } from '../lib/api'

const changePasswordSchema = z.object({
  currentPassword: z.string().min(1, 'Introduce tu contraseña actual.'),
  newPassword: z.string()
    .min(12, 'La contraseña debe tener al menos 12 caracteres.')
    .max(128, 'La contraseña no puede superar 128 caracteres.'),
  confirmPassword: z.string().min(1, 'Confirma la nueva contraseña.'),
}).refine(values => values.newPassword === values.confirmPassword, {
  message: 'Las contraseñas nuevas no coinciden.',
  path: ['confirmPassword'],
})

type ChangePasswordValues = z.infer<typeof changePasswordSchema>

export function ChangePasswordPage() {
  const [success, setSuccess] = useState(false)
  const form = useForm<ChangePasswordValues>({
    resolver: zodResolver(changePasswordSchema),
    defaultValues: { currentPassword: '', newPassword: '', confirmPassword: '' },
  })

  const changePasswordMutation = useMutation({
    mutationFn: ({ currentPassword, newPassword }: ChangePasswordValues) =>
      apiRequest<void>('/api/auth/change-password', {
        method: 'POST',
        body: JSON.stringify({ currentPassword, newPassword }),
      }),
    onSuccess: () => {
      form.reset()
      setSuccess(true)
    },
  })

  const onSubmit = form.handleSubmit((values) => {
    setSuccess(false)
    changePasswordMutation.mutate(values)
  })

  return (
    <section className="page-heading" aria-labelledby="change-password-title">
      <div>
        <Text className="eyebrow">CUENTA</Text>
        <Title id="change-password-title" order={1} className="page-title">Cambiar contraseña</Title>
        <Text c="dimmed" mt="xs">Actualiza tu contraseña para proteger el acceso a tu cuenta.</Text>
      </div>

      <Paper radius="lg" p="xl" withBorder maw={560}>
        <Stack gap="md">
          {success && <Alert color="green" role="status">La contraseña se cambió correctamente.</Alert>}
          {changePasswordMutation.isError && (
            <TimedAlert>
              {changePasswordMutation.error instanceof Error
                ? changePasswordMutation.error.message
                : 'No se pudo cambiar la contraseña. Comprueba la contraseña actual e inténtalo de nuevo.'}
            </TimedAlert>
          )}

          <form onSubmit={onSubmit} noValidate>
            <Stack gap="md">
              <PasswordInput
                id="current-password"
                label="Contraseña actual"
                autoComplete="current-password"
                required
                {...form.register('currentPassword')}
                error={form.formState.errors.currentPassword?.message}
              />
              <PasswordInput
                id="new-password"
                label="Nueva contraseña"
                description="Mínimo 12 caracteres, con mayúscula, minúscula, número y símbolo."
                autoComplete="new-password"
                required
                {...form.register('newPassword')}
                error={form.formState.errors.newPassword?.message}
              />
              <PasswordInput
                id="confirm-password"
                label="Confirmar nueva contraseña"
                autoComplete="new-password"
                required
                {...form.register('confirmPassword')}
                error={form.formState.errors.confirmPassword?.message}
              />
              <Button type="submit" loading={changePasswordMutation.isPending}>
                Guardar contraseña
              </Button>
            </Stack>
          </form>
        </Stack>
      </Paper>
    </section>
  )
}