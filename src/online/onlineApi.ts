// Online-only staging transport. Only public project key and in-memory user credentials.
export interface AuthSession { access: string; refresh: string; expiresAt: number }
export interface OnlineDragon {
  id: string; speciesId: string; nickname: string | null; mutation: string; xpSec: number; bond: number; revision: number; growthSec: number; feedWaitMs: number; petWaitMs: number; bondDaily: number;
}
export interface Wallet { revision: number; gold: number; available: number; dragons: OnlineDragon[] }
export type CareAction = 'feed' | 'pet';
export type CareResult = { status: 'cared' | 'cooldown' | 'conflict' | 'session_conflict' | 'invalid' | 'not_found' };
export type RenameResult = { status: 'renamed' | 'conflict' | 'session_conflict' | 'invalid' | 'not_found' };
export interface Lease { status: 'available' | 'active' | 'occupied' | 'conflict'; generation: number }
export type CollectResult = { status: 'collected' | 'empty' | 'conflict' | 'session_conflict' | 'wallet_full' };
export class ApiError extends Error {
  constructor(readonly kind: 'network' | 'auth' | 'protocol') { super(kind); }
}
function obj(v: unknown): Record<string, unknown> {
  if (!v || typeof v !== 'object' || Array.isArray(v)) throw new ApiError('protocol');
  return v as Record<string, unknown>;
}
function integer(v: unknown): number {
  if (typeof v !== 'number' || !Number.isSafeInteger(v) || v < 0) throw new ApiError('protocol');
  return v;
}
const SPECIES = new Set(['emberling','droplet','sprout','zephyr','steamdrake','magma','sparkwing','frostfin','mossback','blossom','solaris','leviathan','amberhorn','aurorawing','celestia','gaia']);
export function parseDragon(v: unknown): OnlineDragon {
  const r = obj(v);
  if (typeof r.id !== 'string' || !/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(r.id) ||
      typeof r.species_id !== 'string' || !SPECIES.has(r.species_id) ||
      (r.nickname !== null && (typeof r.nickname !== 'string' || [...r.nickname].length < 1 || [...r.nickname].length > 24)) ||
      typeof r.mutation !== 'string' || !['normal','crystal','golden','prismatic'].includes(r.mutation)) throw new ApiError('protocol');
  const bond = integer(r.bond);
  const growthSec = integer(r.growth_sec), xpSec = integer(r.xp_sec), bondDaily = integer(r.bond_daily);
  if (bond > 100 || growthSec === 0 || xpSec > growthSec || bondDaily > 10) throw new ApiError('protocol');
  return { id: r.id, speciesId: r.species_id, nickname: r.nickname, mutation: r.mutation, xpSec, growthSec, bondDaily, feedWaitMs: integer(r.feed_wait_ms), petWaitMs: integer(r.pet_wait_ms), bond, revision: integer(r.revision) };
}
export function parseWallet(v: unknown): Wallet | null {
  const r = obj(v);
  if (r.status === 'session_conflict') return null;
  if (r.status !== 'ready' || !Array.isArray(r.habitats) || !Array.isArray(r.dragons)) throw new ApiError('protocol');
  const dragons = r.dragons.map(parseDragon);
  if (new Set(dragons.map(d => d.id)).size !== dragons.length) throw new ApiError('protocol');
  return { dragons, revision: integer(r.revision), gold: integer(r.gold_micro), available: integer(r.habitats.reduce((sum: number, h: unknown) => sum + integer(obj(h).available), 0)) };
}
function parseLease(v: unknown): Lease {
  const r = obj(v);
  if (r.status !== 'available' && r.status !== 'active' && r.status !== 'occupied' && r.status !== 'conflict') throw new ApiError('protocol');
  return { status: r.status, generation: integer(r.generation) };
}
export function parseAuth(v: unknown, now: number): AuthSession {
  const r = obj(v);
  if (typeof r.access_token !== 'string' || !r.access_token || typeof r.refresh_token !== 'string' || !r.refresh_token) throw new ApiError('protocol');
  const expiresIn = integer(r.expires_in);
  if (!expiresIn || expiresIn > 86400) throw new ApiError('protocol');
  return { access: r.access_token, refresh: r.refresh_token, expiresAt: now + expiresIn * 1000 };
}
export interface OnlineApi {
  login(email: string, password: string): Promise<AuthSession>;
  refresh(session: AuthSession): Promise<AuthSession>;
  logout(session: AuthSession): Promise<void>;
  status(session: AuthSession): Promise<Lease>;
  claim(session: AuthSession, generation: number): Promise<Lease>;
  open(session: AuthSession, generation: number): Promise<Wallet | null>;
  collect(session: AuthSession, generation: number, revision: number, id: string): Promise<CollectResult>;
  care(session: AuthSession, generation: number, dragon: string, revision: number, id: string, action: CareAction): Promise<CareResult>;
  rename(session: AuthSession, generation: number, dragon: string, revision: number, id: string, name: string | null): Promise<RenameResult>;
}
export class RestOnlineApi implements OnlineApi {
  constructor(private readonly url: string, private readonly key: string, private readonly send: typeof fetch = fetch) {}
  static configured(url: unknown, key: unknown): RestOnlineApi | null {
    if (typeof url !== 'string' || !/^https:\/\/[a-z0-9]+\.supabase\.co\/?$/.test(url) || typeof key !== 'string' || !/^sb_publishable_[A-Za-z0-9_-]+$/.test(key)) return null;
    return new RestOnlineApi(url.replace(/\/$/, ''), key);
  }
  private async post(path: string, body: object, session?: AuthSession): Promise<unknown> {
    let response: Response;
    try {
      response = await this.send(this.url + path, {
        method: 'POST', body: JSON.stringify(body), cache: 'no-store', redirect: 'error',
        headers: { apikey: this.key, 'Content-Type': 'application/json', ...(session ? { Authorization: 'Bearer ' + session.access } : {}) },
        signal: AbortSignal.timeout(12000),
      });
    } catch { throw new ApiError('network'); }
    if (!response.ok) throw new ApiError(response.status === 401 || response.status === 403 || (path.startsWith('/auth/v1/token') && response.status === 400) ? 'auth' : 'network');
    if (response.status === 204 || path.startsWith('/auth/v1/logout')) return null;
    try { return await response.json() as unknown; } catch { throw new ApiError('protocol'); }
  }
  async login(email: string, password: string): Promise<AuthSession> {
    return parseAuth(await this.post('/auth/v1/token?grant_type=password', { email, password }), Date.now());
  }
  async refresh(session: AuthSession): Promise<AuthSession> {
    return parseAuth(await this.post('/auth/v1/token?grant_type=refresh_token', { refresh_token: session.refresh }), Date.now());
  }
  async logout(session: AuthSession): Promise<void> { await this.post('/auth/v1/logout?scope=local', {}, session); }
  async status(session: AuthSession): Promise<Lease> { return parseLease(await this.post('/rest/v1/rpc/dravio_play_status', {}, session)); }
  async claim(session: AuthSession, generation: number): Promise<Lease> {
    return parseLease(await this.post('/rest/v1/rpc/dravio_play_claim', { p_expected: generation }, session));
  }
  async open(session: AuthSession, generation: number): Promise<Wallet | null> {
    return parseWallet(await this.post('/rest/v1/rpc/dravio_world_open_v2', { p_generation: generation }, session));
  }
  async care(session: AuthSession, generation: number, dragon: string, revision: number, id: string, action: CareAction): Promise<CareResult> {
    const r = obj(await this.post('/rest/v1/rpc/dravio_dragon_care', { p_generation: generation, p_dragon: dragon, p_expected: revision, p_request: id, p_action: action }, session));
    if (r.status !== 'cared' && r.status !== 'cooldown' && r.status !== 'conflict' && r.status !== 'session_conflict' && r.status !== 'invalid' && r.status !== 'not_found') throw new ApiError('protocol');
    return { status: r.status };
  }
  async rename(session: AuthSession, generation: number, dragon: string, revision: number, id: string, name: string | null): Promise<RenameResult> {
    const r = obj(await this.post('/rest/v1/rpc/dravio_dragon_rename', { p_generation: generation, p_dragon: dragon, p_expected: revision, p_request: id, p_name: name }, session));
    if (r.status !== 'renamed' && r.status !== 'conflict' && r.status !== 'session_conflict' && r.status !== 'invalid' && r.status !== 'not_found') throw new ApiError('protocol');
    return { status: r.status };
  }
  async collect(session: AuthSession, generation: number, revision: number, id: string): Promise<CollectResult> {
    const r = obj(await this.post('/rest/v1/rpc/dravio_online_collect', { p_generation: generation, p_expected: revision, p_request: id }, session));
    if (r.status !== 'collected' && r.status !== 'empty' && r.status !== 'conflict' && r.status !== 'session_conflict' && r.status !== 'wallet_full') throw new ApiError('protocol');
    return { status: r.status };
  }
}
