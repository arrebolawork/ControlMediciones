import { Alert, Badge, Button, Loader, Paper, SimpleGrid, Text, Title } from '@mantine/core'
import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { ApiError, type AuthSession } from '../../lib/api'
import { reportingStart, reportingToday } from './dateRange'
import { reportingApi, type ResultGroupDto } from './reportingApi'
import { TimedAlert } from '../notifications/TimedAlert'

export function DashboardPage({ session }: { session: AuthSession }) {
  const dashboardQuery = useQuery({
    queryKey: ['dashboard', reportingToday],
    queryFn: () => reportingApi.dashboard(reportingToday, 30),
  })
  const analyticsQuery = useQuery({
    queryKey: ['analytics', reportingStart, reportingToday],
    queryFn: () => reportingApi.analytics({ desde: reportingStart, hasta: reportingToday }),
  })

  return (
    <section className="dashboard-page" aria-labelledby="dashboard-title">
      <div className="page-heading">
        <div>
          <Text className="eyebrow">SEGUIMIENTO DE OBRA</Text>
          <Title id="dashboard-title" order={1} className="page-title">Resumen</Title>
          <Text c="dimmed" mt="xs">Estado operativo de las obras e inspecciones.</Text>
        </div>
        <Badge variant="light" color="teal">{session.displayName}</Badge>
      </div>

      {dashboardQuery.isPending ? <LoadingState message="Cargando resumen…" /> : dashboardQuery.isError ? (
        <TimedAlert title="No se pudo cargar el dashboard" resetKey={dashboardQuery.errorUpdatedAt}>
          {errorMessage(dashboardQuery.error)}
          <Button size="xs" variant="subtle" mt="xs" onClick={() => void dashboardQuery.refetch()}>Reintentar</Button>
        </TimedAlert>
      ) : (
        <>
          {dashboardQuery.data.obrasVencidas > 0 && <Alert color="red" title="Obras fuera de plazo" mb="md">
            Hay {dashboardQuery.data.obrasVencidas} obras activas con la fecha límite vencida.
          </Alert>}
          <SimpleGrid cols={{ base: 2, sm: 3 }} spacing="sm" className="dashboard-kpis">
            <KpiCard label="Obras activas" value={dashboardQuery.data.obrasActivas} tone="green" />
            <KpiCard label="Obras finalizadas" value={dashboardQuery.data.obrasCompletadas} tone="blue" />
            <KpiCard label="Viviendas pendientes" value={dashboardQuery.data.viviendasPendientes} tone="amber" />
            <KpiCard label="Último resultado favorable" value={dashboardQuery.data.viviendasFavorables} tone="green" />
            <KpiCard label="Último resultado desfavorable" value={dashboardQuery.data.viviendasDesfavorables} tone="red" />
            <KpiCard label="Inspecciones incompletas" value={dashboardQuery.data.inspeccionesIncompletas} tone="amber" />
          </SimpleGrid>

          <div className="dashboard-lower-grid">
            <Paper className="dashboard-panel" radius="md" p="md" withBorder>
              <div className="dashboard-panel-heading">
                <div><Title order={2}>Fechas límite próximas</Title><Text size="xs" c="dimmed">Próximos 30 días</Text></div>
                <Badge variant="light" color={dashboardQuery.data.obrasProximasAVencer > 0 ? 'yellow' : 'teal'}>
                  {dashboardQuery.data.obrasProximasAVencer}
                </Badge>
              </div>
              {dashboardQuery.data.proximasFechasLimite.length === 0 ? (
                <Text c="dimmed" size="sm" mt="md">No hay obras próximas a vencer.</Text>
              ) : (
                <div className="deadline-list">
                  {dashboardQuery.data.proximasFechasLimite.map(deadline => (
                    <Link key={deadline.obraId} to={`/obras/${deadline.obraId}`} className="deadline-row">
                      <span><strong>{deadline.obraNombre}</strong><small>{deadline.vencida ? 'Vencida' : 'Fecha límite'}</small></span>
                      <time>{formatDate(deadline.fechaLimite)}</time>
                    </Link>
                  ))}
                </div>
              )}
            </Paper>

            <Paper className="dashboard-panel" radius="md" p="md" withBorder>
              <div className="dashboard-panel-heading">
                <div><Title order={2}>Inspecciones recientes</Title><Text size="xs" c="dimmed">Últimos 14 días</Text></div>
              </div>
              {analyticsQuery.isPending ? <LoadingState message="Cargando estadísticas…" /> : analyticsQuery.isError ? (
                <TimedAlert resetKey={analyticsQuery.errorUpdatedAt}>{errorMessage(analyticsQuery.error)}</TimedAlert>
              ) : analyticsQuery.data.porFecha.length === 0 ? (
                <Text c="dimmed" size="sm" mt="md">No hay inspecciones en este periodo.</Text>
              ) : (
                <ResultChart groups={analyticsQuery.data.porFecha.slice(-14)} />
              )}
            </Paper>
          </div>

          {analyticsQuery.data && !analyticsQuery.isError && analyticsQuery.data.totalInspecciones > 0 && (
            <div className="dashboard-analytics-grid">
              <Paper className="dashboard-panel" radius="md" p="md" withBorder>
                <Title order={2}>Por técnico</Title>
                <ResultGroups groups={analyticsQuery.data.porTecnico} />
              </Paper>
              <Paper className="dashboard-panel" radius="md" p="md" withBorder>
                <Title order={2}>Por normativa</Title>
                <ResultGroups groups={analyticsQuery.data.porNormativa} />
              </Paper>
            </div>
          )}
        </>
      )}
    </section>
  )
}

