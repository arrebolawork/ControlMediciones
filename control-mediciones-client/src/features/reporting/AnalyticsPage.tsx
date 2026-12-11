import { Button, Loader, MultiSelect, Paper, Select, SimpleGrid, Text, TextInput, Title } from '@mantine/core'
import { useMutation, useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { reportingApi, type AnalyticsFilter, type ResultGroupDto, type WorkComparisonDto } from './reportingApi'
import { worksApi } from '../works/worksApi'
import { ApiError } from '../../lib/api'
import { reportingStart, reportingToday } from './dateRange'
import { TimedAlert } from '../notifications/TimedAlert'

export function AnalyticsPage() {
  const [desde, setDesde] = useState(reportingStart)
  const [hasta, setHasta] = useState(reportingToday)
  const [tecnicoId, setTecnicoId] = useState('')
  const [versionNormativa, setVersionNormativa] = useState('')
  const [obraId, setObraId] = useState('')
  const [portalId, setPortalId] = useState('')
  const [comparisonIds, setComparisonIds] = useState<string[]>([])
  const pageSize = 100

  const worksQuery = useQuery({
    queryKey: ['obras', 'analitica-select'],
    queryFn: () => worksApi.list({ search: '', cliente: '', estado: '', page: 1, pageSize }),
  })
  const portalesQuery = useQuery({
    queryKey: ['portales', 'analitica-select', obraId],
    queryFn: () => worksApi.listPortales(obraId),
    enabled: Boolean(obraId),
  })

  const filters: AnalyticsFilter = {
    desde: desde || undefined,
    hasta: hasta || undefined,
    obraId: obraId || undefined,
    portalId: portalId || undefined,
    tecnicoId: tecnicoId.trim() || undefined,
    versionNormativa: versionNormativa.trim() || undefined,
  }
  const analyticsQuery = useQuery({
    queryKey: ['analitica', filters],
    queryFn: () => reportingApi.analytics(filters),
  })
  const compareMutation = useMutation({ mutationFn: () => reportingApi.compareWorks(comparisonIds) })

  const changeWork = (value: string | null) => {
    setObraId(value ?? '')
    setPortalId('')
  }

  return (
    <section className="analytics-page" aria-labelledby="analytics-title">
      <div className="page-heading">
        <div>
          <Text className="eyebrow">SEGUIMIENTO Y ANÁLISIS</Text>
          <Title id="analytics-title" order={1} className="page-title">Analítica de inspecciones</Title>
          <Text c="dimmed" mt="xs">Filtra resultados y compara el avance entre obras.</Text>
        </div>
      </div>

      <Paper className="analytics-filter-panel" radius="md" p="md" withBorder>
        <div className="analytics-filters">
          <TextInput type="date" label="Desde" value={desde} onChange={event => setDesde(event.currentTarget.value)} />
          <TextInput type="date" label="Hasta" value={hasta} onChange={event => setHasta(event.currentTarget.value)} />
          <MultiSelect label="Obras" placeholder="Todas las obras" data={worksQuery.data?.items.map(work => ({ value: work.id, label: work.nombre })) ?? []}
            value={comparisonIds} onChange={setComparisonIds} searchable hidePickedOptions />
          <TextInput label="Técnico" placeholder="Identificador del técnico" value={tecnicoId}
            onChange={event => setTecnicoId(event.currentTarget.value)} />
          <TextInput label="Versión normativa" placeholder="Código de versión" value={versionNormativa}
            onChange={event => setVersionNormativa(event.currentTarget.value)} />
          <Select label="Filtrar obra" placeholder="Todas las obras" clearable
            data={worksQuery.data?.items.map(work => ({ value: work.id, label: work.nombre })) ?? []}
            value={obraId || null} onChange={changeWork} />
          {obraId && <Select label="Portal" placeholder="Todos los portales" clearable
            data={portalesQuery.data?.map(portal => ({ value: portal.id, label: portal.nombre })) ?? []}
            value={portalId || null} onChange={value => setPortalId(value ?? '')} />}
        </div>
        {worksQuery.isError && <TimedAlert mt="xs" resetKey={worksQuery.errorUpdatedAt}>
          No se pudo cargar el selector de obras: {errorMessage(worksQuery.error)}
        </TimedAlert>}
        {obraId && portalesQuery.data && <Text size="xs" c="dimmed" mt="xs">Portales disponibles: {portalesQuery.data.map(portal => portal.nombre).join(', ') || 'ninguno'}</Text>}
      </Paper>

      {analyticsQuery.isPending ? <LoadingState message="Calculando estadísticas…" /> : analyticsQuery.isError ? (
        <TimedAlert title="No se pudo calcular la analítica" resetKey={analyticsQuery.errorUpdatedAt}>{errorMessage(analyticsQuery.error)}</TimedAlert>
      ) : (
        <>
          <SimpleGrid cols={{ base: 2, sm: 4 }} spacing="sm" className="dashboard-kpis">
            <KpiCard label="Inspecciones" value={analyticsQuery.data.totalInspecciones} />
            <KpiCard label="Favorables" value={analyticsQuery.data.favorables} tone="good" />
            <KpiCard label="Desfavorables" value={analyticsQuery.data.desfavorables} tone="bad" />
            <KpiCard label="Incompletas" value={analyticsQuery.data.incompletas} tone="pending" />
          </SimpleGrid>

          <div className="analytics-chart-grid">
            <Paper className="dashboard-panel" radius="md" p="md" withBorder>
              <Title order={2}>Resultados por fecha</Title>
              {analyticsQuery.data.porFecha.length === 0
                ? <Text size="sm" c="dimmed" mt="md">No hay datos para el periodo seleccionado.</Text>
                : <ResultChart groups={analyticsQuery.data.porFecha} />}
            </Paper>
            <Paper className="dashboard-panel" radius="md" p="md" withBorder>
              <Title order={2}>Por técnico</Title>
              <ResultGroups groups={analyticsQuery.data.porTecnico} />
            </Paper>
          </div>
          <Paper className="dashboard-panel" radius="md" p="md" withBorder mt="md">
            <Title order={2}>Por normativa</Title>
            <ResultGroups groups={analyticsQuery.data.porNormativa} />
          </Paper>
        </>
      )}

      <Paper className="work-comparison-panel" radius="md" p="md" withBorder mt="md">
        <div className="dashboard-panel-heading">
          <div><Title order={2}>Comparar obras</Title><Text size="xs" c="dimmed">Selecciona entre dos y cinco obras.</Text></div>
          <Button size="xs" disabled={comparisonIds.length < 2 || comparisonIds.length > 5}
            loading={compareMutation.isPending} onClick={() => compareMutation.mutate()}>Comparar</Button>
        </div>
        {compareMutation.isError && <TimedAlert mt="sm" resetKey={compareMutation.submittedAt}>{errorMessage(compareMutation.error)}</TimedAlert>}
        {compareMutation.data && <div className="comparison-grid">
          {compareMutation.data.map(work => <ComparisonCard key={work.obraId} work={work} />)}
        </div>}
      </Paper>
    </section>
  )
}

function KpiCard({ label, value, tone = 'default' }: { label: string; value: number; tone?: string }) {
  return <Paper className={`dashboard-kpi dashboard-kpi--${tone}`} radius="md" p="md" withBorder>
    <Text size="xs" c="dimmed">{label}</Text><Text className="dashboard-kpi-value">{value}</Text>
  </Paper>
}

function ResultChart({ groups }: { groups: ResultGroupDto[] }) {
  const max = Math.max(1, ...groups.map(group => group.favorables + group.desfavorables + group.incompletas))
  return <div className="result-chart" aria-label="Inspecciones agrupadas por fecha">
    {groups.map(group => <div className="result-chart-row" key={group.clave}>
      <time>{group.clave}</time>
      <div className="result-chart-track" role="img" aria-label={`${group.clave}: ${group.favorables} favorables, ${group.desfavorables} desfavorables, ${group.incompletas} incompletas`}>
        <span className="result-bar result-bar--good" style={{ width: `${group.favorables / max * 100}%` }} />
        <span className="result-bar result-bar--bad" style={{ width: `${group.desfavorables / max * 100}%` }} />
        <span className="result-bar result-bar--pending" style={{ width: `${group.incompletas / max * 100}%` }} />
      </div>
      <strong>{group.favorables + group.desfavorables + group.incompletas}</strong>
    </div>)}
  </div>
}

function ResultGroups({ groups }: { groups: ResultGroupDto[] }) {
  if (!groups.length) return <Text size="sm" c="dimmed" mt="md">Sin datos para el periodo.</Text>
  return <div className="result-groups">{groups.slice(0, 8).map(group => <div className="result-group-row" key={group.clave}>
    <span>{group.clave}</span><strong className="result-group-good">{group.favorables}</strong>
    <strong className="result-group-bad">{group.desfavorables}</strong><strong className="result-group-pending">{group.incompletas}</strong>
  </div>)}</div>
}

function ComparisonCard({ work }: { work: WorkComparisonDto }) {
  return <div className="comparison-card">
    <strong>{work.obraNombre}</strong><span>{work.viviendasTotales} viviendas</span>
    <div><span>Pendientes {work.pendientes}</span><span>Favorables {work.favorables}</span>
      <span>Desfavorables {work.desfavorables}</span><span>Incompletas {work.incompletas}</span></div>
  </div>
}

function LoadingState({ message }: { message: string }) {
  return <div className="works-loading" aria-live="polite"><Loader color="teal" /><Text c="dimmed">{message}</Text></div>
}

function errorMessage(error: unknown): string {
  if (error instanceof ApiError) return error.message
  return error instanceof Error ? error.message : 'Se produjo un error inesperado.'
}