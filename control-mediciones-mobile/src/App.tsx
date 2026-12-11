import { useCallback, useEffect, useRef, useState } from 'react'
import { ActivityIndicator, Alert, Pressable, ScrollView, StyleSheet, Text, TextInput, View } from 'react-native'
import { StatusBar } from 'expo-status-bar'
import * as Crypto from 'expo-crypto'
import * as Network from 'expo-network'
import { SQLiteProvider, useSQLiteContext } from 'expo-sqlite'
import { clearStoredSession, getInspection, listAssignedInspections, login, logout, restoreSession } from './api/client'
import { cacheInspection, getCachedInspection, getCachedInspections, getPendingSyncOperations, getSyncOperationsByInspection, queueMeasurementUpdate, resetInspectionFromServer } from './storage/database'
import { synchronizePendingChanges } from './sync/syncService'
import type { AssignedInspection, AuthSession, InspectionSnapshot, QueuedMeasurement } from './types'

export default function App() {
  return (
    <SQLiteProvider databaseName="control-mediciones.db" onInit={initializeDatabase}>
      <MobileRoot />
    </SQLiteProvider>
  )
}

async function initializeDatabase(database: Parameters<typeof cacheInspection>[0]): Promise<void> {
  await import('./storage/database').then(module => module.initializeDatabase(database))
}

function MobileRoot() {
  const [session, setSession] = useState<AuthSession | null>(null)
  const [checkingSession, setCheckingSession] = useState(true)
  const [online, setOnline] = useState(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    let active = true
    void restoreSession().then(value => {
      if (active) setSession(value)
    }).catch(reason => {
      if (active) setError(errorText(reason))
    }).finally(() => {
      if (active) setCheckingSession(false)
    })

    void Network.getNetworkStateAsync().then(state => {
      if (active) setOnline(Boolean(state.isConnected && state.isInternetReachable !== false))
    })
    const subscription = Network.addNetworkStateListener(state =>
      setOnline(Boolean(state.isConnected && state.isInternetReachable !== false)))

    return () => {
      active = false
      subscription.remove()
    }
  }, [])

  const signOut = async () => {
    try {
      await logout()
    } catch {
      await clearStoredSession()
    }
    setSession(null)
  }

  return (
    <View style={styles.app}>
      <StatusBar style="dark" />
      {checkingSession ? <LoadingScreen /> : session
        ? <InspectionWorkspace session={session} online={online} onSignOut={signOut} />
        : <LoginScreen online={online} error={error} onError={setError} onSuccess={setSession} />}
    </View>
  )
}

function LoginScreen({ online, error, onError, onSuccess }: {
  online: boolean
  error: string | null
  onError: (message: string | null) => void
  onSuccess: (session: AuthSession) => void
}) {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [busy, setBusy] = useState(false)

  const submit = async () => {
    if (!email.trim() || !password) {
      onError('Introduce el correo y la contraseña.')
      return
    }
    setBusy(true)
    onError(null)
    try {
      onSuccess(await login(email.trim(), password))
    } catch (reason) {
      onError(errorText(reason))
    } finally {
      setBusy(false)
    }
  }

  return (
    <ScrollView contentContainerStyle={styles.loginPage} keyboardShouldPersistTaps="handled">
      <View style={styles.loginBrand}><Text style={styles.brandMark}>CM</Text><Text style={styles.brandName}>ControlMediciones</Text></View>
      <View style={styles.loginCard}>
        <Text style={styles.eyebrow}>MODO TÉCNICO</Text>
        <Text style={styles.title}>Iniciar sesión</Text>
        <Text style={styles.subtitle}>Accede a las inspecciones asignadas.</Text>
        <TextInput style={styles.input} autoCapitalize="none" autoComplete="email" keyboardType="email-address"
          placeholder="Correo electrónico" value={email} onChangeText={setEmail} />
        <TextInput style={styles.input} autoCapitalize="none" autoComplete="password" secureTextEntry
          placeholder="Contraseña" value={password} onChangeText={setPassword} />
        {!online && <Text style={styles.offlineNotice}>Conéctate para iniciar sesión. Las inspecciones guardadas seguirán disponibles sin conexión.</Text>}
        {error && <Text accessibilityRole="alert" style={styles.errorText}>{error}</Text>}
        <PrimaryButton title="Entrar" loading={busy} onPress={submit} disabled={!online || busy} />
      </View>
      <Text style={styles.footerText}>Las credenciales se protegen en el almacenamiento seguro del dispositivo.</Text>
    </ScrollView>
  )
}

