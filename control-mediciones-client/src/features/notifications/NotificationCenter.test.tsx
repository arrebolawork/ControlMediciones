import { MantineProvider } from '@mantine/core'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { NotificationCenter } from './NotificationCenter'
import { notificationsApi } from './notificationsApi'

describe('NotificationCenter', () => {
  afterEach(() => {
    cleanup()
    vi.restoreAllMocks()
  })

  it('lists per-user notifications and marks an item as read', async () => {
    let readAt: string | null = null
    vi.spyOn(notificationsApi, 'unreadCount').mockImplementation(async () => ({ count: readAt ? 0 : 1 }))
    vi.spyOn(notificationsApi, 'list').mockImplementation(async () => [{
      id: 'notice-1',
      tipo: 'ResultadoDesfavorable',
      titulo: 'Resultado desfavorable',
      mensaje: 'La vivienda 2º A tiene una inspección desfavorable.',
      ruta: '/viviendas/home-1/inspecciones',
      creadaEnUtc: '2026-12-11T12:00:00Z',
      leidaEnUtc: readAt,
    }])
    const markRead = vi.spyOn(notificationsApi, 'markRead').mockImplementation(async () => {
      readAt = '2026-12-11T12:10:00Z'
    })
    const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })

    render(
      <MantineProvider>
        <QueryClientProvider client={queryClient}>
          <MemoryRouter>
            <NotificationCenter />
          </MemoryRouter>
        </QueryClientProvider>
      </MantineProvider>,
    )

    fireEvent.click(await screen.findByRole('button', { name: 'Notificaciones, 1 sin leer' }))
    expect(await screen.findByText('La vivienda 2º A tiene una inspección desfavorable.')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Marcar leída' }))

    await waitFor(() => expect(markRead).toHaveBeenCalledWith('notice-1'))
    expect(await screen.findByRole('button', { name: 'Notificaciones, 0 sin leer' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Abrir' })).toHaveAttribute('href', '/viviendas/home-1/inspecciones')
  })
})