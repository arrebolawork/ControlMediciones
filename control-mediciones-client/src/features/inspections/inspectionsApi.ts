import { apiRequest } from '../../lib/api'

export type EstadoInspeccion = 'Incompleta' | 'Favorable' | 'Desfavorable'

export type ResultadoMedicion = 'Pendiente' | 'Favorable' | 'Desfavorable' | 'Incompleta'

export type ResultadoSincronizacion = 'Aplicada' | 'Repetida' | 'Conflicto' | 'NoEncontrada'

export interface SyncMeasurementResult {
  resultado: ResultadoSincronizacion
  inspectionId: string
  revisionActual: number
  inspeccion: InspeccionDto | null
}

export interface InspeccionListDto {
  id: string
  viviendaId: string
  versionNormativa: string
  fecha: string
  tecnicoId: string
  estado: EstadoInspeccion
  totalMediciones: number
  medicionesRegistradas: number
  creadaEnUtc: string
}

export interface MedicionDto {
  id: string
  habitacionId: string | null
  habitacionNombre: string | null
  puntoMedicionId: string
  codigoPunto: string
  nombrePunto: string
  tipoPunto: 'Admision' | 'Extraccion'
  versionNormativa: string
  minimoAplicado: number
  unidadAplicada: string
  obligatoria: boolean
  valor: number | null
  observaciones: string | null
  resultado: ResultadoMedicion
}

export interface InspeccionDto {
  id: string
  revision: number
  viviendaId: string
  tecnicoId: string
  fecha: string
  versionNormativaId: string
  versionNormativa: string
  estado: EstadoInspeccion
  creadaEnUtc: string
  mediciones: MedicionDto[]
}

export interface AuditEntryDto {
  id: string
  actorId: string
  action: string
  field: string
  oldValue: string | null
  newValue: string | null
  occurredAtUtc: string
}

export const inspectionsApi = {
  listByVivienda(viviendaId: string) {
    return apiRequest<InspeccionListDto[]>(`/api/viviendas/${encodeURIComponent(viviendaId)}/inspecciones`)
  },

  create(viviendaId: string, fecha: string) {
    return apiRequest<InspeccionDto>(`/api/viviendas/${encodeURIComponent(viviendaId)}/inspecciones`, {
      method: 'POST',
      body: JSON.stringify({ fecha }),
    })
  },

  get(id: string) {
    return apiRequest<InspeccionDto>(`/api/inspecciones/${encodeURIComponent(id)}`)
  },

  updateMedicion(id: string, valor: number | null, observaciones: string | null) {
    return apiRequest<InspeccionDto>(`/api/mediciones/${encodeURIComponent(id)}`, {
      method: 'PUT',
      body: JSON.stringify({ valor, observaciones }),
    })
  },

  syncMedicion(input: {
    operationId: string
    inspectionId: string
    measurementId: string
    expectedRevision: number
    valor: number | null
    observaciones: string | null
  }) {
    return apiRequest<SyncMeasurementResult>('/api/sync/mediciones', {
      method: 'POST',
      body: JSON.stringify(input),
    })
  },

  audit(id: string) {
    return apiRequest<AuditEntryDto[]>(`/api/inspecciones/${encodeURIComponent(id)}/auditoria`)
  },
}