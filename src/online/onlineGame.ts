import { ApiError, LAND_BREED_SPECIES } from './onlineApi';
import type { AuthSession, Lease, OnlineApi, Wallet, CareAction, OriginAction, OriginHabitat, DiscoverableHabitat, EggHabitat } from './onlineApi';

export type OnlinePhase = 'login' | 'checking' | 'occupied' | 'ready' | 'reconnecting' | 'sessionEnded' | 'unavailable';
export interface OnlineView { phase: OnlinePhase; wallet: Wallet | null; busy: boolean; error: boolean; actionError: boolean; receivedAt: number; rateUntil: number; logoutUnconfirmed: boolean }
type Pending = { generation: number; revision: number; id: string } & ({ kind: 'collect' } | { kind: 'buyEgg' } | { kind: 'breed'; a: string; b: string } | { kind: 'rename'; dragon: string; name: string | null } | { kind: 'care'; dragon: string; action: CareAction } | { kind: 'place'; dragon: string; habitat: OriginHabitat | null; producing: boolean }) | { kind: 'origin'; generation: number; action: OriginAction; habitat: DiscoverableHabitat } | { kind: 'claimEgg'; generation: number; egg: string; id: string; habitat: EggHabitat } | { kind: 'claimBreed'; generation: number; egg: string; id: string; habitat: OriginHabitat | null };

