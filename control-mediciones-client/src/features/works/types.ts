export type EstadoObra = 'Planificada' | 'EnCurso' | 'Completada' | 'Cancelada'

export type EstadoVivienda = 'Activa' | 'Inactiva'

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export interface ObraDto {
  id: string
  nombre: string
  cliente: string | null
  direccion: string | null
  fechaInicio: string | null
  fechaLimiteEntrega: string | null
  estado: EstadoObra
  observaciones: string | null
  portalCount: number
  viviendaCount: number
}

export interface CrearObraConEstructuraInput {
  nombre: string
  cliente: string | null
  direccion: string | null
  fechaInicio: string | null
  fechaLimiteEntrega: string | null
  observaciones: string | null
  portales: PortalEstructuraInput[]
}

export interface PortalEstructuraInput {
  nombre: string
  observaciones: string | null
  escaleras: EscaleraEstructuraInput[]
}

export interface EscaleraEstructuraInput {
  nombre: string
  plantas: PlantaEstructuraInput[]
}

export interface PlantaEstructuraInput {
  numero: number
  manos: ManoEstructuraInput[]
}

export interface ManoEstructuraInput {
  nombre: string
  habitaciones: ComposicionHabitacionInput[]
}

export interface ComposicionHabitacionInput {
  tipoHabitacionId: string
  cantidad: number
}

export interface PrevisualizacionObraDto {
  fechaNormativa: string
  versionNormativaCodigo: string | null
  portalCount: number
  escaleraCount: number
  plantaCount: number
  manoCount: number
  viviendaCount: number
  habitacionCount: number
  puntosMedicionEstimados: number | null
  estimacionDisponible: boolean
}

export interface PortalDto {
  id: string
  obraId: string
  obraNombre: string
  nombre: string
  observaciones: string | null
  manoCount: number
  viviendaCount: number
}

export interface ManoDto {
  id: string
  portalId: string
  portalNombre: string
  escaleraId: string
  escaleraNombre: string
  plantaId: string
  plantaNumero: number
  nombre: string
  numeroHabitacionesPredeterminado: number
  viviendaCount: number
}

export interface ViviendaDto {
  id: string
  obraId: string
  obraNombre: string
  portalId: string
  portalNombre: string
  escaleraId: string
  escaleraNombre: string
  plantaId: string
  manoId: string
  manoNombre: string
  planta: number
  puerta: string
  estado: EstadoVivienda
  observaciones: string | null
  habitacionCount: number
}

export interface TareaPuestaMarchaDto {
  clave: string
  titulo: string
  completada: boolean
}

export interface NotaObraDto {
  id: string
  obraId: string
  autor: string
  contenido: string
  fechaUtc: string
}

export interface HabitacionDto {
  id: string
  viviendaId: string
  nombre: string
  tipoHabitacionId: string | null
  tipoHabitacionNombre: string | null
}