function InspectionWorkspace({ session, online, onSignOut }: {
  session: AuthSession
  online: boolean
  onSignOut: () => void
}) {
  const database = useSQLiteContext()
  const [inspections, setInspections] = useState<InspectionSnapshot[]>([])
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [inspectionIdInput, setInspectionIdInput] = useState('')
  const [selectedInspection, setSelectedInspection] = useState<InspectionSnapshot | null>(null)
  const [pendingOperations, setPendingOperations] = useState<QueuedMeasurement[]>([])
  const [selectedOperations, setSelectedOperations] = useState<QueuedMeasurement[]>([])
  const [assignedInspections, setAssignedInspections] = useState<AssignedInspection[]>([])
  const [assignedLoaded, setAssignedLoaded] = useState(false)
  const [assignedError, setAssignedError] = useState<string | null>(null)
  const [loadingLocal, setLoadingLocal] = useState(true)
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  const syncing = useRef(false)

  useEffect(() => {
    let active = true
    void Promise.all([getCachedInspections(database), getPendingSyncOperations(database)]).then(async ([cached, pending]) => {
      if (!active) return
      setInspections(cached)
      setPendingOperations(pending)
      if (cached.length > 0) {
        setSelectedId(cached[0].id)
        setSelectedInspection(cached[0])
        setSelectedOperations(await getSyncOperationsByInspection(database, cached[0].id))
      }
    }).catch(reason => {
      if (active) setError(errorText(reason))
    }).finally(() => {
      if (active) setLoadingLocal(false)
    })

    return () => { active = false }
  }, [database])

  useEffect(() => {
    if (!online) return
    let active = true
    void listAssignedInspections().then(items => {
      if (active) {
        setAssignedInspections(items)
        setAssignedError(null)
      }
    }).catch(reason => {
      if (active) setAssignedError(errorText(reason))
    }).finally(() => {
      if (active) setAssignedLoaded(true)
    })
    return () => { active = false }
  }, [online, session.id])

  const refreshLocalData = useCallback(async (requestedId?: string | null) => {
    const inspectionId = requestedId === undefined ? selectedId : requestedId
    const [cached, pending] = await Promise.all([
      getCachedInspections(database),
      getPendingSyncOperations(database),
    ])
    setInspections(cached)
    setPendingOperations(pending)
    if (inspectionId) {
      setSelectedInspection(await getCachedInspection(database, inspectionId))
      setSelectedId(inspectionId)
      setSelectedOperations(await getSyncOperationsByInspection(database, inspectionId))
    } else {
      setSelectedId(null)
      setSelectedInspection(null)
      setSelectedOperations([])
    }
  }, [database, selectedId])

  const downloadInspectionById = async (id: string) => {
    if (!id) {
      setError('Introduce el identificador de una inspección asignada.')
      return
    }
    setBusy(true)
    setError(null)
    setMessage(null)
    try {
      const inspection = await getInspection(id)
      await cacheInspection(database, inspection)
      await refreshLocalData(inspection.id)
      setMessage('Inspección descargada y guardada para trabajar sin conexión.')
    } catch (reason) {
      setError(errorText(reason))
    } finally {
      setBusy(false)
    }
  }

  const downloadInspection = () => downloadInspectionById(inspectionIdInput.trim())

  const updateLocalMeasurement = async (measurementId: string, value: number | null, observations: string | null) => {
    if (!selectedInspection) return
    setError(null)
    setMessage(null)
    try {
      await queueMeasurementUpdate(database, {
        operationId: Crypto.randomUUID(),
        inspectionId: selectedInspection.id,
        measurementId,
        valor: value,
        observaciones: observations,
        createdAt: Date.now(),
      })
      await refreshLocalData(selectedInspection.id)
      setMessage('Cambio guardado localmente y añadido a la cola de sincronización.')
    } catch (reason) {
      setError(errorText(reason))
    }
  }

  const synchronize = useCallback(async () => {
    if (syncing.current || !online) return
    syncing.current = true
    setBusy(true)
    setError(null)
    setMessage(null)
    try {
      const result = await synchronizePendingChanges(database)
      await refreshLocalData()
      if (result.errorStatus === 401 || result.errorStatus === 403) {
        setError('La sesión ya no tiene permiso para sincronizar. Inicia sesión de nuevo o contacta con tu supervisor.')
      } else if (result.error) {
        setError(result.error)
      } else if (result.conflicts > 0) {
        setError(`${result.conflicts} cambio(s) requieren resolver un conflicto antes de continuar.`)
      } else if (result.pausedForNetwork) {
        setMessage('La conexión no está disponible. Los cambios siguen guardados en el dispositivo.')
      } else {
        setMessage(`${result.applied + result.repeated} cambio(s) sincronizados; ${result.repeated} repetido(s) no duplicados.`)
      }
    } catch (reason) {
      setError(errorText(reason))
    } finally {
      syncing.current = false
      setBusy(false)
    }
  }, [database, online, refreshLocalData])

  useEffect(() => {
    if (online && pendingOperations.length > 0) {
      void synchronize()
    }
  }, [online, pendingOperations.length, synchronize])

  const resolveConflictByDiscarding = (inspectionId: string) => {
    Alert.alert('Resolver conflicto', 'Descartarás los cambios locales pendientes de esta inspección y descargarás la versión del servidor.', [
      { text: 'Cancelar', style: 'cancel' },
      { text: 'Descartar y actualizar', style: 'destructive', onPress: () => { void discardAndRefresh(inspectionId) } },
    ])
  }

  const discardAndRefresh = async (inspectionId: string) => {
    setBusy(true)
    setError(null)
    try {
      const serverInspection = await getInspection(inspectionId)
      await resetInspectionFromServer(database, serverInspection)
      await refreshLocalData(inspectionId)
      setMessage('Conflicto resuelto: se descartaron los cambios locales y se descargó la revisión actual.')
    } catch (reason) {
      setError(errorText(reason))
    } finally {
      setBusy(false)
    }
  }

  const selectedQueue = selectedInspection
    ? selectedOperations.filter(operation => operation.inspectionId === selectedInspection.id)
    : []

  return (
    <View style={styles.workspace}>
      <View style={styles.mobileHeader}>
        <View><Text style={styles.mobileBrand}>ControlMediciones</Text><Text style={styles.mobileUser}>{session.displayName}</Text></View>
        <View style={styles.headerActions}>
          <View style={[styles.networkBadge, online ? styles.networkOnline : styles.networkOffline]}>
            <Text style={styles.networkText}>{online ? 'En línea' : 'Sin conexión'}</Text>
          </View>
          <Pressable onPress={onSignOut} accessibilityRole="button"><Text style={styles.signOut}>Salir</Text></Pressable>
        </View>
      </View>

      <ScrollView contentContainerStyle={styles.workspaceContent} keyboardShouldPersistTaps="handled">
        <Text style={styles.eyebrow}>TRABAJO OFFLINE</Text>
        <Text style={styles.title}>Inspecciones</Text>
        <Text style={styles.subtitle}>Descarga una inspección, registra mediciones sin conexión y sincroniza cuando vuelvas a tener red.</Text>

        <View style={styles.downloadRow}>
          <TextInput style={[styles.input, styles.inspectionIdInput]} placeholder="Identificador de inspección"
            value={inspectionIdInput} onChangeText={setInspectionIdInput} autoCapitalize="none" />
          <PrimaryButton title="Descargar" loading={busy} onPress={downloadInspection} disabled={!online || busy} />
        </View>

        <View style={styles.assignedPanel}>
          <View style={styles.assignedHeader}>
            <Text style={styles.sectionTitle}>Inspecciones asignadas</Text>
            {online && <Pressable onPress={() => {
              setAssignedLoaded(false)
              void listAssignedInspections().then(setAssignedInspections).catch(reason => setAssignedError(errorText(reason)))
                .finally(() => setAssignedLoaded(true))
            }}><Text style={styles.refreshText}>Actualizar</Text></Pressable>}
          </View>
          {!online ? <Text style={styles.secondaryText}>Conéctate para actualizar las inspecciones asignadas; las ya descargadas siguen disponibles.</Text>
            : assignedError ? <Text style={styles.errorText}>{assignedError}</Text>
              : !assignedLoaded ? <Text style={styles.secondaryText}>Cargando asignaciones…</Text>
                : assignedInspections.length === 0 ? <Text style={styles.secondaryText}>No tienes inspecciones asignadas para descargar.</Text>
                  : assignedInspections.map(item => <View style={styles.assignedInspectionRow} key={item.id}>
                    <View style={styles.assignedInspectionCopy}>
                      <Text style={styles.inspectionListTitle}>{item.obraNombre} · {item.portalNombre}</Text>
                      <Text style={styles.secondaryText}>{item.planta}º {item.puerta} · {item.fecha} · {item.estado}</Text>
                    </View>
                    <PrimaryButton title={inspections.some(cached => cached.id === item.id) ? 'Actualizar' : 'Descargar'}
                      loading={busy} onPress={() => downloadInspectionById(item.id)} disabled={!online || busy} />
                  </View>)}
        </View>

        <View style={styles.queueSummary}>
          <Text style={styles.queueCount}>{pendingOperations.length}</Text>
          <Text style={styles.queueLabel}>cambios pendientes</Text>
          <PrimaryButton title="Sincronizar" loading={busy} onPress={synchronize} disabled={!online || busy || pendingOperations.length === 0} />
        </View>

        {message && <Text accessibilityRole="status" style={styles.successText}>{message}</Text>}
        {error && <Text accessibilityRole="alert" style={styles.errorText}>{error}</Text>}

        {loadingLocal ? <LoadingScreen /> : <View style={styles.twoColumnLayout}>
          <View style={styles.inspectionListPanel}>
            <Text style={styles.sectionTitle}>Guardadas en el dispositivo</Text>
            {inspections.length === 0 ? <Text style={styles.secondaryText}>Descarga una inspección mientras tengas conexión.</Text> : inspections.map(item => (
              <Pressable key={item.id} onPress={() => { void refreshLocalData(item.id) }}
                style={[styles.inspectionListItem, selectedId === item.id && styles.inspectionListItemSelected]}>
                <Text style={styles.inspectionListTitle}>{item.fecha} · {item.estado}</Text>
                <Text style={styles.secondaryText}>{item.versionNormativa} · revisión {item.revision}</Text>
              </Pressable>
            ))}
          </View>

          <View style={styles.measurementsPanel}>
            {!selectedInspection ? <Text style={styles.secondaryText}>Selecciona una inspección guardada para consultar sus mediciones.</Text> : (
              <>
                <Text style={styles.sectionTitle}>Inspección {selectedInspection.fecha}</Text>
                <Text style={styles.secondaryText}>{selectedInspection.estado} · revisión del servidor {selectedInspection.revision} · {selectedInspection.versionNormativa}</Text>
                {selectedQueue.some(operation => operation.status === 'conflict') && (
                  <View style={styles.conflictPanel}>
                    <Text style={styles.conflictTitle}>Conflicto de sincronización</Text>
                    <Text style={styles.secondaryText}>La inspección cambió en el servidor. Elige explícitamente descargar la versión actual y descartar esta cola local.</Text>
                    {selectedQueue.filter(operation => operation.status === 'conflict').map(operation => (
                      <Text key={operation.operationId} style={styles.conflictMessage}>
                        {operation.conflict ?? `Operación ${operation.operationId}`}
                      </Text>
                    ))}
                    <PrimaryButton title="Descartar cambios y actualizar" onPress={() => resolveConflictByDiscarding(selectedInspection.id)} disabled={busy || !online} />
                  </View>
                )}
                {selectedInspection.mediciones.map(measurement => (
                  <MeasurementEditor key={measurement.id} measurement={measurement} onSave={updateLocalMeasurement} />
                ))}
              </>
            )}
          </View>
        </View>}
      </ScrollView>
    </View>
  )
}

