import type { Genotype } from '../types/game';
import { isValidGenotype } from '../engine/genetics/alleles';
// Online-only staging transport. Only public project key and in-memory user credentials.
export interface AuthSession { access: string; refresh: string; expiresAt: number }
export type OriginHabitat = 'origin_meadow' | 'origin_warm_rocks' | 'origin_pondbank';
export type DiscoverableHabitat = Exclude<OriginHabitat, 'origin_meadow'>;
export type OriginAction = 'profile' | 'survey' | 'unlock';
export interface OriginState {
  emberProfile: boolean; thermalDiscovered: boolean; aquaticDiscovered: boolean;
  warmUnlocked: boolean; pondUnlocked: boolean;
  occupied: number; capacity: number; producing: number; budget: number;
}
export type OriginResult = { status: 'ok' | 'requirements' | 'invalid' | 'session_conflict' };
export type PlaceResult = { status: 'placed' | 'conflict' | 'invalid' | 'not_found' | 'locked' | 'unsuitable' | 'full' | 'budget' | 'session_conflict' };
export const LAND_BREED_SPECIES = ['emberling','sprout','magma','amberhorn'] as const;
export interface OnlineDragon {
  id: string; speciesId: string; nickname: string | null; mutation: string; xpSec: number; bond: number; revision: number; growthSec: number; feedWaitMs: number; petWaitMs: number; bondDaily: number; habitatId: OriginHabitat | null; producing: boolean; genotype: Genotype; parentIds: string[]; grandparentIds: string[]; lineageGeneration: number; breedWaitMs: number;
}
export type StarterEgg = { status: 'available' } | { status: 'incubating'; id: string; waitMs: number } | { status: 'hatched'; id: string };
export type EggHabitat = 'origin_meadow' | 'origin_pondbank' | null;
export type EggResult = { status: 'bought' | 'hatched' | 'used' | 'invalid' | 'conflict' | 'insufficient' | 'early' | 'locked' | 'full' | 'not_found' | 'session_conflict' };
export interface BreedEgg { id: string; speciesId: string; waitMs: number }
export type BreedResult = { status: 'started' | 'hatched' | 'invalid' | 'conflict' | 'busy' | 'not_found' | 'unsupported' | 'not_adult' | 'cooldown' | 'related' | 'insufficient' | 'early' | 'used' | 'unsuitable' | 'locked' | 'full' | 'session_conflict' };
export interface Wallet { revision: number; gold: number; available: number; dragons: OnlineDragon[]; origin: OriginState; starterEgg: StarterEgg; breedEgg: BreedEgg | null }
export type CareAction = 'feed' | 'pet';
export type CareResult = { status: 'cared' | 'cooldown' | 'conflict' | 'session_conflict' | 'invalid' | 'not_found' };
export type RenameResult = { status: 'renamed' | 'conflict' | 'session_conflict' | 'invalid' | 'not_found' };
export interface Lease { status: 'available' | 'active' | 'occupied' | 'conflict'; generation: number }
export type CollectResult = { status: 'collected' | 'empty' | 'conflict' | 'session_conflict' | 'wallet_full' };
export class ApiError extends Error {
  constructor(readonly kind: 'network' | 'auth' | 'protocol' | 'rate', readonly retryAfterMs = 10000) { super(kind); }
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
function bool(v: unknown): boolean {
  if (typeof v !== 'boolean') throw new ApiError('protocol');
  return v;
}
function habitat(v: unknown): OriginHabitat | null {
  if (v === null || v === 'origin_meadow' || v === 'origin_warm_rocks' || v === 'origin_pondbank') return v;
  throw new ApiError('protocol');
}
export function parseOrigin(v: unknown): OriginState {
  const r = obj(v);
  const origin = { emberProfile: bool(r.ember_profile), thermalDiscovered: bool(r.thermal_discovered), aquaticDiscovered: bool(r.aquatic_discovered),
    warmUnlocked: bool(r.warm_unlocked), pondUnlocked: bool(r.pond_unlocked), occupied: integer(r.occupied), capacity: integer(r.capacity), producing: integer(r.producing), budget: integer(r.budget) };
  if (origin.capacity !== 5 || origin.budget !== 5 || origin.occupied > origin.capacity || origin.producing > origin.budget || origin.producing > origin.occupied ||
      (origin.warmUnlocked && !origin.thermalDiscovered) || (origin.pondUnlocked && !origin.aquaticDiscovered)) throw new ApiError('protocol');
  return origin;
}
function ids(v: unknown, max: number): string[] {
  if (!Array.isArray(v) || v.length > max || !v.every(x => typeof x === 'string' && /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(x)) || new Set(v).size !== v.length) throw new ApiError('protocol');
  return v as string[];
}
export function parseDragon(v: unknown): OnlineDragon {
  const r = obj(v);
  if (typeof r.id !== 'string' || !/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(r.id) ||
      typeof r.species_id !== 'string' || !SPECIES.has(r.species_id) ||
      (r.nickname !== null && (typeof r.nickname !== 'string' || [...r.nickname].length < 1 || [...r.nickname].length > 24)) ||
      typeof r.mutation !== 'string' || !['normal','crystal','golden','prismatic'].includes(r.mutation)) throw new ApiError('protocol');
  const bond = integer(r.bond);
  const growthSec = integer(r.growth_sec), xpSec = integer(r.xp_sec), bondDaily = integer(r.bond_daily);
  if (bond > 100 || growthSec === 0 || xpSec > growthSec || bondDaily > 10) throw new ApiError('protocol');
  const habitatId = habitat(r.habitat_id), producing = bool(r.producing);
  if (producing && habitatId === null) throw new ApiError('protocol');
  const parentIds = ids(r.parent_ids, 2), grandparentIds = ids(r.grandparent_ids, 4), lineageGeneration = integer(r.lineage_generation);
  if (!isValidGenotype(r.genotype, ['pigment','pattern','eye']) || lineageGeneration < 1 || (parentIds.length !== 0 && parentIds.length !== 2)) throw new ApiError('protocol');
  return { genotype: r.genotype, parentIds, grandparentIds, lineageGeneration, breedWaitMs: integer(r.breed_wait_ms), habitatId, producing, id: r.id, speciesId: r.species_id, nickname: r.nickname, mutation: r.mutation, xpSec, growthSec, bondDaily, feedWaitMs: integer(r.feed_wait_ms), petWaitMs: integer(r.pet_wait_ms), bond, revision: integer(r.revision) };
}
export function parseStarterEgg(v: unknown): StarterEgg {
  const r = obj(v);
  if (r.status === 'available') return { status: 'available' };
  if (typeof r.id !== 'string' || !/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(r.id)) throw new ApiError('protocol');
  if (r.status === 'hatched') return { status: 'hatched', id: r.id };
  if (r.status === 'incubating') return { status: 'incubating', id: r.id, waitMs: integer(r.wait_ms) };
  throw new ApiError('protocol');
}
function eggResult(v: unknown): EggResult {
  const s = obj(v).status;
  if (s !== 'bought' && s !== 'hatched' && s !== 'used' && s !== 'invalid' && s !== 'conflict' && s !== 'insufficient' && s !== 'early' && s !== 'locked' && s !== 'full' && s !== 'not_found' && s !== 'session_conflict') throw new ApiError('protocol');
  return { status: s };
}
export function parseBreedEgg(v: unknown): BreedEgg | null {
  if (v === null) return null;
  const r = obj(v);
  if (typeof r.id !== 'string' || !/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(r.id) || typeof r.species_id !== 'string' || !LAND_BREED_SPECIES.some(s => s === r.species_id)) throw new ApiError('protocol');
  return { id: r.id, speciesId: r.species_id, waitMs: integer(r.wait_ms) };
}
function breedResult(v: unknown): BreedResult {
  const s = obj(v).status;
  if (s !== 'started' && s !== 'hatched' && s !== 'invalid' && s !== 'conflict' && s !== 'busy' && s !== 'not_found' && s !== 'unsupported' && s !== 'not_adult' && s !== 'cooldown' && s !== 'related' && s !== 'insufficient' && s !== 'early' && s !== 'used' && s !== 'unsuitable' && s !== 'locked' && s !== 'full' && s !== 'session_conflict') throw new ApiError('protocol');
  return { status: s };
}
export function parseWallet(v: unknown): Wallet | null {
  const r = obj(v);
  if (r.status === 'session_conflict') return null;
  if (r.status !== 'ready' || !Array.isArray(r.habitats) || !Array.isArray(r.dragons)) throw new ApiError('protocol');
  const dragons = r.dragons.map(parseDragon);
  if (new Set(dragons.map(d => d.id)).size !== dragons.length) throw new ApiError('protocol');
  const origin = parseOrigin(r.origin);
  if (origin.occupied !== dragons.filter(d => d.habitatId !== null).length || origin.producing !== dragons.filter(d => d.producing).length) throw new ApiError('protocol');
  const starterEgg = parseStarterEgg(r.starter_egg);
  if (starterEgg.status === 'hatched' && !dragons.some(d => d.id === starterEgg.id && d.speciesId === 'sprout')) throw new ApiError('protocol');
  return { breedEgg: parseBreedEgg(r.breed_egg), starterEgg, origin, dragons, revision: integer(r.revision), gold: integer(r.gold_micro), available: integer(r.habitats.reduce((sum: number, h: unknown) => sum + integer(obj(h).available), 0)) };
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
  logout(session: AuthSession, scope?: 'local' | 'global'): Promise<void>;
  status(session: AuthSession): Promise<Lease>;
  claim(session: AuthSession, generation: number): Promise<Lease>;
  open(session: AuthSession, generation: number): Promise<Wallet | null>;
  collect(session: AuthSession, generation: number, revision: number, id: string): Promise<CollectResult>;
  originAction(session: AuthSession, generation: number, action: OriginAction, habitat: DiscoverableHabitat): Promise<OriginResult>;
  place(session: AuthSession, generation: number, dragon: string, revision: number, id: string, habitat: OriginHabitat | null, producing: boolean): Promise<PlaceResult>;
  buyEgg(session: AuthSession, generation: number, revision: number, id: string): Promise<EggResult>;
  claimEgg(session: AuthSession, generation: number, egg: string, id: string, habitat: EggHabitat): Promise<EggResult>;
  startBreed(session: AuthSession, generation: number, a: string, b: string, revision: number, id: string): Promise<BreedResult>;
  claimBreed(session: AuthSession, generation: number, egg: string, id: string, habitat: OriginHabitat | null): Promise<BreedResult>;
  care(session: AuthSession, generation: number, dragon: string, revision: number, id: string, action: CareAction): Promise<CareResult>;
  rename(session: AuthSession, generation: number, dragon: string, revision: number, id: string, name: string | null): Promise<RenameResult>;
}
export type EmailPurpose = 'signup' | 'recovery';
export interface AccountApi {
  requestSignup(email: string, password: string): Promise<void>;
  requestRecovery(email: string): Promise<void>;
  verifyEmail(email: string, token: string, purpose: EmailPurpose): Promise<AuthSession>;
  updatePassword(session: AuthSession, password: string): Promise<void>;
  logout(session: AuthSession, scope?: 'local' | 'global'): Promise<void>;
}
export class RestOnlineApi implements OnlineApi, AccountApi {
  constructor(private readonly url: string, private readonly key: string, private readonly send: typeof fetch = (...args) => globalThis.fetch(...args)) {}
  static configured(url: unknown, key: unknown, localTest = false): RestOnlineApi | null {
    // The explicit local-e2e build can only target the disposable loopback API.
    if (typeof url !== 'string' || (localTest ? url !== 'http://127.0.0.1:54321' : !/^https:\/\/[a-z0-9]+\.supabase\.co\/?$/.test(url)) || typeof key !== 'string' || !/^sb_publishable_[A-Za-z0-9_-]+$/.test(key)) return null;
    return new RestOnlineApi(url.replace(/\/$/, ''), key);
  }
  private async post(path: string, body: object, session?: AuthSession, method: 'POST' | 'PUT' = 'POST'): Promise<unknown> {
    let response: Response;
    try {
      response = await this.send(this.url + path, {
        method, body: JSON.stringify(body), cache: 'no-store', redirect: 'error',
        headers: { apikey: this.key, 'Content-Type': 'application/json', ...(session ? { Authorization: 'Bearer ' + session.access } : {}) },
        signal: AbortSignal.timeout(12000),
      });
    } catch { throw new ApiError('network'); }
    if (response.status === 429) {
      const header = response.headers.get('Retry-After');
      const seconds = header && /^\d+$/.test(header) ? Number(header) : 10;
      throw new ApiError('rate', Math.max(10000, Math.min(300000, seconds * 1000)));
    }
    if (!response.ok) throw new ApiError(response.status === 401 || response.status === 403 || (path.startsWith('/auth/v1/') && (response.status === 400 || response.status === 422)) ? 'auth' : 'network');
    if (response.status === 204 || path.startsWith('/auth/v1/logout')) return null;
    try { return await response.json() as unknown; } catch { throw new ApiError('protocol'); }
  }
  async login(email: string, password: string): Promise<AuthSession> {
    return parseAuth(await this.post('/auth/v1/token?grant_type=password', { email, password }), Date.now());
  }
  async refresh(session: AuthSession): Promise<AuthSession> {
    return parseAuth(await this.post('/auth/v1/token?grant_type=refresh_token', { refresh_token: session.refresh }), Date.now());
  }
  async logout(session: AuthSession, scope: 'local' | 'global' = 'local'): Promise<void> { await this.post('/auth/v1/logout?scope=' + scope, {}, session); }
  async requestSignup(email: string, password: string): Promise<void> {
    const r = obj(await this.post('/auth/v1/signup', {email,password}));
    // If confirmations were disabled, do not start a play session from the response.
    if (typeof r.access_token === 'string') {
      await this.logout(parseAuth(r, Date.now()), 'local');
      throw new ApiError('protocol');
    }
  }
  async requestRecovery(email: string): Promise<void> {
    await this.post('/auth/v1/recover', {email});
  }
  async verifyEmail(email: string, token: string, purpose: EmailPurpose): Promise<AuthSession> {
    return parseAuth(await this.post('/auth/v1/verify', {email, token, type: purpose === 'signup' ? 'email' : 'recovery'}), Date.now());
  }
  async updatePassword(session: AuthSession, password: string): Promise<void> {
    await this.post('/auth/v1/user', {password}, session, 'PUT');
  }
  async status(session: AuthSession): Promise<Lease> { return parseLease(await this.post('/rest/v1/rpc/dravio_play_status', {}, session)); }
  async claim(session: AuthSession, generation: number): Promise<Lease> {
    return parseLease(await this.post('/rest/v1/rpc/dravio_play_claim', { p_expected: generation }, session));
  }
  async open(session: AuthSession, generation: number): Promise<Wallet | null> {
    return parseWallet(await this.post('/rest/v1/rpc/dravio_world_open_v5', { p_generation: generation }, session));
  }
  async originAction(session: AuthSession, generation: number, action: OriginAction, habitat: DiscoverableHabitat): Promise<OriginResult> {
    const r = obj(await this.post('/rest/v1/rpc/dravio_origin_action', { p_generation: generation, p_action: action, p_habitat: habitat }, session));
    if (r.status !== 'ok' && r.status !== 'requirements' && r.status !== 'invalid' && r.status !== 'session_conflict') throw new ApiError('protocol');
    return { status: r.status };
  }
  async place(session: AuthSession, generation: number, dragon: string, revision: number, id: string, habitat: OriginHabitat | null, producing: boolean): Promise<PlaceResult> {
    const r = obj(await this.post('/rest/v1/rpc/dravio_dragon_place', { p_generation: generation, p_dragon: dragon, p_expected: revision, p_request: id, p_habitat: habitat, p_producing: producing }, session));
    const s = r.status;
    if (s !== 'placed' && s !== 'conflict' && s !== 'invalid' && s !== 'not_found' && s !== 'locked' && s !== 'unsuitable' && s !== 'full' && s !== 'budget' && s !== 'session_conflict') throw new ApiError('protocol');
    return { status: s };
  }
  async buyEgg(session: AuthSession, generation: number, revision: number, id: string): Promise<EggResult> {
    return eggResult(await this.post('/rest/v1/rpc/dravio_starter_egg_buy', { p_generation: generation, p_expected: revision, p_request: id }, session));
  }
  async claimEgg(session: AuthSession, generation: number, egg: string, id: string, habitat: EggHabitat): Promise<EggResult> {
    return eggResult(await this.post('/rest/v1/rpc/dravio_starter_egg_claim', { p_generation: generation, p_egg: egg, p_request: id, p_habitat: habitat }, session));
  }
  async startBreed(session: AuthSession, generation: number, a: string, b: string, revision: number, id: string): Promise<BreedResult> {
    return breedResult(await this.post('/rest/v1/rpc/dravio_breed_start', { p_generation: generation, p_a: a, p_b: b, p_expected: revision, p_request: id }, session));
  }
  async claimBreed(session: AuthSession, generation: number, egg: string, id: string, habitat: OriginHabitat | null): Promise<BreedResult> {
    return breedResult(await this.post('/rest/v1/rpc/dravio_breed_claim', { p_generation: generation, p_egg: egg, p_request: id, p_habitat: habitat }, session));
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
