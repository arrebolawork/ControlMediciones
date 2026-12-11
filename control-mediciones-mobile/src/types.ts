export interface AuthSession {
  id: string
  email: string
  displayName: string
  roles: string[]
}

export type InspectionStatus = 'Incompleta' | 'Favorable' | 'Desfavorable'

export interface InspectionMeasurement {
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
  resultado: 'Pendiente' | 'Favorable' | 'Desfavorable' | 'Incompleta'
}

export interface InspectionSnapshot {
  id: string
  revision: number
  viviendaId: string
  tecnicoId: string
  fecha: string
  versionNormativaId: string
  versionNormativa: string
  estado: InspectionStatus
  creadaEnUtc: string
  mediciones: InspectionMeasurement[]
}

export interface AssignedInspection {
  id: string
  viviendaId: string
  obraId: string
  obraNombre: string
  portalNombre: string
  planta: number
  puerta: string
  versionNormativa: string
  fecha: string
  tecnicoId: string
  estado: InspectionStatus
  totalMediciones: number
  medicionesRegistradas: number
  creadaEnUtc: string
}

export type SyncOutcome = 'Aplicada' | 'Repetida' | 'Conflicto' | 'NoEncontrada'

export interface SyncMeasurementResponse {
  resultado: SyncOutcome
  inspectionId: string
  revisionActual: number
  inspeccion: InspectionSnapshot | null
}

export interface QueuedMeasurement {
  operationId: string
  inspectionId: string
  measurementId: string
  expectedRevision: number
  valor: number | null
  observaciones: string | null
  createdAt: number
  status: 'pending' | 'conflict'
  conflict: string | null
}