function MeasurementEditor({ measurement, onSave }: {
  measurement: InspectionSnapshot['mediciones'][number]
  onSave: (id: string, value: number | null, observations: string | null) => Promise<void>
}) {
  const [value, setValue] = useState(measurement.valor?.toString() ?? '')
  const [observations, setObservations] = useState(measurement.observaciones ?? '')
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    setValue(measurement.valor?.toString() ?? '')
    setObservations(measurement.observaciones ?? '')
  }, [measurement.valor, measurement.observaciones])

  const submit = async () => {
    const normalized = value.trim().replace(',', '.')
    const numericValue = normalized === '' ? null : Number(normalized)
    if (numericValue !== null && (!Number.isFinite(numericValue) || numericValue < 0)) {
      setError('Introduce un valor numérico igual o mayor que cero.')
      return
    }

    setError(null)
    await onSave(measurement.id, numericValue, observations.trim() || null)
  }

  const displayName = measurement.habitacionNombre ?? 'Medición general'
  const outcome = measurement.valor === null ? (measurement.obligatoria ? 'Incompleta' : 'Pendiente')
    : measurement.valor >= measurement.minimoAplicado ? 'Favorable' : 'Desfavorable'

  return (
    <View style={styles.measurementCard}>
      <View style={styles.measurementHeader}>
        <View style={styles.measurementTitleArea}>
          <Text style={styles.measurementTitle}>{measurement.codigoPunto} · {measurement.nombrePunto}</Text>
          <Text style={styles.secondaryText}>{displayName} · mínimo {measurement.minimoAplicado} {measurement.unidadAplicada}</Text>
          <Text style={styles.secondaryText}>{measurement.obligatoria ? 'Obligatoria' : 'Opcional'} · {measurement.versionNormativa}</Text>
        </View>
        <Text style={[styles.outcome, outcome === 'Desfavorable' ? styles.outcomeBad : outcome === 'Favorable' ? styles.outcomeGood : styles.outcomePending]}>
          {outcome}
        </Text>
      </View>
      <TextInput value={value} onChangeText={setValue} keyboardType="decimal-pad" placeholder={`Valor (${measurement.unidadAplicada})`}
        style={styles.input} accessibilityLabel={`Valor medido para ${measurement.nombrePunto}`} />
      <TextInput value={observations} onChangeText={setObservations} placeholder="Observaciones" style={styles.input} />
      {error && <Text accessibilityRole="alert" style={styles.errorText}>{error}</Text>}
      <PrimaryButton title="Guardar en cola offline" onPress={() => void submit()} />
    </View>
  )
}

