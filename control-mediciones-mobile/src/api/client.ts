import * as SecureStore from 'expo-secure-store'
import type { AssignedInspection, AuthSession, InspectionSnapshot, SyncMeasurementResponse, QueuedMeasurement } from '../types'

const apiBaseUrl = process.env.EXPO_PUBLIC_API_BASE_URL?.replace(/\/$/, '') ?? ''
const authCookieKey = 'controlmediciones.auth-cookie'
const csrfCookieKey = 'controlmediciones.csrf-cookie'
const csrfRequestTokenKey = 'controlmediciones.csrf-request-token'
const sessionSnapshotKey = 'controlmediciones.session-snapshot'
const authCookieName = '__Host-ControlMediciones.Auth'
const csrfCookieName = '__Host-ControlMediciones.Antiforgery'

export class MobileApiError extends Error {
  public readonly status: number

  constructor(message: string, status: number) {
    super(message)
    this.name = 'MobileApiError'
    this.status = status
  }
}

export function getApiBaseUrl(): string {
  if (!apiBaseUrl || !apiBaseUrl.startsWith('https://')) {
    throw new MobileApiError('Configura EXPO_PUBLIC_API_BASE_URL con una dirección HTTPS.', 0)
  }
  return apiBaseUrl
}

export async function login(email: string, password: string): Promise<AuthSession> {
  const csrfToken = await getCsrfRequestToken()
  const response = await fetch(`${getApiBaseUrl()}/api/auth/login`, {
    method: 'POST',
    credentials: 'include',
    headers: await requestHeaders(csrfToken),
    body: JSON.stringify({ email, password, rememberMe: true }),
  })
  await saveCookies(response)
  const session = await parseResponse<AuthSession>(response)
  await SecureStore.setItemAsync(sessionSnapshotKey, JSON.stringify(session))
  return session
}

export async function getSession(): Promise<AuthSession> {
  return request<AuthSession>('/api/auth/me')
}

export async function restoreSession(): Promise<AuthSession | null> {
  const savedSession = await SecureStore.getItemAsync(sessionSnapshotKey)
  if (!savedSession) return null
  try {
    const currentSession = await getSession()
    await SecureStore.setItemAsync(sessionSnapshotKey, JSON.stringify(currentSession))
    return currentSession
  } catch (error) {
    if (error instanceof MobileApiError && error.status === 401) {
      await clearStoredSession()
      return null
    }
    if (error instanceof MobileApiError) throw error
    return JSON.parse(savedSession) as AuthSession
  }
}

export async function logout(): Promise<void> {
  await request<void>('/api/auth/logout', { method: 'POST' })
  await clearStoredSession()
}

export async function clearStoredSession(): Promise<void> {
  await SecureStore.deleteItemAsync(authCookieKey)
  await SecureStore.deleteItemAsync(csrfCookieKey)
  await SecureStore.deleteItemAsync(csrfRequestTokenKey)
  await SecureStore.deleteItemAsync(sessionSnapshotKey)
}

export async function getInspection(id: string): Promise<InspectionSnapshot> {
  return request<InspectionSnapshot>(`/api/inspecciones/${encodeURIComponent(id)}`)
}

export async function listAssignedInspections(): Promise<AssignedInspection[]> {
  return request<AssignedInspection[]>('/api/tecnicos/me/inspecciones')
}

export async function syncMeasurement(operation: QueuedMeasurement): Promise<SyncMeasurementResponse> {
  const csrfToken = await getCsrfRequestToken()
  const response = await fetch(`${getApiBaseUrl()}/api/sync/mediciones`, {
    method: 'POST',
    credentials: 'include',
    headers: await requestHeaders(csrfToken),
    body: JSON.stringify({
      operationId: operation.operationId,
      inspectionId: operation.inspectionId,
      measurementId: operation.measurementId,
      expectedRevision: operation.expectedRevision,
      valor: operation.valor,
      observaciones: operation.observaciones,
    }),
  })
  await saveCookies(response)

  if (response.status === 404 || response.status === 409) {
    return parseJson<SyncMeasurementResponse>(response)
  }

  return parseResponse<SyncMeasurementResponse>(response)
}

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  const method = init.method?.toUpperCase() ?? 'GET'
  const csrfToken = ['GET', 'HEAD', 'OPTIONS'].includes(method) ? undefined : await getCsrfRequestToken()
  const response = await fetch(`${getApiBaseUrl()}${path}`, {
    ...init,
    method,
    credentials: 'include',
    headers: await requestHeaders(csrfToken),
  })
  await saveCookies(response)
  return parseResponse<T>(response)
}

async function requestHeaders(csrfToken?: string): Promise<Headers> {
  const headers = new Headers({ Accept: 'application/json' })
  const cookie = (await Promise.all([
    SecureStore.getItemAsync(authCookieKey),
    SecureStore.getItemAsync(csrfCookieKey),
  ])).filter((value): value is string => Boolean(value)).join('; ')
  if (cookie) headers.set('Cookie', cookie)
  if (csrfToken) headers.set('X-CSRF-TOKEN', csrfToken)
  return headers
}

async function getCsrfRequestToken(): Promise<string> {
  const cachedToken = await SecureStore.getItemAsync(csrfRequestTokenKey)
  if (cachedToken) return cachedToken

  const response = await fetch(`${getApiBaseUrl()}/api/auth/csrf`, {
    credentials: 'include',
    headers: await requestHeaders(),
  })
  await saveCookies(response)
  const payload = await parseResponse<{ token: string }>(response)
  await SecureStore.setItemAsync(csrfRequestTokenKey, payload.token)
  return payload.token
}

async function saveCookies(response: Response): Promise<void> {
  const setCookie = response.headers.get('set-cookie')
  if (!setCookie) return

  const authCookie = extractCookie(setCookie, authCookieName)
  const csrfCookie = extractCookie(setCookie, csrfCookieName)
  if (authCookie) await SecureStore.setItemAsync(authCookieKey, authCookie)
  if (csrfCookie) await SecureStore.setItemAsync(csrfCookieKey, csrfCookie)
}

function extractCookie(header: string, name: string): string | null {
  const match = header.match(new RegExp(`(?:^|,\\s*)(${escapeRegExp(name)}=[^;,]+)`))
  return match?.[1] ?? null
}

function escapeRegExp(value: string): string {
  return value.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')
}

async function parseResponse<T>(response: Response): Promise<T> {
  if (response.status === 204) return undefined as T
  if (!response.ok) {
    const body = await parseJson<Record<string, unknown>>(response).catch(() => null)
    const message = typeof body?.detail === 'string'
      ? body.detail
      : typeof body?.title === 'string' ? body.title : 'La solicitud no se pudo completar.'
    throw new MobileApiError(message, response.status)
  }
  return parseJson<T>(response)
}

async function parseJson<T>(response: Response): Promise<T> {
  try {
    return await response.json() as T
  } catch {
    throw new MobileApiError('El servidor devolvió una respuesta no válida.', response.status)
  }
}