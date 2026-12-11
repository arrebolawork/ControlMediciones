import * as Crypto from 'expo-crypto'
import * as SecureStore from 'expo-secure-store'
import type { SQLiteDatabase } from 'expo-sqlite'
import type { InspectionMeasurement, InspectionSnapshot, QueuedMeasurement } from '../types'

const databaseKeyName = 'controlmediciones.local-database-key'

interface InspectionRow {
  id: string
  revision: number
  viviendaId: string
  tecnicoId: string
  fecha: string
  versionNormativaId: string
  versionNormativa: string
  estado: InspectionSnapshot['estado']
  creadaEnUtc: string
}

interface MeasurementRow {
  id: string
  habitacionId: string | null
  habitacionNombre: string | null
  puntoMedicionId: string
  codigoPunto: string
  nombrePunto: string
  tipoPunto: InspectionMeasurement['tipoPunto']
  versionNormativa: string
  minimoAplicado: number
  unidadAplicada: string
  obligatoria: number
  valor: number | null
  observaciones: string | null
  resultado: InspectionMeasurement['resultado']
}

export async function initializeDatabase(database: SQLiteDatabase): Promise<void> {
  let key = await SecureStore.getItemAsync(databaseKeyName)
  if (!key) {
    key = Crypto.randomUUID()
    await SecureStore.setItemAsync(databaseKeyName, key)
  }

  await database.execAsync(`PRAGMA key = '${key.replaceAll("'", "''")}'`)
  await database.execAsync('PRAGMA foreign_keys = ON; PRAGMA journal_mode = WAL;')
  await database.execAsync(`
    CREATE TABLE IF NOT EXISTS cached_inspections (
      id TEXT PRIMARY KEY NOT NULL,
      revision INTEGER NOT NULL,
      vivienda_id TEXT NOT NULL,
      tecnico_id TEXT NOT NULL,
      fecha TEXT NOT NULL,
      version_normativa_id TEXT NOT NULL,
      version_normativa TEXT NOT NULL,
      estado TEXT NOT NULL,
      creada_en_utc TEXT NOT NULL,
      stored_at INTEGER NOT NULL
    );
    CREATE TABLE IF NOT EXISTS cached_measurements (
      id TEXT PRIMARY KEY NOT NULL,
      inspection_id TEXT NOT NULL,
      habitacion_id TEXT,
      habitacion_nombre TEXT,
      punto_medicion_id TEXT NOT NULL,
      codigo_punto TEXT NOT NULL,
      nombre_punto TEXT NOT NULL,
      tipo_punto TEXT NOT NULL,
      version_normativa TEXT NOT NULL,
      minimo_aplicado REAL NOT NULL,
      unidad_aplicada TEXT NOT NULL,
      obligatoria INTEGER NOT NULL,
      valor REAL,
      observaciones TEXT,
      resultado TEXT NOT NULL,
      FOREIGN KEY (inspection_id) REFERENCES cached_inspections(id) ON DELETE CASCADE
    );
    CREATE INDEX IF NOT EXISTS ix_cached_measurements_inspection ON cached_measurements(inspection_id);
    CREATE TABLE IF NOT EXISTS sync_queue (
      sequence INTEGER PRIMARY KEY AUTOINCREMENT,
      operation_id TEXT NOT NULL UNIQUE,
      inspection_id TEXT NOT NULL,
      measurement_id TEXT NOT NULL,
      expected_revision INTEGER NOT NULL,
      valor REAL,
      observaciones TEXT,
      created_at INTEGER NOT NULL,
      status TEXT NOT NULL DEFAULT 'pending',
      conflict TEXT
    );
    CREATE INDEX IF NOT EXISTS ix_sync_queue_status_sequence ON sync_queue(status, sequence);
    CREATE INDEX IF NOT EXISTS ix_sync_queue_inspection_status ON sync_queue(inspection_id, status);
    CREATE TABLE IF NOT EXISTS local_attachments (
      id TEXT PRIMARY KEY NOT NULL,
      inspection_id TEXT NOT NULL,
      local_uri TEXT NOT NULL,
      media_type TEXT NOT NULL,
      created_at INTEGER NOT NULL,
      status TEXT NOT NULL DEFAULT 'pending'
    );
    PRAGMA user_version = 1;
  `)
}

export async function cacheInspection(database: SQLiteDatabase, inspection: InspectionSnapshot): Promise<void> {
  const pending = await database.getFirstAsync<{ count: number }>(
    `SELECT COUNT(*) AS count FROM sync_queue
     WHERE inspection_id = ? AND status IN ('pending', 'conflict')`, inspection.id)
  if ((pending?.count ?? 0) > 0) {
    throw new Error('Sincroniza o resuelve los cambios pendientes antes de volver a descargar esta inspección.')
  }

  await database.withTransactionAsync(() => storeServerInspection(database, inspection))
}

