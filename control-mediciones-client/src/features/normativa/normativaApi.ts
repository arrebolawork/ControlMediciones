import { apiRequest } from '../../lib/api'

export type TipoPuntoMedicion = 'Admision' | 'Extraccion'

export type EstadoVersionNormativa = 'Borrador' | 'Vigente' | 'Archivada'

export interface TipoHabitacionDto {
  id: string
  codigo: string
  nombre: string
  activo: boolean
}

export interface PuntoMedicionDto {
  id: string
  codigo: string
  nombre: string
  tipo: TipoPuntoMedicion
  unidad: string
  tipoHabitacionId: string | null
  tipoHabitacionNombre: string | null
  activo: boolean
}

export interface ReglaNormativaDto {
  id: string
  versionNormativaId: string
  puntoMedicionId: string
  puntoCodigo: string
  puntoNombre: string
  minimo: number
  unidad: string
  obligatoria: boolean
}

export interface VersionNormativaDto {
  id: string
  codigo: string
  nombre: string
  vigenteDesde: string
  vigenteHasta: string | null
  estado: EstadoVersionNormativa
  reglaCount: number
}

export interface VersionRuleInput {
  puntoMedicionId: string
  minimo: number
  unidad: string
  obligatoria: boolean
}

export const normativaApi = {
  listTiposHabitacion() {
    return apiRequest<TipoHabitacionDto[]>('/api/normativa/tipos-habitacion')
  },

  createTipoHabitacion(input: { codigo: string; nombre: string }) {
    return apiRequest<TipoHabitacionDto>('/api/normativa/tipos-habitacion', {
      method: 'POST', body: JSON.stringify(input),
    })
  },

  updateTipoHabitacion(id: string, input: { codigo: string; nombre: string; activo: boolean }) {
    return apiRequest<TipoHabitacionDto>(`/api/normativa/tipos-habitacion/${encodeURIComponent(id)}`, {
      method: 'PUT', body: JSON.stringify(input),
    })
  },

  listPuntosMedicion() {
    return apiRequest<PuntoMedicionDto[]>('/api/normativa/puntos-medicion')
  },

  createPuntoMedicion(input: {
    codigo: string
    nombre: string
    tipo: TipoPuntoMedicion
    unidad: string
    tipoHabitacionId: string | null
  }) {
    return apiRequest<PuntoMedicionDto>('/api/normativa/puntos-medicion', {
      method: 'POST', body: JSON.stringify(input),
    })
  },

  updatePuntoMedicion(id: string, input: {
    codigo: string
    nombre: string
    tipo: TipoPuntoMedicion
    unidad: string
    tipoHabitacionId: string | null
    activo: boolean
  }) {
    return apiRequest<PuntoMedicionDto>(`/api/normativa/puntos-medicion/${encodeURIComponent(id)}`, {
      method: 'PUT', body: JSON.stringify(input),
    })
  },

  listVersiones() {
    return apiRequest<VersionNormativaDto[]>('/api/normativa/versiones')
  },

  createVersion(input: {
    codigo: string
    nombre: string
    vigenteDesde: string
    vigenteHasta: string | null
    reglas: VersionRuleInput[]
  }) {
    return apiRequest<VersionNormativaDto>('/api/normativa/versiones', {
      method: 'POST', body: JSON.stringify(input),
    })
  },

  updateVersion(id: string, input: {
    codigo: string
    nombre: string
    vigenteDesde: string
    vigenteHasta: string | null
  }) {
    return apiRequest<VersionNormativaDto>(`/api/normativa/versiones/${encodeURIComponent(id)}`, {
      method: 'PUT', body: JSON.stringify(input),
    })
  },

  listReglas(versionId: string) {
    return apiRequest<ReglaNormativaDto[]>(`/api/normativa/versiones/${encodeURIComponent(versionId)}/reglas`)
  },

  addRegla(versionId: string, input: VersionRuleInput) {
    return apiRequest<ReglaNormativaDto>(`/api/normativa/versiones/${encodeURIComponent(versionId)}/reglas`, {
      method: 'POST', body: JSON.stringify(input),
    })
  },

  updateRegla(id: string, input: Omit<VersionRuleInput, 'puntoMedicionId'>) {
    return apiRequest<ReglaNormativaDto>(`/api/normativa/reglas/${encodeURIComponent(id)}`, {
      method: 'PUT', body: JSON.stringify(input),
    })
  },

  activateVersion(id: string) {
    return apiRequest<VersionNormativaDto>(`/api/normativa/versiones/${encodeURIComponent(id)}/activar`, {
      method: 'POST',
    })
  },

  archiveVersion(id: string) {
    return apiRequest<VersionNormativaDto>(`/api/normativa/versiones/${encodeURIComponent(id)}/archivar`, {
      method: 'POST',
    })
  },

  vigente(fecha: string) {
    return apiRequest<VersionNormativaDto>(`/api/normativa/vigente?fecha=${encodeURIComponent(fecha)}`)
  },
}