// No GameState mutation, local save, optimistic gold, or automatic reclaim.
// All actions are serialized; an uncertain collect is reconciled against the server.
export class OnlineGame {
  private view: OnlineView = { phase: 'login', wallet: null, busy: false, error: false, actionError: false, receivedAt: 0, rateUntil: 0, logoutUnconfirmed: false };
  private listeners = new Set<() => void>();
  private session: AuthSession | null = null;
  private lease: Lease | null = null;
  private pending: Pending | null = null;
  private locked = false;
  private retryAt = 0;
  private delay = 2000;
  private nextPoll = 0;
  private networkDown = false;
  private startup = false;
  private startupExpected: number | null = null;
  private leaseLost = false;
  constructor(private readonly api: OnlineApi, private readonly now = Date.now, private readonly id: () => string = () => crypto.randomUUID()) {}
  subscribe = (f: () => void) => { this.listeners.add(f); return () => { this.listeners.delete(f); }; };
  snapshot = () => this.view;
  private set(patch: Partial<OnlineView>) {
    this.view = { ...this.view, ...patch };
    this.listeners.forEach(f => f());
  }
  private async run(task: () => Promise<void>) {
    if (this.locked) return;
    this.locked = true; this.set({ busy: true, error: false, actionError: false, rateUntil: this.now() >= this.view.rateUntil ? 0 : this.view.rateUntil });
    try {
      await task();
      this.delay = 2000; this.retryAt = 0; this.nextPoll = this.now() + 30000;
    } catch (e) {
      if (e instanceof ApiError && e.kind === 'rate') {
        const rateUntil = this.now() + e.retryAfterMs;
        this.retryAt = rateUntil;
        this.set({ phase: this.session ? 'reconnecting' : 'login', rateUntil });
      } else if (e instanceof ApiError && e.kind === 'auth') {
        this.session = null; this.lease = null; this.pending = null;
        this.startup = false; this.startupExpected = null; this.leaseLost = false;
        this.set({ phase: 'login', wallet: null, error: true });
      } else if (this.session) {
        this.retryAt = this.now() + this.delay;
        this.delay = Math.min(30000, this.delay * 2);
        this.set({ phase: 'reconnecting', error: true });
      } else this.set({ phase: 'login', wallet: null, error: true });
    } finally { this.locked = false; this.set({ busy: false }); }
  }
  private requireNetwork() {
    if (this.networkDown) throw new ApiError('network');
  }
  private async auth(): Promise<AuthSession> {
    this.requireNetwork();
    if (!this.session) throw new ApiError('auth');
    if (this.session.expiresAt <= this.now() + 60000) this.session = await this.api.refresh(this.session);
    this.requireNetwork();
    return this.session;
  }
  private ended() {
    this.startup = false; this.startupExpected = null; this.leaseLost = true;
    this.pending = null;
    this.set({ phase: 'sessionEnded', wallet: null });
  }
  private async load(s: AuthSession, generation: number) {
    this.requireNetwork();
    let wallet = await this.api.open(s, generation);
    if (!wallet) { this.ended(); return; }
    const p = this.pending;
    if (p) {
      if (p.generation !== generation) { this.ended(); return; }
      // Same revision: previous attempt did not change the wallet. Replay the same id.
      // Advanced revision: trust server state, never repeat a possibly committed action.
      const retry = p.kind === 'origin' ? true
        : p.kind === 'breed' ? wallet.breedEgg === null && wallet.revision === p.revision
        : p.kind === 'claimBreed' ? wallet.breedEgg?.id === p.egg
        : p.kind === 'buyEgg' ? wallet.starterEgg.status === 'available' && wallet.revision === p.revision
        : p.kind === 'claimEgg' ? wallet.starterEgg.status === 'incubating' && wallet.starterEgg.id === p.egg
        : (p.kind === 'collect' ? wallet.revision : wallet.dragons.find(d => d.id === p.dragon)?.revision) === p.revision;
      if (retry) {
        this.requireNetwork();
        const result = p.kind === 'origin' ? await this.api.originAction(s, p.generation, p.action, p.habitat)
          : p.kind === 'breed' ? await this.api.startBreed(s, p.generation, p.a, p.b, p.revision, p.id)
          : p.kind === 'claimBreed' ? await this.api.claimBreed(s, p.generation, p.egg, p.id, p.habitat)
          : p.kind === 'buyEgg' ? await this.api.buyEgg(s, p.generation, p.revision, p.id)
          : p.kind === 'claimEgg' ? await this.api.claimEgg(s, p.generation, p.egg, p.id, p.habitat)
          : p.kind === 'collect' ? await this.api.collect(s, p.generation, p.revision, p.id)
          : p.kind === 'rename' ? await this.api.rename(s, p.generation, p.dragon, p.revision, p.id, p.name)
          : p.kind === 'place' ? await this.api.place(s, p.generation, p.dragon, p.revision, p.id, p.habitat, p.producing)
          : await this.api.care(s, p.generation, p.dragon, p.revision, p.id, p.action);
        if (result.status === 'session_conflict') { this.ended(); return; }
        if (!['ok','placed','renamed','cared','collected','empty','bought','hatched','started'].includes(result.status)) this.set({ actionError: true });
        // The acknowledged operation is no longer uncertain, even if refresh fails.
        this.pending = null;
        this.requireNetwork();
        wallet = await this.api.open(s, generation);
        if (!wallet) { this.ended(); return; }
      }
      this.pending = null;
    }
    this.set({ phase: this.networkDown ? 'reconnecting' : 'ready', wallet, receivedAt: this.now() });
  }
  /** Complete only the initial, availability-based claim. Never reclaim a lost lease. */
  private async finishStartup(s: AuthSession, next: Lease) {
    this.lease = next;
    if (next.status === 'available' && (this.startupExpected === null || this.startupExpected === next.generation)) {
      this.startupExpected = next.generation;
      this.requireNetwork();
      this.lease = await this.api.claim(s, next.generation);
    }
    this.startup = false; this.startupExpected = null;
    if (this.lease.status === 'active') await this.load(s, this.lease.generation);
    else this.set({ phase: 'occupied', wallet: null });
  }
  async login(email: string, password: string) {
    if (this.view.phase !== 'login' || this.networkDown || this.now() < this.view.rateUntil) return;
    await this.run(async () => {
      this.set({ phase: 'checking', wallet: null, logoutUnconfirmed: false });
      this.session = await this.api.login(email, password);
      this.startup = true; this.startupExpected = null; this.leaseLost = false;
      const s = await this.auth();
      await this.finishStartup(s, await this.api.status(s));
    });
  }
  async takeover() {
    if ((this.view.phase !== 'occupied' && this.view.phase !== 'sessionEnded') || !this.lease || this.networkDown || this.now() < this.view.rateUntil) return;
    await this.run(async () => {
      const expected = this.lease?.generation;
      if (expected === undefined) return;
      const s = await this.auth();
      this.pending = null;
      const next = await this.api.claim(s, expected);
      this.lease = next;
      if (next.status === 'active') {
        this.leaseLost = false;
        await this.load(s, next.generation);
      } else {
        this.set({ phase: this.leaseLost ? 'sessionEnded' : 'occupied', wallet: null, actionError: true });
      }
    });
  }
  async check(force = false) {
    this.networkDown = false;
    if (!this.session || this.locked || this.now() < this.view.rateUntil || (!force && (this.now() < this.retryAt || (this.view.phase !== 'reconnecting' && this.now() < this.nextPoll)))) return;
    await this.run(async () => {
      const s = await this.auth();
      const old = this.lease;
      const next = await this.api.status(s);
      this.lease = next;
      if (this.startup) { await this.finishStartup(s, next); return; }
      if (this.leaseLost || (old?.status === 'active' && (next.status !== 'active' || old.generation !== next.generation))) {
        this.ended();
        return;
      }
      if (next.status !== 'active') {
        this.pending = null;
        this.set({ phase: 'occupied', wallet: null });
        return;
      }
      await this.load(s, next.generation);
    });
  }
  disconnected() {
    this.networkDown = true;
    if (this.session && this.view.phase === 'ready') this.set({ phase: 'reconnecting' });
  }
  async collect() {
    if (this.view.phase !== 'ready' || !this.view.wallet || this.lease?.status !== 'active' || this.locked) return;
    const p = { kind: 'collect' as const, generation: this.lease.generation, revision: this.view.wallet.revision, id: this.id() };
    await this.run(async () => {
      this.pending = p;
      const s = await this.auth();
      const r = await this.api.collect(s, p.generation, p.revision, p.id);
      if (r.status === 'session_conflict') { this.ended(); return; }
      if (r.status !== 'collected' && r.status !== 'empty') this.set({ actionError: true });
      this.pending = null;
      await this.load(s, p.generation);
    });
  }
  async rename(dragon: string, name: string | null) {
    if (this.view.phase !== 'ready' || !this.view.wallet || this.lease?.status !== 'active' || this.locked) return;
    const d = this.view.wallet.dragons.find(item => item.id === dragon);
    if (!d) return;
    const p = { kind: 'rename' as const, generation: this.lease.generation, revision: d.revision, id: this.id(), dragon, name };
    await this.run(async () => {
      this.pending = p;
      const s = await this.auth();
      const r = await this.api.rename(s, p.generation, p.dragon, p.revision, p.id, p.name);
      if (r.status === 'session_conflict') { this.ended(); return; }
      if (r.status !== 'renamed') this.set({ actionError: true });
      this.pending = null;
      await this.load(s, p.generation);
    });
  }
  async care(dragon: string, action: CareAction): Promise<boolean> {
    if (this.view.phase !== 'ready' || !this.view.wallet || this.lease?.status !== 'active' || this.locked) return false;
    const d = this.view.wallet.dragons.find(item => item.id === dragon);
    if (!d || !LAND_BREED_SPECIES.some(s => s === d.speciesId) || d.habitatId === null) return false;
    const p = { kind: 'care' as const, generation: this.lease.generation, revision: d.revision, id: this.id(), dragon, action };
    let confirmed = false;
    await this.run(async () => {
      this.pending = p;
      const s = await this.auth();
      const r = await this.api.care(s, p.generation, p.dragon, p.revision, p.id, p.action);
      if (r.status === 'session_conflict') { this.ended(); return; }
      if (r.status !== 'cared') this.set({ actionError: true });
      this.pending = null;
      await this.load(s, p.generation);
      confirmed = r.status === 'cared' && this.snapshot().phase === 'ready';
    });
    return confirmed;
  }
  async originAction(action: OriginAction, habitat: DiscoverableHabitat) {
    if (this.view.phase !== 'ready' || this.lease?.status !== 'active' || this.locked) return;
    const p = { kind: 'origin' as const, generation: this.lease.generation, action, habitat };
    await this.run(async () => {
      this.pending = p;
      const s = await this.auth();
      const r = await this.api.originAction(s, p.generation, p.action, p.habitat);
      if (r.status === 'session_conflict') { this.ended(); return; }
      if (r.status !== 'ok') this.set({ actionError: true });
      this.pending = null;
      await this.load(s, p.generation);
    });
  }
  async place(dragon: string, habitat: OriginHabitat | null, producing: boolean) {
    if (this.view.phase !== 'ready' || !this.view.wallet || this.lease?.status !== 'active' || this.locked) return;
    const d = this.view.wallet.dragons.find(item => item.id === dragon);
    if (!d || !LAND_BREED_SPECIES.some(s => s === d.speciesId) || (habitat === null && producing)) return;
    const p = { kind: 'place' as const, generation: this.lease.generation, revision: d.revision, id: this.id(), dragon, habitat, producing };
    await this.run(async () => {
      this.pending = p;
      const s = await this.auth();
      const r = await this.api.place(s, p.generation, p.dragon, p.revision, p.id, p.habitat, p.producing);
      if (r.status === 'session_conflict') { this.ended(); return; }
      if (r.status !== 'placed') this.set({ actionError: true });
      this.pending = null;
      await this.load(s, p.generation);
    });
  }
  async buyEgg() {
    if (this.view.phase !== 'ready' || !this.view.wallet || this.lease?.status !== 'active' || this.locked || this.view.wallet.starterEgg.status !== 'available') return;
    const p = { kind: 'buyEgg' as const, generation: this.lease.generation, revision: this.view.wallet.revision, id: this.id() };
    await this.run(async () => {
      this.pending = p;
      const s = await this.auth();
      const r = await this.api.buyEgg(s, p.generation, p.revision, p.id);
      if (r.status === 'session_conflict') { this.ended(); return; }
      if (r.status !== 'bought') this.set({ actionError: true });
      this.pending = null;
      await this.load(s, p.generation);
    });
  }
  async claimEgg(habitat: EggHabitat) {
    if (this.view.phase !== 'ready' || !this.view.wallet || this.lease?.status !== 'active' || this.locked || this.view.wallet.starterEgg.status !== 'incubating') return;
    const p = { kind: 'claimEgg' as const, generation: this.lease.generation, egg: this.view.wallet.starterEgg.id, id: this.id(), habitat };
    await this.run(async () => {
      this.pending = p;
      const s = await this.auth();
      const r = await this.api.claimEgg(s, p.generation, p.egg, p.id, p.habitat);
      if (r.status === 'session_conflict') { this.ended(); return; }
      if (r.status !== 'hatched') this.set({ actionError: true });
      this.pending = null;
      await this.load(s, p.generation);
    });
  }
  async startBreed(a: string, b: string) {
    if (this.view.phase !== 'ready' || !this.view.wallet || this.lease?.status !== 'active' || this.locked || this.view.wallet.breedEgg || a === b) return;
    if (![a,b].every(id => this.view.wallet?.dragons.some(d => d.id === id))) return;
    const p = { kind: 'breed' as const, generation: this.lease.generation, revision: this.view.wallet.revision, id: this.id(), a, b };
    await this.run(async () => {
      this.pending = p;
      const s = await this.auth();
      const r = await this.api.startBreed(s, p.generation, p.a, p.b, p.revision, p.id);
      if (r.status === 'session_conflict') { this.ended(); return; }
      if (r.status !== 'started') this.set({ actionError: true });
      this.pending = null;
      await this.load(s, p.generation);
    });
  }
  async claimBreed(habitat: OriginHabitat | null) {
    if (this.view.phase !== 'ready' || !this.view.wallet?.breedEgg || this.lease?.status !== 'active' || this.locked) return;
    const p = { kind: 'claimBreed' as const, generation: this.lease.generation, egg: this.view.wallet.breedEgg.id, id: this.id(), habitat };
    await this.run(async () => {
      this.pending = p;
      const s = await this.auth();
      const r = await this.api.claimBreed(s, p.generation, p.egg, p.id, p.habitat);
      if (r.status === 'session_conflict') { this.ended(); return; }
      if (r.status !== 'hatched') this.set({ actionError: true });
      this.pending = null;
      await this.load(s, p.generation);
    });
  }
  async logout(scope: 'local' | 'global' = 'local') {
    if (this.locked) return;
    await this.run(async () => {
      let s = this.session;
      this.session = null; this.lease = null; this.pending = null;
      this.startup = false; this.startupExpected = null; this.leaseLost = false;
      // Lock local gameplay immediately; a failed remote revoke must not be reported as success.
      this.set({ phase: 'login', wallet: null, logoutUnconfirmed: !!s });
      if (s) {
        if (s.expiresAt <= this.now() + 60000) s = await this.api.refresh(s);
        await this.api.logout(s,scope);
      }
      this.set({ logoutUnconfirmed: false });
    });
  }
}
