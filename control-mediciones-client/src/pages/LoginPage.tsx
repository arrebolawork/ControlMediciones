import { zodResolver } from '@hookform/resolvers/zod'
import { Button, Checkbox, Paper, PasswordInput, Stack, Text, TextInput, Title } from '@mantine/core'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { useLocation, useNavigate } from 'react-router-dom'
import { z } from 'zod'
import { ApiError, apiRequest, type AuthSession } from '../lib/api'
import { TimedAlert } from '../features/notifications/TimedAlert'

const loginSchema = z.object({
  email: z.string().email('Introduce un correo electrónico válido.'),
  password: z.string().min(1, 'Introduce tu contraseña.'),
  rememberMe: z.boolean(),
})

type LoginValues = z.infer<typeof loginSchema>

export function LoginPage() {
  const [formError, setFormError] = useState<string | null>(null)
  const navigate = useNavigate()
  const location = useLocation()
  const queryClient = useQueryClient()
  const form = useForm<LoginValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: { email: '', password: '', rememberMe: false },
  })

  const loginMutation = useMutation({
    mutationFn: (values: LoginValues) => apiRequest<AuthSession>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify(values),
    }),
    onSuccess: async (session) => {
      queryClient.setQueryData(['session'], session)
      const returnTo = (location.state as { from?: { pathname?: string } } | null)?.from?.pathname
      navigate(returnTo || '/dashboard', { replace: true })
    },
    onError: (error) => {
      setFormError(error instanceof ApiError && error.status === 401
        ? 'El correo o la contraseña no son correctos.'
        : error instanceof Error ? error.message : 'No se pudo iniciar sesión.')
    },
  })

  const onSubmit = form.handleSubmit((values) => {
    setFormError(null)
    loginMutation.mutate(values)
  })

  return (
    <main className="login-page">
      <div className="login-brand" aria-label="ControlMediciones">
        <span className="brand-mark" aria-hidden="true">CM</span>
        <span>ControlMediciones</span>
      </div>
      <Paper className="login-card" radius="lg" p="xl" shadow="md" withBorder>
        <Stack gap="lg">
          <div>
            <Text className="eyebrow">ÁREA DE TRABAJO</Text>
            <Title order={1} size="h2" mt="xs">Iniciar sesión</Title>
            <Text c="dimmed" size="sm" mt="xs">Accede para consultar y gestionar las obras.</Text>
          </div>

          {formError && <TimedAlert title="No se pudo acceder">{formError}</TimedAlert>}

          <form onSubmit={onSubmit} noValidate>
            <Stack gap="md">
              <Controller
                control={form.control}
                name="email"
                render={({ field, fieldState }) => (
                  <TextInput
                    {...field}
                    label="Correo electrónico"
                    placeholder="nombre@empresa.es"
                    type="email"
                    autoComplete="username"
                    error={fieldState.error?.message}
                    required
                  />
                )}
              />
              <Controller
                control={form.control}
                name="password"
                render={({ field, fieldState }) => (
                  <PasswordInput
                    {...field}
                    label="Contraseña"
                    autoComplete="current-password"
                    error={fieldState.error?.message}
                    required
                  />
                )}
              />
              <Controller
                control={form.control}
                name="rememberMe"
                render={({ field }) => (
                  <Checkbox
                    label="Mantener la sesión iniciada"
                    checked={field.value}
                    onChange={(event) => field.onChange(event.currentTarget.checked)}
                  />
                )}
              />
              <Button type="submit" size="md" loading={loginMutation.isPending} fullWidth>
                Entrar
              </Button>
            </Stack>
          </form>
        </Stack>
      </Paper>
      <Text className="login-footer" size="xs" c="dimmed">Acceso reservado a usuarios autorizados.</Text>
    </main>
  )
}