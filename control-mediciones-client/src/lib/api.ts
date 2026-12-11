export interface AuthSession {
  id: string
  email: string
  displayName: string
  roles: string[]
}

interface ProblemResponse {
  title?: string
  detail?: string
}

export class ApiError extends Error {
  public readonly status: number

  constructor(message: string, status: number) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

const apiBaseUrl = import.meta.env.VITE_API_BASE_URL ?? ''
let csrfToken: string | null = null
let pendingCsrfRequest: Promise<string> | null = null

export async function apiRequest<T>(path: string, options: RequestInit = {}): Promise<T> {
  const method = options.method?.toUpperCase() ?? 'GET'
  const headers = new Headers(options.headers)
  headers.set('Accept', 'application/json')

  if (options.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json')
  }

  if (!['GET', 'HEAD', 'OPTIONS'].includes(method)) {
    headers.set('X-CSRF-TOKEN', await getCsrfToken())
  }

  let response: Response
  try {
    response = await fetch(`${apiBaseUrl}${path}`, {
      ...options,
      method,
      headers,
      credentials: 'include',
    })
  } catch {
    throw new ApiError('No se pudo conectar con el servidor. Comprueba tu conexión e inténtalo de nuevo.', 0)
  }

  if (response.ok && ['/api/auth/login', '/api/auth/logout', '/api/auth/change-password'].includes(path)) {
    csrfToken = null
  }

  if (response.status === 204) {
    return undefined as T
  }

  const payload = await readResponse(response)
  if (!response.ok) {
    const problem = payload as ProblemResponse | null
    throw new ApiError(problem?.detail || problem?.title || 'La solicitud no se pudo completar.', response.status)
  }

  return payload as T
}

async function getCsrfToken(): Promise<string> {
  if (csrfToken) {
    return csrfToken
  }

  pendingCsrfRequest ??= fetch(`${apiBaseUrl}/api/auth/csrf`, {
    credentials: 'include',
    headers: { Accept: 'application/json' },
  })
    .then(async (response) => {
      if (!response.ok) {
        throw new ApiError('No se pudo iniciar una sesión protegida.', response.status)
      }

      const payload = (await response.json()) as { token?: string }
      if (!payload.token) {
        throw new ApiError('El servidor no devolvió el token de seguridad.', response.status)
      }

      csrfToken = payload.token
      return csrfToken
    })
    .finally(() => {
      pendingCsrfRequest = null
    })

  return pendingCsrfRequest
}

async function readResponse(response: Response): Promise<unknown> {
  if (!response.headers.get('content-type')?.includes('json')) {
    return null
  }

  try {
    return await response.json()
  } catch {
    return null
  }
}