function PrimaryButton({ title, loading, onPress, disabled }: {
  title: string
  loading?: boolean
  onPress: () => void
  disabled?: boolean
}) {
  return <Pressable accessibilityRole="button" disabled={disabled || loading} onPress={onPress}
    style={[styles.primaryButton, (disabled || loading) && styles.buttonDisabled]}>
    {loading ? <ActivityIndicator color="#fff" /> : <Text style={styles.primaryButtonText}>{title}</Text>}
  </Pressable>
}

function LoadingScreen() {
  return <View style={styles.centered}><ActivityIndicator size="large" color="#1b6b46" /><Text style={styles.secondaryText}>Comprobando la sesión…</Text></View>
}

function errorText(error: unknown): string {
  return error instanceof Error ? error.message : 'Se produjo un error inesperado.'
}

const styles = StyleSheet.create({
  app: { flex: 1, backgroundColor: '#f5f7f5' },
  loginPage: { flexGrow: 1, justifyContent: 'center', padding: 22, backgroundColor: '#f5f7f5' },
  loginBrand: { alignItems: 'center', flexDirection: 'row', gap: 10, justifyContent: 'center', marginBottom: 22 },
  brandMark: { backgroundColor: '#b7e5cd', borderRadius: 10, color: '#14332a', fontWeight: '800', overflow: 'hidden', padding: 10 },
  brandName: { color: '#193329', fontSize: 16, fontWeight: '700' },
  loginCard: { backgroundColor: '#fff', borderColor: '#e3e9e4', borderRadius: 14, borderWidth: 1, padding: 20 },
  eyebrow: { color: '#56806c', fontSize: 10, fontWeight: '700', letterSpacing: 1.2, marginBottom: 7 },
  title: { color: '#17231f', fontSize: 27, fontWeight: '700', marginBottom: 5 },
  subtitle: { color: '#758178', fontSize: 13, lineHeight: 19, marginBottom: 16 },
  input: { backgroundColor: '#fff', borderColor: '#dce4de', borderRadius: 8, borderWidth: 1, color: '#20342a', fontSize: 14, marginBottom: 10, minHeight: 46, paddingHorizontal: 12 },
  primaryButton: { alignItems: 'center', backgroundColor: '#1b4936', borderRadius: 9, justifyContent: 'center', minHeight: 44, paddingHorizontal: 14, paddingVertical: 11 },
  primaryButtonText: { color: '#fff', fontSize: 13, fontWeight: '700', textAlign: 'center' },
  buttonDisabled: { opacity: 0.5 },
  errorText: { color: '#a43e3e', fontSize: 12, marginBottom: 10 },
  successText: { color: '#26734a', fontSize: 12, marginBottom: 10 },
  offlineNotice: { backgroundColor: '#fff6db', borderRadius: 8, color: '#775c1b', fontSize: 12, lineHeight: 17, marginBottom: 12, padding: 10 },
  footerText: { color: '#829087', fontSize: 10, marginTop: 16, textAlign: 'center' },
  workspace: { flex: 1, paddingTop: 48 },
  mobileHeader: { alignItems: 'center', backgroundColor: '#fff', borderBottomColor: '#e5ebe6', borderBottomWidth: 1, flexDirection: 'row', justifyContent: 'space-between', left: 0, paddingHorizontal: 16, paddingVertical: 10, position: 'absolute', right: 0, top: 0, zIndex: 2 },
  mobileBrand: { color: '#1c3327', fontSize: 12, fontWeight: '700' },
  mobileUser: { color: '#78857d', fontSize: 10, marginTop: 2 },
  headerActions: { alignItems: 'center', flexDirection: 'row', gap: 12 },
  networkBadge: { borderRadius: 20, paddingHorizontal: 9, paddingVertical: 5 },
  networkOnline: { backgroundColor: '#e5f4e9' },
  networkOffline: { backgroundColor: '#fff0d4' },
  networkText: { color: '#405d49', fontSize: 10, fontWeight: '600' },
  signOut: { color: '#476552', fontSize: 12, fontWeight: '600' },
  workspaceContent: { flexGrow: 1, padding: 16, paddingBottom: 36 },
  downloadRow: { flexDirection: 'row', gap: 8, marginBottom: 12 },
  inspectionIdInput: { flex: 1 },
  assignedPanel: { backgroundColor: '#fff', borderColor: '#e2e8e3', borderRadius: 11, borderWidth: 1, marginTop: 12, padding: 12 },
  assignedHeader: { alignItems: 'center', flexDirection: 'row', justifyContent: 'space-between', marginBottom: 8 },
  refreshText: { color: '#28714b', fontSize: 11, fontWeight: '700' },
  assignedInspectionRow: { alignItems: 'center', borderTopColor: '#edf0ed', borderTopWidth: 1, flexDirection: 'row', gap: 10, paddingVertical: 9 },
  assignedInspectionCopy: { flex: 1, gap: 3 },
  queueSummary: { alignItems: 'center', backgroundColor: '#eaf3ec', borderRadius: 10, flexDirection: 'row', gap: 8, marginBottom: 10, padding: 10 },
  queueCount: { color: '#1c6b43', fontSize: 18, fontWeight: '800' },
  queueLabel: { color: '#4d6555', flex: 1, fontSize: 11 },
  twoColumnLayout: { flex: 1, gap: 12, marginTop: 14 },
  inspectionListPanel: { backgroundColor: '#fff', borderColor: '#e2e8e3', borderRadius: 11, borderWidth: 1, padding: 12 },
  measurementsPanel: { flex: 1, gap: 9, marginTop: 14 },
  sectionTitle: { color: '#25392d', fontSize: 14, fontWeight: '700', marginBottom: 8 },
  secondaryText: { color: '#78857d', fontSize: 10, lineHeight: 15 },
  inspectionListItem: { borderColor: '#e8ede8', borderRadius: 8, borderWidth: 1, marginBottom: 7, padding: 10 },
  inspectionListItemSelected: { backgroundColor: '#f0f7f1', borderColor: '#82b191' },
  inspectionListTitle: { color: '#26392e', fontSize: 11, fontWeight: '700', marginBottom: 4 },
  conflictPanel: { backgroundColor: '#fff2db', borderColor: '#e3c36d', borderRadius: 9, borderWidth: 1, gap: 8, marginBottom: 10, padding: 12 },
  conflictTitle: { color: '#785d1f', fontSize: 13, fontWeight: '700' },
  conflictMessage: { color: '#785d1f', fontSize: 11, lineHeight: 16 },
  measurementCard: { backgroundColor: '#fff', borderColor: '#e2e8e3', borderRadius: 10, borderWidth: 1, marginBottom: 9, padding: 12 },
  measurementHeader: { alignItems: 'flex-start', flexDirection: 'row', gap: 8, justifyContent: 'space-between', marginBottom: 10 },
  measurementTitleArea: { flex: 1, gap: 3 },
  measurementTitle: { color: '#20342a', fontSize: 13, fontWeight: '700' },
  outcome: { fontSize: 10, fontWeight: '700' },
  outcomeGood: { color: '#26734a' },
  outcomeBad: { color: '#a43e3e' },
  outcomePending: { color: '#9a761e' },
  centered: { alignItems: 'center', flex: 1, gap: 12, justifyContent: 'center' },
})