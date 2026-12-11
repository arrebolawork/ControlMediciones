import * as Network from 'expo-network'
import type { SQLiteDatabase } from 'expo-sqlite'
import { getPendingSyncOperations, markSyncConflict, reconcileSynchronizedOperation } from '../storage/database'
import { syncMeasurement } from '../api/client'
import { processSyncQueue, type SyncSummary } from './syncEngine'

export async function synchronizePendingChanges(database: SQLiteDatabase): Promise<SyncSummary> {
  const network = await Network.getNetworkStateAsync()
  if (!network.isConnected || network.isInternetReachable === false) {
    return { applied: 0, repeated: 0, conflicts: 0, pausedForNetwork: true }
  }

  return processSyncQueue({
    getPendingSyncOperations: () => getPendingSyncOperations(database),
    markSyncConflict: (operationId, message) => markSyncConflict(database, operationId, message),
    reconcileSynchronizedOperation: (operationId, inspection) =>
      reconcileSynchronizedOperation(database, operationId, inspection),
  }, syncMeasurement)
}