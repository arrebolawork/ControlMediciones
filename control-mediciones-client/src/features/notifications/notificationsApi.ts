import { apiRequest } from '../../lib/api'

export type NotificationType = 'PlazoProximo' | 'PlazoVencido' | 'ResultadoDesfavorable'

export interface NotificationDto {
  id: string
  tipo: NotificationType
  titulo: string
  mensaje: string
  ruta: string
  creadaEnUtc: string
  leidaEnUtc: string | null
}

export interface UnreadCountDto {
  count: number
}

export const notificationsApi = {
  list(soloNoLeidas = false) {
    const query = soloNoLeidas ? '?soloNoLeidas=true' : ''
    return apiRequest<NotificationDto[]>(`/api/notificaciones${query}`)
  },

  unreadCount() {
    return apiRequest<UnreadCountDto>('/api/notificaciones/no-leidas/count')
  },

  markRead(id: string) {
    return apiRequest<void>(`/api/notificaciones/${encodeURIComponent(id)}/leida`, { method: 'PUT' })
  },
}