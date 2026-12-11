import type { QueuedMeasurement, SyncMeasurementResponse } from '../types'

export interface SyncQueueStore {
  getPendingSyncOperations(): Promise<QueuedMeasurement[]>
  markSyncConflict(operationId: string, conflict: string): Promise<void>
  reconcileSynchronizedOperation(operationId: string, inspection: NonNullable<SyncMeasurementResponse['inspeccion']>): Promise<void>
}

export interface SyncSummary {
  applied: number
  repeated: number
  conflicts: number
  pausedForNetwork: boolean
  error?: string
  errorStatus?: number
}

export type SyncSender = (operation: QueuedMeasurement) => Promise<SyncMeasurementResponse>

export async function processSyncQueue(store: SyncQueueStore, send: SyncSender): Promise<SyncSummary> {
  const pending = await store.getPendingSyncOperations()
  const blockedInspections = new Set<string>()
  const summary: SyncSummary = { applied: 0, repeated: 0, conflicts: 0, pausedForNetwork: false }

  for (const operation of pending) {
    if (blockedInspections.has(operation.inspectionId)) continue

    let response: SyncMeasurementResponse
    try {
      response = await send(operation)
    } catch (error) {
      const status = getHttpStatus(error)
      if (status !== null) {
        summary.error = error instanceof Error ? error.message : 'El servidor rechazó la operación.'
        summary.errorStatus = status
      } else {
        summary.pausedForNetwork = true
      }
      break
    }

    if (response.resultado === 'Aplicada' || response.resultado === 'Repetida') {
      if (!response.inspeccion) {
        summary.conflicts += 1
        blockedInspections.add(operation.inspectionId)
        await store.markSyncConflict(operation.operationId, 'El servidor no devolvió el estado actualizado de la inspección.')
        continue
      }

      await store.reconcileSynchronizedOperation(operation.operationId, response.inspeccion)
      if (response.resultado === 'Aplicada') summary.applied += 1
      else summary.repeated += 1
      continue
    }

    const message = response.resultado === 'Conflicto'
      ? `Revisión local ${operation.expectedRevision}; revisión del servidor ${response.revisionActual}.`
      : 'La inspección o medición ya no existe en el servidor.'
    await store.markSyncConflict(operation.operationId, message)
    blockedInspections.add(operation.inspectionId)
    summary.conflicts += 1
  }

  return summary
}

function getHttpStatus(error: unknown): number | null {
  if (typeof error !== 'object' || error === null || !('status' in error)) return null
  return typeof error.status === 'number' && error.status > 0 ? error.status : null
}