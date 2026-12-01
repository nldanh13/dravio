// O03B staging-only REST adapter. Never persist credentials or access tokens.
export type PlayStatus = 'available' | 'occupied' | 'active' | 'conflict' | 'released' | 'not_owner';
export interface PlaySnapshot { status: PlayStatus; generation: number }
export interface PilotWallet { goldMicro: number; revision: number }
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
  async login(email: string, password: string): Promise<string> {
    const r = record(await this.post('/auth/v1/token?grant_type=password', { email, password }));
    if (typeof r.access_token !== 'string' || !r.access_token) throw new OnlineError('protocol');
    return r.access_token;
  }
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
  async wallet(token: string): Promise<PilotWallet | null> {
    return decodeWallet(await this.post('/rest/v1/rpc/dravio_idle_read', {}, token));
  }
}
