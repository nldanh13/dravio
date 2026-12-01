// O03B staging-only REST adapter. Never persist credentials or access tokens.
export type PlayStatus = 'available' | 'occupied' | 'active' | 'conflict' | 'released' | 'not_owner';
export interface PlaySnapshot { status: PlayStatus; generation: number }
export interface PilotWallet { goldMicro: number; revision: number }
export interface OnlineIdentity { token: string; userId: string }
export interface OnlineConfig { url: string; key: string }
export class OnlineError extends Error {
  constructor(public readonly code: 'auth' | 'network' | 'protocol') { super(code); }
}
export function onlineConfig(url: unknown, key: unknown): OnlineConfig | null {
  if (typeof url !== 'string' || typeof key !== 'string' || !/^sb_publishable_[A-Za-z0-9_-]+$/.test(key)) return null;
  if (!/^https:\/\/[a-z0-9]+\.supabase\.co\/?$/.test(url)) return null;
  return { url: url.replace(/\/$/, ''), key };
}
function record(value: unknown): Record<string, unknown> {
  if (typeof value !== 'object' || value === null || Array.isArray(value)) throw new OnlineError('protocol');
  return value as Record<string, unknown>;
}
function nonnegative(value: unknown): value is number {
  return typeof value === 'number' && Number.isSafeInteger(value) && value >= 0;
}
export function decodePlay(value: unknown): PlaySnapshot {
  const r = record(value);
  const s = r.status;
  if ((s !== 'available' && s !== 'occupied' && s !== 'active' && s !== 'conflict' && s !== 'released' && s !== 'not_owner') || !nonnegative(r.generation)) throw new OnlineError('protocol');
  return { status: s, generation: r.generation };
}
export function decodeWallet(value: unknown): PilotWallet | null {
  const r = record(value);
  if (r.status === 'not_enrolled') return null;
  if (r.status !== 'ready' || !nonnegative(r.gold_micro) || !nonnegative(r.revision)) throw new OnlineError('protocol');
  return { goldMicro: r.gold_micro, revision: r.revision };
}
export type CloudBackup = { status: 'empty'; revision: 0 } | { status: 'ready'; revision: number; payload: string } | { status: 'session_conflict' };
export type CloudWrite = { status: 'saved' | 'conflict'; revision: number } | { status: 'session_conflict' | 'invalid' };
export function decodeCloudBackup(value: unknown): CloudBackup {
  const r = record(value);
  if (r.status === 'session_conflict') return { status: 'session_conflict' };
  if (r.status === 'empty' && r.revision === 0) return { status: 'empty', revision: 0 };
  if (r.status === 'ready' && nonnegative(r.revision) && r.revision > 0 && typeof r.payload === 'string' && r.payload.length > 0 && r.payload.length <= 5 * 1024 * 1024) return { status: 'ready', revision: r.revision, payload: r.payload };
  throw new OnlineError('protocol');
}
export function decodeCloudWrite(value: unknown): CloudWrite {
  const r = record(value);
  if (r.status === 'session_conflict' || r.status === 'invalid') return { status: r.status };
  if ((r.status === 'saved' || r.status === 'conflict') && nonnegative(r.revision) && (r.status !== 'saved' || r.revision > 0)) return { status: r.status, revision: r.revision };
  throw new OnlineError('protocol');
}
export class OnlineClient {
  constructor(private readonly config: OnlineConfig, private readonly send: typeof fetch = fetch) {}
  private async post(path: string, body: object, token?: string): Promise<unknown> {
    let response: Response;
    try {
      response = await this.send(this.config.url + path, {
        method: 'POST', headers: { apikey: this.config.key, 'Content-Type': 'application/json', ...(token ? { Authorization: 'Bearer ' + token } : {}) },
        body: JSON.stringify(body), cache: 'no-store', redirect: 'error', signal: AbortSignal.timeout(12000),
      });
    } catch { throw new OnlineError('network'); }
    if (!response.ok) throw new OnlineError(response.status === 401 || response.status === 403 || path.startsWith('/auth/v1/token') && response.status === 400 ? 'auth' : 'network');
    if (response.status === 204 || path.startsWith('/auth/v1/logout')) return null;
    try { return await response.json() as unknown; } catch { throw new OnlineError('protocol'); }
  }
  async login(email: string, password: string): Promise<OnlineIdentity> {
    const r = record(await this.post('/auth/v1/token?grant_type=password', { email, password }));
    if (typeof r.access_token !== 'string' || !r.access_token) throw new OnlineError('protocol');
    const user = record(r.user);
    if (typeof user.id !== 'string' || !/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(user.id)) throw new OnlineError('protocol');
    return { token: r.access_token, userId: user.id.toLowerCase() };
  }
  accountScope(userId: string): string { return this.config.url + ':' + userId; }
  async logout(token: string): Promise<void> { await this.post('/auth/v1/logout?scope=local', {}, token); }
  async status(token: string): Promise<PlaySnapshot> {
    return decodePlay(await this.post('/rest/v1/rpc/dravio_play_status', {}, token));
  }
  async claim(token: string, generation: number): Promise<PlaySnapshot> {
    return decodePlay(await this.post('/rest/v1/rpc/dravio_play_claim', { p_expected: generation }, token));
  }
  async release(token: string, generation: number): Promise<PlaySnapshot> {
    return decodePlay(await this.post('/rest/v1/rpc/dravio_play_release', { p_expected: generation }, token));
  }
  async cloudRead(token: string, generation: number): Promise<CloudBackup> {
    return decodeCloudBackup(await this.post('/rest/v1/rpc/dravio_cloud_read', { p_generation: generation }, token));
  }
  async cloudWrite(token: string, generation: number, revision: number, requestId: string, payload: string): Promise<CloudWrite> {
    return decodeCloudWrite(await this.post('/rest/v1/rpc/dravio_cloud_write', { p_generation: generation, p_expected: revision, p_request: requestId, p_payload: payload }, token));
  }
  async wallet(token: string): Promise<PilotWallet | null> {
    return decodeWallet(await this.post('/rest/v1/rpc/dravio_idle_read', {}, token));
  }
}
