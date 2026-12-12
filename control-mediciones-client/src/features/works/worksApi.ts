import { apiRequest } from '../../lib/api'
import type {
  EstadoObra,
  EstadoVivienda,
  CrearObraConEstructuraInput,
  HabitacionDto,
  ManoDto,
  NotaObraDto,
  ObraDto,
  PagedResult,
  PortalDto,
  PrevisualizacionObraDto,
  TareaPuestaMarchaDto,
  ViviendaDto,
} from './types'

export interface ObraFilters {
  search: string
  cliente: string
  estado: EstadoObra | ''
  page: number
  pageSize: number
}

export interface ObraInput {
  nombre: string
  cliente: string | null
  direccion: string | null
  fechaInicio: string | null
  fechaLimiteEntrega: string | null
  observaciones: string | null
}

export interface ObraUpdateInput extends ObraInput {
  estado: EstadoObra
}

export interface PortalInput {
  nombre: string
  observaciones: string | null
}

export interface ManoInput {
  nombre: string
  numeroHabitacionesPredeterminado: number
}

export interface ViviendaInput {
  planta: number
  puerta: string
  observaciones: string | null
}

export interface ViviendaUpdateInput extends ViviendaInput {
  estado: EstadoVivienda
}

function toQueryString(values: object): string {
  const query = new URLSearchParams()
  Object.entries(values).forEach(([key, value]) => {
    if ((typeof value === 'string' && value !== '') || typeof value === 'number') {
      query.set(key, String(value))
    }
  })
  const queryString = query.toString()
  return queryString ? `?${queryString}` : ''
}