function KpiCard({ label, value, tone }: { label: string; value: number; tone: string }) {
  return <Paper className={`dashboard-kpi dashboard-kpi--${tone}`} radius="md" p="md" withBorder>
    <Text size="xs" c="dimmed">{label}</Text>
    <Text className="dashboard-kpi-value">{value}</Text>
  </Paper>
}

function ResultChart({ groups }: { groups: ResultGroupDto[] }) {
  const max = Math.max(1, ...groups.map(group => group.favorables + group.desfavorables + group.incompletas))

  return <div className="result-chart" aria-label="Inspecciones por fecha">
    {groups.map(group => {
      const total = group.favorables + group.desfavorables + group.incompletas
      return <div className="result-chart-row" key={group.clave}>
        <time>{formatShortDate(group.clave)}</time>
        <div className="result-chart-track" role="img" aria-label={`${group.clave}: ${group.favorables} favorables, ${group.desfavorables} desfavorables, ${group.incompletas} incompletas`}>
          <span className="result-bar result-bar--good" style={{ width: `${group.favorables / max * 100}%` }} />
          <span className="result-bar result-bar--bad" style={{ width: `${group.desfavorables / max * 100}%` }} />
          <span className="result-bar result-bar--pending" style={{ width: `${group.incompletas / max * 100}%` }} />
        </div>
        <strong>{total}</strong>
      </div>
    })}
    <div className="result-chart-legend">
      <span><i className="result-bar--good" /> Favorables</span>
      <span><i className="result-bar--bad" /> Desfavorables</span>
      <span><i className="result-bar--pending" /> Incompletas</span>
    </div>
  </div>
}

function ResultGroups({ groups }: { groups: ResultGroupDto[] }) {
  if (groups.length === 0) return <Text c="dimmed" size="sm" mt="md">Sin datos en el periodo.</Text>
  return <div className="result-groups">
    {groups.slice(0, 5).map(group => <div key={group.clave} className="result-group-row">
      <span>{group.clave}</span>
      <strong className="result-group-good">{group.favorables}</strong>
      <strong className="result-group-bad">{group.desfavorables}</strong>
      <strong className="result-group-pending">{group.incompletas}</strong>
    </div>)}
  </div>
}

function LoadingState({ message }: { message: string }) {
  return <div className="works-loading" aria-live="polite"><Loader color="teal" /><Text c="dimmed">{message}</Text></div>
}

function formatDate(value: string): string {
  const [year, month, day] = value.split('-').map(Number)
  return new Date(year, month - 1, day).toLocaleDateString('es-ES', { day: '2-digit', month: 'short', year: 'numeric' })
}

function formatShortDate(value: string): string {
  const [year, month, day] = value.split('-').map(Number)
  return new Date(year, month - 1, day).toLocaleDateString('es-ES', { day: '2-digit', month: 'short' })
}

function errorMessage(error: unknown): string {
  if (error instanceof ApiError) return error.message
  return error instanceof Error ? error.message : 'Se produjo un error inesperado.'
}