export async function getCachedInspection(database: SQLiteDatabase, inspectionId: string): Promise<InspectionSnapshot | null> {
  const row = await database.getFirstAsync<InspectionRow>(
    `SELECT id, revision, vivienda_id AS viviendaId, tecnico_id AS tecnicoId, fecha,
            version_normativa_id AS versionNormativaId, version_normativa AS versionNormativa,
            estado, creada_en_utc AS creadaEnUtc
     FROM cached_inspections WHERE id = ?`, inspectionId)
  if (!row) return null

  const mediciones = await database.getAllAsync<MeasurementRow>(
    `SELECT id, habitacion_id AS habitacionId, habitacion_nombre AS habitacionNombre,
            punto_medicion_id AS puntoMedicionId, codigo_punto AS codigoPunto,
            nombre_punto AS nombrePunto, tipo_punto AS tipoPunto,
            version_normativa AS versionNormativa, minimo_aplicado AS minimoAplicado,
            unidad_aplicada AS unidadAplicada, obligatoria, valor, observaciones, resultado
     FROM cached_measurements WHERE inspection_id = ? ORDER BY codigo_punto, habitacion_nombre`, inspectionId)

  return {
    id: row.id,
    revision: row.revision,
    viviendaId: row.viviendaId,
    tecnicoId: row.tecnicoId,
    fecha: row.fecha,
    versionNormativaId: row.versionNormativaId,
    versionNormativa: row.versionNormativa,
    estado: row.estado,
    creadaEnUtc: row.creadaEnUtc,
    mediciones: mediciones.map(mapMeasurement),
  }
}

export async function getCachedInspections(database: SQLiteDatabase): Promise<InspectionSnapshot[]> {
  const inspections = await database.getAllAsync<Pick<InspectionRow, 'id'>>(
    'SELECT id FROM cached_inspections ORDER BY fecha DESC, stored_at DESC')
  const hydrated = await Promise.all(inspections.map(inspection => getCachedInspection(database, inspection.id)))
  return hydrated.filter((inspection): inspection is InspectionSnapshot => inspection !== null)
}

export async function queueMeasurementUpdate(database: SQLiteDatabase, input: {
  operationId: string
  inspectionId: string
  measurementId: string
  valor: number | null
  observaciones: string | null
  createdAt: number
}): Promise<QueuedMeasurement> {
  const inspection = await getCachedInspection(database, input.inspectionId)
  if (!inspection) throw new Error('Descarga la inspección antes de editar sus mediciones.')
  if (!inspection.mediciones.some(measurement => measurement.id === input.measurementId)) {
    throw new Error('La medición no pertenece a la inspección descargada.')
  }

  const conflict = await database.getFirstAsync<{ count: number }>(
    `SELECT COUNT(*) AS count FROM sync_queue WHERE inspection_id = ? AND status = 'conflict'`, input.inspectionId)
  if ((conflict?.count ?? 0) > 0) {
    throw new Error('Resuelve primero el conflicto de sincronización de esta inspección.')
  }

  const pending = await database.getFirstAsync<{ count: number }>(
    `SELECT COUNT(*) AS count FROM sync_queue WHERE inspection_id = ? AND status = 'pending'`, input.inspectionId)
  const operation: QueuedMeasurement = {
    ...input,
    expectedRevision: inspection.revision + (pending?.count ?? 0),
    status: 'pending',
    conflict: null,
  }

  await database.withTransactionAsync(async () => {
    await database.runAsync(
      `INSERT INTO sync_queue(operation_id, inspection_id, measurement_id, expected_revision,
          valor, observaciones, created_at, status)
       VALUES (?, ?, ?, ?, ?, ?, ?, 'pending')`,
      operation.operationId, operation.inspectionId, operation.measurementId,
      operation.expectedRevision, operation.valor, operation.observaciones, operation.createdAt)
    await updateCachedMeasurement(database, operation)
    await updateCachedInspectionState(database, operation.inspectionId)
  })

  return operation
}

export async function getPendingSyncOperations(database: SQLiteDatabase): Promise<QueuedMeasurement[]> {
  return database.getAllAsync<QueuedMeasurement>(
    `SELECT operation_id AS operationId, inspection_id AS inspectionId,
            measurement_id AS measurementId, expected_revision AS expectedRevision,
            valor, observaciones, created_at AS createdAt, status, conflict
     FROM sync_queue WHERE status = 'pending' ORDER BY sequence`)
}

export async function getSyncOperationsByInspection(database: SQLiteDatabase,
  inspectionId: string): Promise<QueuedMeasurement[]> {
  return database.getAllAsync<QueuedMeasurement>(
    `SELECT operation_id AS operationId, inspection_id AS inspectionId,
            measurement_id AS measurementId, expected_revision AS expectedRevision,
            valor, observaciones, created_at AS createdAt, status, conflict
     FROM sync_queue WHERE inspection_id = ? AND status IN ('pending', 'conflict') ORDER BY sequence`,
    inspectionId)
}

export async function resetInspectionFromServer(database: SQLiteDatabase,
  inspection: InspectionSnapshot): Promise<void> {
  await database.withTransactionAsync(async () => {
    await database.runAsync('DELETE FROM sync_queue WHERE inspection_id = ?', inspection.id)
    await storeServerInspection(database, inspection)
  })
}