export const worksApi = {
  list(filters: ObraFilters) {
    return apiRequest<PagedResult<ObraDto>>(`/api/obras${toQueryString(filters)}`)
  },

  get(id: string) {
    return apiRequest<ObraDto>(`/api/obras/${encodeURIComponent(id)}`)
  },

  listNotas(obraId: string) {
    return apiRequest<NotaObraDto[]>(`/api/obras/${encodeURIComponent(obraId)}/notas`)
  },

  createNota(obraId: string, contenido: string) {
    return apiRequest<NotaObraDto>(`/api/obras/${encodeURIComponent(obraId)}/notas`, {
      method: 'POST',
      body: JSON.stringify({ contenido }),
    })
  },

  create(input: ObraInput) {
    return apiRequest<ObraDto>('/api/obras', { method: 'POST', body: JSON.stringify(input) })
  },

  previewStructure(input: CrearObraConEstructuraInput) {
    return apiRequest<PrevisualizacionObraDto>('/api/obras/estructura/previsualizar', {
      method: 'POST',
      body: JSON.stringify(input),
    })
  },

  createWithStructure(input: CrearObraConEstructuraInput) {
    return apiRequest<ObraDto>('/api/obras/estructura', {
      method: 'POST',
      body: JSON.stringify(input),
    })
  },

  update(id: string, input: ObraUpdateInput) {
    return apiRequest<ObraDto>(`/api/obras/${encodeURIComponent(id)}`, {
      method: 'PUT',
      body: JSON.stringify(input),
    })
  },

  delete(id: string) {
    return apiRequest<void>(`/api/obras/${encodeURIComponent(id)}`, { method: 'DELETE' })
  },

  listPortales(obraId: string) {
    return apiRequest<PortalDto[]>(`/api/obras/${encodeURIComponent(obraId)}/portales`)
  },

  createPortal(obraId: string, input: PortalInput) {
    return apiRequest<PortalDto>(`/api/obras/${encodeURIComponent(obraId)}/portales`, {
      method: 'POST',
      body: JSON.stringify(input),
    })
  },

  getPortal(id: string) {
    return apiRequest<PortalDto>(`/api/portales/${encodeURIComponent(id)}`)
  },

  updatePortal(id: string, input: PortalInput) {
    return apiRequest<PortalDto>(`/api/portales/${encodeURIComponent(id)}`, {
      method: 'PUT',
      body: JSON.stringify(input),
    })
  },

  deletePortal(id: string) {
    return apiRequest<void>(`/api/portales/${encodeURIComponent(id)}`, { method: 'DELETE' })
  },

  listManos(portalId: string) {
    return apiRequest<ManoDto[]>(`/api/portales/${encodeURIComponent(portalId)}/manos`)
  },

  createMano(portalId: string, input: ManoInput) {
    return apiRequest<ManoDto>(`/api/portales/${encodeURIComponent(portalId)}/manos`, {
      method: 'POST',
      body: JSON.stringify(input),
    })
  },

  updateMano(id: string, input: ManoInput) {
    return apiRequest<ManoDto>(`/api/manos/${encodeURIComponent(id)}`, {
      method: 'PUT',
      body: JSON.stringify(input),
    })
  },

  deleteMano(id: string) {
    return apiRequest<void>(`/api/manos/${encodeURIComponent(id)}`, { method: 'DELETE' })
  },

  listViviendasByObra(obraId: string, search: string, estado: EstadoVivienda | '', page: number, pageSize: number) {
    return apiRequest<PagedResult<ViviendaDto>>(`/api/obras/${encodeURIComponent(obraId)}/viviendas${toQueryString({
      search,
      estado,
      page,
      pageSize,
    })}`)
  },

  listViviendasByPortal(portalId: string, search: string, estado: EstadoVivienda | '', page: number, pageSize: number) {
    return apiRequest<PagedResult<ViviendaDto>>(`/api/portales/${encodeURIComponent(portalId)}/viviendas${toQueryString({
      search,
      estado,
      page,
      pageSize,
    })}`)
  },

  listViviendasByMano(manoId: string, search: string, estado: EstadoVivienda | '', page: number, pageSize: number) {
    return apiRequest<PagedResult<ViviendaDto>>(`/api/manos/${encodeURIComponent(manoId)}/viviendas${toQueryString({
      search,
      estado,
      page,
      pageSize,
    })}`)
  },

  createVivienda(manoId: string, input: ViviendaInput) {
    return apiRequest<ViviendaDto>(`/api/manos/${encodeURIComponent(manoId)}/viviendas`, {
      method: 'POST',
      body: JSON.stringify(input),
    })
  },

  getVivienda(id: string) {
    return apiRequest<ViviendaDto>(`/api/viviendas/${encodeURIComponent(id)}`)
  },

  getChecklistPuestaMarcha(id: string) {
    return apiRequest<TareaPuestaMarchaDto[]>(`/api/viviendas/${encodeURIComponent(id)}/puesta-marcha`)
  },

  updateChecklistPuestaMarcha(id: string, clave: string, completada: boolean) {
    return apiRequest<void>(`/api/viviendas/${encodeURIComponent(id)}/puesta-marcha/${encodeURIComponent(clave)}`, {
      method: 'PUT',
      body: JSON.stringify({ completada }),
    })
  },

  updateVivienda(id: string, input: ViviendaUpdateInput) {
    return apiRequest<ViviendaDto>(`/api/viviendas/${encodeURIComponent(id)}`, {
      method: 'PUT',
      body: JSON.stringify(input),
    })
  },

  deleteVivienda(id: string) {
    return apiRequest<void>(`/api/viviendas/${encodeURIComponent(id)}`, { method: 'DELETE' })
  },

  listHabitaciones(viviendaId: string) {
    return apiRequest<HabitacionDto[]>(`/api/viviendas/${encodeURIComponent(viviendaId)}/habitaciones`)
  },

  updateHabitaciones(viviendaId: string, habitaciones: { nombre: string; tipoHabitacionId: string | null }[]) {
    return apiRequest<HabitacionDto[]>(`/api/viviendas/${encodeURIComponent(viviendaId)}/habitaciones`, {
      method: 'PUT',
      body: JSON.stringify({ habitaciones }),
    })
  },
}