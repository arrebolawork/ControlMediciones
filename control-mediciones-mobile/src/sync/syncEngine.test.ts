import { describe, expect, it, jest } from '@jest/globals'
import type { InspectionSnapshot, QueuedMeasurement, SyncMeasurementResponse } from '../types'
import { processSyncQueue, type SyncQueueStore } from './syncEngine'

const inspection: InspectionSnapshot = {
  id: 'inspection-1',
  revision: 1,
  viviendaId: 'home-1',
  tecnicoId: 'technician-1',
  fecha: '2026-07-01',
  versionNormativaId: 'rules-1',
  versionNormativa: 'RITE-2026',
  estado: 'Incompleta',
  creadaEnUtc: '2026-07-01T10:00:00Z',
  mediciones: [],
}

describe('processSyncQueue', () => {
  it('sends operations in order, preserves idempotent outcomes, and blocks a conflicted inspection', async () => {
    const operations = [
      queuedOperation('operation-1', 'inspection-1'),
      queuedOperation('operation-2', 'inspection-1'),
      queuedOperation('operation-3', 'inspection-1'),
      queuedOperation('operation-4', 'inspection-1'),
      queuedOperation('operation-5', 'inspection-2'),
    ]
    const conflicts: string[] = []
    const reconciled: string[] = []
    const store: SyncQueueStore = {
      getPendingSyncOperations: async () => operations,
      markSyncConflict: async operationId => { conflicts.push(operationId) },
      reconcileSynchronizedOperation: async operationId => { reconciled.push(operationId) },
    }
    const send = jest.fn(async (operation: QueuedMeasurement): Promise<SyncMeasurementResponse> => {
      if (operation.operationId === 'operation-3') {
        return { resultado: 'Conflicto', inspectionId: operation.inspectionId, revisionActual: 7, inspeccion: null }
      }
      return {
        resultado: operation.operationId === 'operation-2' ? 'Repetida' : 'Aplicada',
        inspectionId: operation.inspectionId,
        revisionActual: 2,
        inspeccion: inspection,
      }
    })

    const result = await processSyncQueue(store, send)

    expect(send.mock.calls.map(([operation]) => operation.operationId)).toEqual([
      'operation-1', 'operation-2', 'operation-3', 'operation-5',
    ])
    expect(reconciled).toEqual(['operation-1', 'operation-2', 'operation-5'])
    expect(conflicts).toEqual(['operation-3'])
    expect(result).toEqual({ applied: 2, repeated: 1, conflicts: 1, pausedForNetwork: false })
  })

  it('stops sending operations when the network request fails', async () => {
    const operations = [queuedOperation('operation-1', 'inspection-1'), queuedOperation('operation-2', 'inspection-1')]
    const store: SyncQueueStore = {
      getPendingSyncOperations: async () => operations,
      markSyncConflict: async () => undefined,
      reconcileSynchronizedOperation: async () => undefined,
    }
    const send = jest.fn(async () => { throw new Error('offline') })

    const result = await processSyncQueue(store, send)

    expect(send).toHaveBeenCalledTimes(1)
    expect(result.pausedForNetwork).toBe(true)
    expect(result.applied).toBe(0)
  })

  it('reports server authorization errors instead of treating them as offline', async () => {
    const store: SyncQueueStore = {
      getPendingSyncOperations: async () => [queuedOperation('operation-1', 'inspection-1')],
      markSyncConflict: async () => undefined,
      reconcileSynchronizedOperation: async () => undefined,
    }
    const send = async () => { throw Object.assign(new Error('No autorizado.'), { status: 401 }) }

    const result = await processSyncQueue(store, send)

    expect(result.pausedForNetwork).toBe(false)
    expect(result.errorStatus).toBe(401)
    expect(result.error).toBe('No autorizado.')
  })
})

function queuedOperation(operationId: string, inspectionId: string): QueuedMeasurement {
  return {
    operationId,
    inspectionId,
    measurementId: `measurement-${operationId}`,
    expectedRevision: 0,
    valor: 12,
    observaciones: null,
    createdAt: 1,
    status: 'pending',
    conflict: null,
  }
}