export async function markSyncConflict(database: SQLiteDatabase, operationId: string, conflict: string): Promise<void> {
  await database.runAsync('UPDATE sync_queue SET status = ? , conflict = ? WHERE operation_id = ?',
    'conflict', conflict, operationId)
}

export async function reconcileSynchronizedOperation(database: SQLiteDatabase, operationId: string,
  serverInspection: InspectionSnapshot): Promise<void> {
  await database.withTransactionAsync(async () => {
    await database.runAsync('UPDATE sync_queue SET status = ?, conflict = NULL WHERE operation_id = ?',
      'synced', operationId)
    await storeServerInspection(database, serverInspection)

    const pending = await database.getAllAsync<QueuedMeasurement>(
      `SELECT operation_id AS operationId, inspection_id AS inspectionId,
              measurement_id AS measurementId, expected_revision AS expectedRevision,
              valor, observaciones, created_at AS createdAt, status, conflict
       FROM sync_queue WHERE inspection_id = ? AND status = 'pending' ORDER BY sequence`, serverInspection.id)

    let expectedRevision = serverInspection.revision
    for (const operation of pending) {
      await database.runAsync('UPDATE sync_queue SET expected_revision = ? WHERE operation_id = ?',
        expectedRevision, operation.operationId)
      await updateCachedMeasurement(database, operation)
      expectedRevision += 1
    }

    await updateCachedInspectionState(database, serverInspection.id)
  })
}

async function storeServerInspection(database: SQLiteDatabase, inspection: InspectionSnapshot): Promise<void> {
  await database.runAsync(
    `INSERT INTO cached_inspections(id, revision, vivienda_id, tecnico_id, fecha,
          version_normativa_id, version_normativa, estado, creada_en_utc, stored_at)
       VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
       ON CONFLICT(id) DO UPDATE SET revision = excluded.revision, vivienda_id = excluded.vivienda_id,
          tecnico_id = excluded.tecnico_id, fecha = excluded.fecha,
          version_normativa_id = excluded.version_normativa_id, version_normativa = excluded.version_normativa,
          estado = excluded.estado, creada_en_utc = excluded.creada_en_utc, stored_at = excluded.stored_at`,
    inspection.id, inspection.revision, inspection.viviendaId, inspection.tecnicoId,
    inspection.fecha, inspection.versionNormativaId, inspection.versionNormativa,
    inspection.estado, inspection.creadaEnUtc, Date.now())
  await database.runAsync('DELETE FROM cached_measurements WHERE inspection_id = ?', inspection.id)
  for (const measurement of inspection.mediciones) {
    await database.runAsync(
      `INSERT INTO cached_measurements(id, inspection_id, habitacion_id, habitacion_nombre,
            punto_medicion_id, codigo_punto, nombre_punto, tipo_punto, version_normativa,
            minimo_aplicado, unidad_aplicada, obligatoria, valor, observaciones, resultado)
         VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`,
      measurement.id, inspection.id, measurement.habitacionId, measurement.habitacionNombre,
      measurement.puntoMedicionId, measurement.codigoPunto, measurement.nombrePunto,
      measurement.tipoPunto, measurement.versionNormativa, measurement.minimoAplicado,
      measurement.unidadAplicada, measurement.obligatoria ? 1 : 0, measurement.valor,
      measurement.observaciones, measurement.resultado)
  }
}

async function updateCachedInspectionState(database: SQLiteDatabase, inspectionId: string): Promise<void> {
  const measurements = await database.getAllAsync<Pick<MeasurementRow, 'valor' | 'minimoAplicado' | 'obligatoria'>>(
    'SELECT valor, minimo_aplicado AS minimoAplicado, obligatoria FROM cached_measurements WHERE inspection_id = ?',
    inspectionId)
  const anyValue = measurements.some(measurement => measurement.valor !== null)
  const incomplete = measurements.length === 0 || !anyValue
    || measurements.some(measurement => measurement.obligatoria === 1 && measurement.valor === null)
  const unfavorable = measurements.some(measurement => measurement.valor !== null
    && measurement.valor < measurement.minimoAplicado)
  const status = incomplete ? 'Incompleta' : unfavorable ? 'Desfavorable' : 'Favorable'
  await database.runAsync('UPDATE cached_inspections SET estado = ? WHERE id = ?', status, inspectionId)
}

async function updateCachedMeasurement(database: SQLiteDatabase, operation: QueuedMeasurement): Promise<void> {
  await database.runAsync(
    `UPDATE cached_measurements
     SET valor = ?, observaciones = ?, resultado = CASE
       WHEN ? IS NULL THEN CASE WHEN obligatoria = 1 THEN 'Incompleta' ELSE 'Pendiente' END
       WHEN ? >= minimo_aplicado THEN 'Favorable'
       ELSE 'Desfavorable'
     END
     WHERE id = ? AND inspection_id = ?`,
    operation.valor, operation.observaciones, operation.valor, operation.valor,
    operation.measurementId, operation.inspectionId)
}

function mapMeasurement(row: MeasurementRow): InspectionMeasurement {
  return { ...row, obligatoria: row.obligatoria === 1 }
}