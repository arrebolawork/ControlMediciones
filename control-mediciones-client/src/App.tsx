import { Button, Loader, MantineProvider, Paper, Text, Title } from '@mantine/core'
import { QueryClient, QueryClientProvider, useQuery, useQueryClient, useMutation } from '@tanstack/react-query'
import { lazy, Suspense, useState } from 'react'
import { BrowserRouter, Navigate, NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import './App.css'
import { ApiError, apiRequest, type AuthSession } from './lib/api'
import { NotificationCenter } from './features/notifications/NotificationCenter'
import { FeedbackProvider } from './features/notifications/FeedbackProvider'
import { TimedAlert } from './features/notifications/TimedAlert'

const LoginPage = lazy(() => import('./pages/LoginPage').then(module => ({ default: module.LoginPage })))
const ChangePasswordPage = lazy(() => import('./pages/ChangePasswordPage').then(module => ({ default: module.ChangePasswordPage })))
const WorksPage = lazy(() => import('./features/works/WorksPage').then(module => ({ default: module.WorksPage })))
const WorkDetailPage = lazy(() => import('./features/works/WorkDetailPage').then(module => ({ default: module.WorkDetailPage })))
const NormativaPage = lazy(() => import('./features/normativa/NormativaPage').then(module => ({ default: module.NormativaPage })))
const InspectionPage = lazy(() => import('./features/inspections/InspectionPage').then(module => ({ default: module.InspectionPage })))
const DashboardPage = lazy(() => import('./features/reporting/DashboardPage').then(module => ({ default: module.DashboardPage })))
const AnalyticsPage = lazy(() => import('./features/reporting/AnalyticsPage').then(module => ({ default: module.AnalyticsPage })))
const UsersPage = lazy(() => import('./features/users/UsersPage').then(module => ({ default: module.UsersPage })))

const navigationItems = [
  { to: '/dashboard', label: 'Resumen', section: 'PRINCIPAL' },
  { to: '/obras', label: 'Obras', section: 'GESTIÓN' },
  { to: '/inspecciones', label: 'Inspecciones', section: 'GESTIÓN' },
  { to: '/normativa', label: 'Normativa', section: 'CONFIGURACIÓN' },
  { to: '/seguimiento', label: 'Seguimiento', section: 'CONFIGURACIÓN' },
  { to: '/cuenta/seguridad', label: 'Seguridad', section: 'CUENTA' },
]

function App() {
  const [queryClient] = useState(() => new QueryClient({
    defaultOptions: { queries: { retry: false, staleTime: 30_000 } },
  }))

  return (
    <MantineProvider defaultColorScheme="light">
      <FeedbackProvider>
        <QueryClientProvider client={queryClient}>
          <BrowserRouter>
            <ApplicationRoutes />
          </BrowserRouter>
        </QueryClientProvider>
      </FeedbackProvider>
    </MantineProvider>
  )
}

function ApplicationRoutes() {
  const sessionQuery = useQuery({
    queryKey: ['session'],
    queryFn: async () => {
      try {
        return await apiRequest<AuthSession>('/api/auth/me')
      } catch (error) {
        if (error instanceof ApiError && error.status === 401) {
          return null
        }
        throw error
      }
    },
  })

  return (
    <Routes>
      <Route path="/login" element={sessionQuery.data ? <Navigate to="/dashboard" replace /> : (
        <Suspense fallback={<LoadingPage />}><LoginPage /></Suspense>
      )} />
      <Route element={<RequireSession isPending={sessionQuery.isPending} session={sessionQuery.data ?? null} />}>
        <Route element={<ApplicationLayout session={sessionQuery.data!} />}>
          <Route index element={<Navigate to="/dashboard" replace />} />
          <Route path="dashboard" element={<Suspense fallback={<LoadingPage />}><DashboardPage session={sessionQuery.data!} /></Suspense>} />
          <Route path="obras" element={<Suspense fallback={<LoadingPage />}><WorksPage session={sessionQuery.data!} /></Suspense>} />
          <Route path="obras/:obraId" element={<Suspense fallback={<LoadingPage />}><WorkDetailPage session={sessionQuery.data!} /></Suspense>} />
          <Route path="viviendas/:viviendaId/inspecciones" element={<Suspense fallback={<LoadingPage />}><InspectionPage session={sessionQuery.data!} /></Suspense>} />
          <Route path="inspecciones" element={<ModulePage title="Inspecciones" description="Registra mediciones y consulta el historial de cada vivienda." />} />
          <Route path="normativa" element={<Suspense fallback={<LoadingPage />}><NormativaPage session={sessionQuery.data!} /></Suspense>} />
          <Route path="seguimiento" element={<Suspense fallback={<LoadingPage />}><AnalyticsPage /></Suspense>} />
          <Route path="cuenta/seguridad" element={<Suspense fallback={<LoadingPage />}><ChangePasswordPage /></Suspense>} />
          {sessionQuery.data?.roles.includes('Administrador') && (
            <Route path="usuarios" element={<Suspense fallback={<LoadingPage />}><UsersPage /></Suspense>} />
          )}
        </Route>
      </Route>
      <Route path="*" element={<Navigate to={sessionQuery.data ? '/dashboard' : '/login'} replace />} />
    </Routes>
  )
}

function RequireSession({ isPending, session }: { isPending: boolean; session: AuthSession | null }) {
  const location = useLocation()

  if (isPending) {
    return <LoadingPage />
  }

  if (!session) {
    return <Navigate to="/login" replace state={{ from: location }} />
  }

  return <Outlet />
}

function ApplicationLayout({ session }: { session: AuthSession }) {
  const [menuOpen, setMenuOpen] = useState(false)
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const finishLogout = async () => {
    await queryClient.cancelQueries()
    queryClient.removeQueries({ predicate: query => query.queryKey[0] !== 'session' })
    queryClient.setQueryData(['session'], null)
    navigate('/login', { replace: true })
  }
  const logoutMutation = useMutation({
    mutationFn: () => apiRequest<void>('/api/auth/logout', { method: 'POST' }),
    onSuccess: finishLogout,
    onError: error => {
      if (error instanceof ApiError && error.status === 401) {
        void finishLogout()
      }
    },
  })

  return (
    <div className="app-layout">
      {menuOpen && <button className="mobile-scrim" aria-label="Cerrar navegación" onClick={() => setMenuOpen(false)} />}
      <aside id="main-navigation" className={`sidebar${menuOpen ? ' sidebar--open' : ''}`} aria-label="Navegación principal">
        <div className="sidebar-brand">
          <span className="brand-mark" aria-hidden="true">CM</span>
          <span>Control<span className="brand-light">Mediciones</span></span>
        </div>
        <nav className="sidebar-navigation">
          {navigationItems.map((item, index) => (
            <div key={item.to}>
              {(index === 0 || item.section !== navigationItems[index - 1]?.section) && (
                <p className="nav-section-label">{item.section}</p>
              )}
              <NavLink
                className={({ isActive }) => `nav-link${isActive ? ' nav-link--active' : ''}`}
                end={item.to === '/dashboard'}
                onClick={() => setMenuOpen(false)}
                to={item.to}
              >
                <span className="nav-link-indicator" aria-hidden="true" />
                {item.label}
              </NavLink>
            </div>
          ))}
          {session.roles.includes('Administrador') && (
            <div>
              <p className="nav-section-label">ADMINISTRACIÓN</p>
              <NavLink
                className={({ isActive }) => `nav-link${isActive ? ' nav-link--active' : ''}`}
                onClick={() => setMenuOpen(false)}
                to="/usuarios"
              >
                <span className="nav-link-indicator" aria-hidden="true" />
                Usuarios
              </NavLink>
            </div>
          )}
        </nav>
        <div className="sidebar-footer">
          <span className="sidebar-status-dot" aria-hidden="true" />
          <span>Sesión protegida</span>
        </div>
      </aside>

      <div className="workspace">
        <header className="topbar">
          <Button className="menu-toggle" variant="subtle" onClick={() => setMenuOpen(!menuOpen)}
            aria-expanded={menuOpen} aria-controls="main-navigation">
            {menuOpen ? 'Cerrar' : 'Menú'}
          </Button>
          <div className="topbar-context">
            <span className="status-indicator" aria-hidden="true" />
            <span>Control de obras</span>
          </div>
          <div className="topbar-account">
            <NotificationCenter />
            <div className="account-copy">
              <span className="account-name">{session.displayName}</span>
              <span className="account-role">{session.roles.join(' · ') || 'Usuario'}</span>
            </div>
            <Button variant="default" size="xs" loading={logoutMutation.isPending} onClick={() => logoutMutation.mutate()}>
              Salir
            </Button>
          </div>
        </header>

        <main className="page-content">
          {logoutMutation.isError && <TimedAlert mb="md">No se pudo cerrar la sesión. Inténtalo de nuevo.</TimedAlert>}
          <Outlet />
        </main>
      </div>
    </div>
  )
}

function ModulePage({ title, description }: { title: string; description: string }) {
  return (
    <section className="page-heading" aria-labelledby="module-title">
      <div>
        <Text className="eyebrow">CONTROL DE OBRAS</Text>
        <Title id="module-title" order={1} className="page-title">{title}</Title>
        <Text c="dimmed" mt="xs">{description}</Text>
      </div>
      <Paper className="module-placeholder" radius="lg" p="xl" withBorder>
        <Title order={3}>Módulo en preparación</Title>
        <Text c="dimmed" mt="xs">Esta área se conectará a la API en la siguiente entrega funcional.</Text>
      </Paper>
    </section>
  )
}

function LoadingPage() {
  return (
    <main className="loading-page" aria-live="polite">
      <Loader color="teal" />
      <Text c="dimmed" mt="md">Comprobando la sesión…</Text>
    </main>
  )
}

export default App
