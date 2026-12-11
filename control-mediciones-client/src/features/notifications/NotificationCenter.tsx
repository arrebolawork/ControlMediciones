import { Badge, Button, Checkbox, Group, Loader, Modal, Paper, Stack, Text } from '@mantine/core'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { ApiError } from '../../lib/api'
import { TimedAlert } from './TimedAlert'
import { notificationsApi } from './notificationsApi'

export function NotificationCenter() {
  const [opened, setOpened] = useState(false)
  const [unreadOnly, setUnreadOnly] = useState(false)
  const queryClient = useQueryClient()
  const countQuery = useQuery({
    queryKey: ['notification-count'],
    queryFn: notificationsApi.unreadCount,
    refetchInterval: 60_000,
  })
  const notificationsQuery = useQuery({
    queryKey: ['notifications', unreadOnly],
    queryFn: () => notificationsApi.list(unreadOnly),
    enabled: opened,
  })
  const markReadMutation = useMutation({
    mutationFn: (id: string) => notificationsApi.markRead(id),
    onSuccess: async () => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: ['notifications'] }),
        queryClient.invalidateQueries({ queryKey: ['notification-count'] }),
      ])
    },
  })

  useEffect(() => {
    if (opened && notificationsQuery.isSuccess) {
      void queryClient.invalidateQueries({ queryKey: ['notification-count'] })
    }
  }, [opened, notificationsQuery.dataUpdatedAt, notificationsQuery.isSuccess, queryClient])

  const unreadCount = countQuery.data?.count ?? 0

  return (
    <>
      <Button className="notification-trigger" variant="subtle" size="xs" aria-label={`Notificaciones, ${unreadCount} sin leer`}
        onClick={() => setOpened(true)}>
        Avisos {unreadCount > 0 && <Badge className="notification-count" color="red" size="xs">{unreadCount > 99 ? '99+' : unreadCount}</Badge>}
      </Button>
      <Modal opened={opened} onClose={() => setOpened(false)} title="Centro de notificaciones" size="lg" centered>
        <Stack gap="sm">
          {markReadMutation.isError && <TimedAlert resetKey={markReadMutation.submittedAt}>{errorMessage(markReadMutation.error)}</TimedAlert>}
          <Group justify="space-between" wrap="wrap">
            <Text size="sm" c="dimmed">{unreadCount} sin leer</Text>
            <Checkbox label="Solo sin leer" checked={unreadOnly} onChange={event => setUnreadOnly(event.currentTarget.checked)} />
          </Group>
          {notificationsQuery.isPending ? (
            <div className="notification-loading" aria-live="polite"><Loader color="teal" /><Text c="dimmed">Cargando avisos…</Text></div>
          ) : notificationsQuery.isError ? (
            <TimedAlert title="No se pudieron cargar las notificaciones" resetKey={notificationsQuery.errorUpdatedAt}>
              {errorMessage(notificationsQuery.error)}
            </TimedAlert>
          ) : notificationsQuery.data.length === 0 ? (
            <Paper className="notification-empty" radius="md" p="lg" withBorder>
              <Text fw={600}>No hay avisos</Text>
              <Text c="dimmed" size="sm" mt={4}>{unreadOnly ? 'No tienes avisos pendientes de leer.' : 'Las alertas de plazos y resultados aparecerán aquí.'}</Text>
            </Paper>
          ) : (
            <div className="notification-list">
              {notificationsQuery.data.map(notification => (
                <article className={`notification-item${notification.leidaEnUtc ? '' : ' notification-item--unread'}`} key={notification.id}>
                  <div className="notification-item-copy">
                    <div className="notification-item-heading">
                      <strong>{notification.titulo}</strong>
                      {!notification.leidaEnUtc && <Badge size="xs" color="teal" variant="light">Nueva</Badge>}
                    </div>
                    <Text size="sm">{notification.mensaje}</Text>
                    <time>{formatDateTime(notification.creadaEnUtc)}</time>
                    <Button component={Link} to={notification.ruta} size="xs" variant="subtle" onClick={() => setOpened(false)}>
                      Abrir
                    </Button>
                  </div>
                  {!notification.leidaEnUtc && <Button size="xs" variant="default" loading={markReadMutation.isPending}
                    onClick={() => markReadMutation.mutate(notification.id)}>Marcar leída</Button>}
                </article>
              ))}
            </div>
          )}
        </Stack>
      </Modal>
    </>
  )
}

function formatDateTime(value: string): string {
  return new Date(value).toLocaleString('es-ES', { dateStyle: 'short', timeStyle: 'short' })
}

function errorMessage(error: unknown): string {
  if (error instanceof ApiError) return error.message
  return error instanceof Error ? error.message : 'Se produjo un error inesperado.'
}