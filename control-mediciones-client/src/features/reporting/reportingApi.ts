import { apiRequest } from '../../lib/api'

export interface WorkDeadlineDto {
  obraId: string
  obraNombre: string
  fechaLimite: string
  vencida: boolean
}

export interface DashboardSummaryDto {
  obrasActivas: number
  obrasCompletadas: number
  viviendasPendientes: number
  viviendasFavorables: number
  viviendasDesfavorables: number
  inspeccionesIncompletas: number
  obrasProximasAVencer: number
  obrasVencidas: number
  proximasFechasLimite: WorkDeadlineDto[]
}

export interface PortalStatisticsDto {
  portalId: string
  portalNombre: string
  viviendasTotales: number
  viviendasPendientes: number
  viviendasFavorables: number
  viviendasDesfavorables: number
  inspeccionesIncompletas: number
}

export interface ResultGroupDto {
  clave: string
  favorables: number
  desfavorables: number
  incompletas: number
}

export interface AnalyticsDto {
  totalInspecciones: number
  favorables: number
  desfavorables: number
  incompletas: number
  porFecha: ResultGroupDto[]
  porTecnico: ResultGroupDto[]
  porNormativa: ResultGroupDto[]
}

export interface WorkComparisonDto {
  obraId: string
  obraNombre: string
  viviendasTotales: number
  pendientes: number
  favorables: number
  desfavorables: number
  incompletas: number
}

export interface AnalyticsFilter {
  desde?: string
  hasta?: string
  obraId?: string
  portalId?: string
  tecnicoId?: string
  versionNormativa?: string
}

function queryString(values: object): string {
  const query = new URLSearchParams()
  Object.entries(values).forEach(([key, value]) => {
    if (typeof value === 'string' && value) query.set(key, value)
  })
  const serialized = query.toString()
  return serialized ? `?${serialized}` : ''
}

export const reportingApi = {
  dashboard(fecha: string, diasProximos = 30) {
    return apiRequest<DashboardSummaryDto>(`/api/dashboard${queryString({ fecha, diasProximos: String(diasProximos) })}`)
  },

  portalStatistics(obraId: string) {
    return apiRequest<PortalStatisticsDto[]>(`/api/obras/${encodeURIComponent(obraId)}/estadisticas-portales`)
  },

  analytics(filters: AnalyticsFilter) {
    return apiRequest<AnalyticsDto>(`/api/analitica${queryString(filters)}`)
  },

  compareWorks(obraIds: string[]) {
    return apiRequest<WorkComparisonDto[]>('/api/analitica/obras/comparar', {
      method: 'POST',
      body: JSON.stringify({ obraIds }),
    })
  },
}