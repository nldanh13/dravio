import type { CloudBackup, OnlineClient } from '../platform/onlineClient';
import { MAX_SAVE_BYTES, parseSaveText } from './saveFile';

export interface PendingCloudBackup {
  requestId: string;
  generation: number;
  revision: number;
  payload: string;
}
export type ResumeResult = 'saved' | 'review' | 'conflict' | 'session_conflict' | 'invalid';
type CloudApi = Pick<OnlineClient, 'cloudRead' | 'cloudWrite'>;

export function pendingDecision(pending: PendingCloudBackup, generation: number, remote: CloudBackup): 'send' | ResumeResult {
  if (pending.generation !== generation) return 'review';
  if (remote.status === 'session_conflict') return 'session_conflict';
  // A prior attempt may have committed even though the response was lost.
  if (remote.status === 'ready' && remote.revision === pending.revision + 1 && remote.payload === pending.payload) return 'saved';
  if (remote.revision !== pending.revision) return 'conflict';
  return 'send';
}
export async function resumePending(api: CloudApi, token: string, generation: number, pending: PendingCloudBackup): Promise<ResumeResult> {
  if (pending.generation !== generation) return 'review';
  if (!(await parseSaveText(pending.payload)).ok) return 'invalid';
  const decision = pendingDecision(pending, generation, await api.cloudRead(token, generation));
  if (decision !== 'send') return decision;
  const result = await api.cloudWrite(token, generation, pending.revision, pending.requestId, pending.payload);
  if (result.status === 'saved' && result.revision !== pending.revision + 1) throw new Error('unexpected cloud revision');
  return result.status;
}

const DB_NAME = 'dravio-cloud-outbox';
const STORE = 'pending';
function open(): Promise<IDBDatabase> {
  return new Promise((resolve, reject) => {
    const request = indexedDB.open(DB_NAME, 1);
    request.onupgradeneeded = () => { request.result.createObjectStore(STORE); };
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
    request.onblocked = () => reject(new Error('outbox blocked'));
  });
}
function decode(value: unknown): PendingCloudBackup | null {
  if (value === undefined) return null;
  if (!value || typeof value !== 'object') throw new Error('invalid outbox');
  const p = value as Partial<PendingCloudBackup>;
  if (typeof p.requestId !== 'string' || !/^[0-9a-f-]{36}$/i.test(p.requestId) ||
    typeof p.generation !== 'number' || !Number.isSafeInteger(p.generation) || p.generation < 1 ||
    typeof p.revision !== 'number' || !Number.isSafeInteger(p.revision) || p.revision < 0 || p.revision >= Number.MAX_SAFE_INTEGER ||
    typeof p.payload !== 'string' || new TextEncoder().encode(p.payload).length > MAX_SAVE_BYTES) throw new Error('invalid outbox');
  return { requestId: p.requestId, generation: p.generation, revision: p.revision, payload: p.payload };
}
async function transaction<T>(scope: string, mode: IDBTransactionMode, action: (store: IDBObjectStore, current: PendingCloudBackup | null) => T): Promise<T> {
  const db = await open();
  try {
    return await new Promise<T>((resolve, reject) => {
      const tx = db.transaction(STORE, mode, mode === 'readwrite' ? { durability: 'strict' } : {});
      const store = tx.objectStore(STORE);
      const request = store.get(scope);
      let result: T;
      let error: unknown;
      request.onsuccess = () => {
        try { result = action(store, decode(request.result)); }
        catch (e) { error = e; tx.abort(); }
      };
      tx.oncomplete = () => resolve(result);
      tx.onabort = () => reject(error ?? tx.error ?? new Error('outbox transaction aborted'));
      tx.onerror = () => reject(tx.error ?? new Error('outbox transaction failed'));
    });
  } finally { db.close(); }
}
export const cloudOutbox = {
  get(scope: string): Promise<PendingCloudBackup | null> {
    return transaction(scope, 'readonly', (_store, current) => current);
  },
  enqueue(scope: string, pending: PendingCloudBackup): Promise<void> {
    return transaction(scope, 'readwrite', (store, current) => {
      if (current) throw new Error('pending backup already exists');
      store.add(pending, scope);
    });
  },
  remove(scope: string, requestId: string): Promise<boolean> {
    return transaction(scope, 'readwrite', (store, current) => {
      if (current?.requestId !== requestId) return false;
      store.delete(scope);
      return true;
    });
  },
};
