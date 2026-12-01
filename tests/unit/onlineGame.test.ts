import { describe, expect, it, vi } from 'vitest';
import { projectOnlineWorld } from '../../src/online/worldProjection';
import { LivingWorld } from '../../src/rendering/livingWorld';
import { OnlineGame } from '../../src/online/onlineGame';
import { ApiError, RestOnlineApi, parseWallet, parseDragon, parseOrigin, parseStarterEgg } from '../../src/online/onlineApi';
import type { AuthSession, OnlineApi, Lease, Wallet, CollectResult, RenameResult, OnlineDragon, CareResult, PlaceResult, OriginResult, OriginState, EggResult, BreedResult } from '../../src/online/onlineApi';
const auth: AuthSession = { access: 'a', refresh: 'r', expiresAt: 1000000 };
const dragon: OnlineDragon = { id: 'f3412f08-1718-4972-91bd-41de18000701', speciesId: 'emberling', nickname: null, mutation: 'normal', xpSec: 0, bond: 0, revision: 0, growthSec: 300, feedWaitMs: 0, petWaitMs: 0, bondDaily: 0, habitatId: 'origin_meadow', producing: true, genotype: {pigment:['R','r'], pattern:['P','p'], eye:['B','b']}, parentIds: [], grandparentIds: [], lineageGeneration: 1, breedWaitMs: 0 };
const origin: OriginState = { emberProfile: false, thermalDiscovered: false, aquaticDiscovered: false, warmUnlocked: false, pondUnlocked: false, occupied: 1, capacity: 5, producing: 1, budget: 5 };
const wallet: Wallet = { breedEgg: null, starterEgg: { status: 'available' }, origin, revision: 0, gold: 150000000, available: 5000000, dragons: [dragon] };
function setup(now = () => 0) {
  const api = {
    login: vi.fn<OnlineApi['login']>().mockResolvedValue(auth),
    refresh: vi.fn<OnlineApi['refresh']>().mockResolvedValue(auth),
    logout: vi.fn<OnlineApi['logout']>().mockResolvedValue(undefined),
    status: vi.fn<OnlineApi['status']>().mockResolvedValue({ status: 'active', generation: 1 } satisfies Lease),
    claim: vi.fn<OnlineApi['claim']>().mockResolvedValue({ status: 'active', generation: 1 } satisfies Lease),
    open: vi.fn<OnlineApi['open']>().mockResolvedValue(wallet),
    collect: vi.fn<OnlineApi['collect']>().mockResolvedValue({ status: 'collected' } satisfies CollectResult),
    rename: vi.fn<OnlineApi['rename']>().mockResolvedValue({ status: 'renamed' } satisfies RenameResult),
    startBreed: vi.fn<OnlineApi['startBreed']>().mockResolvedValue({ status: 'started' } satisfies BreedResult),
    claimBreed: vi.fn<OnlineApi['claimBreed']>().mockResolvedValue({ status: 'hatched' } satisfies BreedResult),
    care: vi.fn<OnlineApi['care']>().mockResolvedValue({ status: 'cared' } satisfies CareResult),
    buyEgg: vi.fn<OnlineApi['buyEgg']>().mockResolvedValue({ status: 'bought' } satisfies EggResult),
    claimEgg: vi.fn<OnlineApi['claimEgg']>().mockResolvedValue({ status: 'hatched' } satisfies EggResult),
    place: vi.fn<OnlineApi['place']>().mockResolvedValue({ status: 'placed' } satisfies PlaceResult),
    originAction: vi.fn<OnlineApi['originAction']>().mockResolvedValue({ status: 'ok' } satisfies OriginResult),
  };
  const game = new OnlineGame(api, now, () => 'request-1');
  return { api, game };
}
describe('online-only session', () => {
  it('does not mutate progress offline; reconnects without login', async () => {
    const { api, game } = setup();
    await game.login('a@example.invalid', 'test');
    game.disconnected();
    await game.collect();
    expect(api.collect).not.toHaveBeenCalled();
    expect(game.snapshot().phase).toBe('reconnecting');
    await game.check(true);
    expect(game.snapshot().phase).toBe('ready');
    expect(api.login).toHaveBeenCalledTimes(1);
  });
  it('does not replay committed collect after lost response', async () => {
    const { api, game } = setup();
    await game.login('a@example.invalid', 'test');
    api.collect.mockRejectedValueOnce(new ApiError('network'));
    await game.collect();
    expect(game.snapshot().phase).toBe('reconnecting');
    api.open.mockResolvedValue({ ...wallet, revision: 1, gold: 155000000 });
    await game.check(true);
    expect(api.collect).toHaveBeenCalledTimes(1);
    expect(game.snapshot().wallet?.gold).toBe(155000000);
  });
  it('retries the same id when server revision has not advanced', async () => {
    const { api, game } = setup();
    await game.login('a@example.invalid', 'test');
    api.collect.mockRejectedValueOnce(new ApiError('network'));
    await game.collect();
    await game.check(true);
    expect(api.collect).toHaveBeenCalledTimes(2);
    expect(api.collect.mock.calls[0]).toEqual(api.collect.mock.calls[1]);
  });
  it('never automatically reclaims a lost lease', async () => {
    const { api, game } = setup();
    await game.login('a@example.invalid', 'test');
    api.status.mockResolvedValue({ status: 'occupied', generation: 2 });
    await game.check(true);
    expect(game.snapshot().phase).toBe('sessionEnded');
    expect(game.snapshot().wallet).toBeNull();
    expect(api.claim).not.toHaveBeenCalled();
    await game.collect();
    expect(api.collect).not.toHaveBeenCalled();
  });
  it('loads committed nickname after lost response without replay', async () => {
    const { api, game } = setup();
    await game.login('a@example.invalid', 'test');
    api.rename.mockRejectedValueOnce(new ApiError('network'));
    await game.rename(dragon.id, 'Lửa');
    api.open.mockResolvedValue({ ...wallet, dragons: [{ ...dragon, nickname: 'Lửa', revision: 1 }] });
    await game.check(true);
    expect(api.rename).toHaveBeenCalledTimes(1);
    expect(game.snapshot().wallet?.dragons[0]?.nickname).toBe('Lửa');
  });
  it('rejects offline rename and unknown dragon ids', async () => {
    const { api, game } = setup();
    await game.login('a@example.invalid', 'test');
    await game.rename('foreign', 'X');
    game.disconnected();
    await game.rename(dragon.id, 'X');
    expect(api.rename).not.toHaveBeenCalled();
  });
  it('parses only valid roster data', () => {
    const r = { id: dragon.id, species_id: 'emberling', nickname: null, mutation: 'normal', xp_sec: 0, bond: 0, revision: 0, growth_sec: 300, feed_wait_ms: 0, pet_wait_ms: 0, bond_daily: 0, habitat_id: 'origin_meadow', producing: true, genotype: dragon.genotype, parent_ids: [], grandparent_ids: [], lineage_generation: 1, breed_wait_ms: 0 };
    expect(parseDragon(r)).toEqual(dragon);
    expect(() => parseDragon({ ...r, species_id: 'unknown' })).toThrow();
    expect(() => parseDragon({ ...r, bond: 101 })).toThrow();
  });
  it('reconciles lost care response without replaying a committed action', async () => {
    const { api, game } = setup();
    await game.login('a@example.invalid', 'test');
    api.care.mockRejectedValueOnce(new ApiError('network'));
    await game.care(dragon.id, 'feed');
    api.open.mockResolvedValue({ ...wallet, dragons: [{ ...dragon, revision: 1, xpSec: 8, bond: 1 }] });
    await game.check(true);
    expect(api.care).toHaveBeenCalledTimes(1);
    expect(game.snapshot().wallet?.dragons[0]?.bond).toBe(1);
  });
  it('blocks care when disconnected and never creates local XP', async () => {
    const { api, game } = setup();
    await game.login('a@example.invalid', 'test');
    game.disconnected();
    await game.care(dragon.id, 'pet');
    expect(api.care).not.toHaveBeenCalled();
    expect(game.snapshot().wallet?.dragons[0]?.xpSec).toBe(0);
  });
  it('reconciles lost placement response and keeps stored dragon out of care', async () => {
    const { api, game } = setup();
    await game.login('a@example.invalid', 'test');
    api.place.mockRejectedValueOnce(new ApiError('network'));
    await game.place(dragon.id, null, false);
    api.open.mockResolvedValue({ ...wallet, origin: { ...origin, occupied: 0, producing: 0 }, dragons: [{ ...dragon, revision: 1, habitatId: null, producing: false }] });
    await game.check(true);
    expect(api.place).toHaveBeenCalledTimes(1);
    expect(game.snapshot().wallet?.dragons[0]?.habitatId).toBeNull();
    await game.care(dragon.id, 'feed');
    expect(api.care).not.toHaveBeenCalled();
  });
  it('retries monotonic discovery without a new request and blocks offline actions', async () => {
    const { api, game } = setup();
    await game.login('a@example.invalid', 'test');
    api.originAction.mockRejectedValueOnce(new ApiError('network'));
    await game.originAction('survey', 'origin_pondbank');
    await game.check(true);
    expect(api.originAction.mock.calls[0]).toEqual(api.originAction.mock.calls[1]);
    game.disconnected();
    await game.originAction('unlock', 'origin_pondbank');
    await game.place(dragon.id, null, false);
    expect(api.originAction).toHaveBeenCalledTimes(2);
    expect(api.place).not.toHaveBeenCalled();
  });
  it('rejects invalid occupancy and production data', () => {
    expect(() => parseOrigin({ ember_profile: false, thermal_discovered: false, aquatic_discovered: false, warm_unlocked: true, pond_unlocked: false, occupied: 1, capacity: 5, producing: 1, budget: 5 })).toThrow();
  });
  it('does not repeat a committed egg purchase after a lost response', async () => {
    const { api, game } = setup();
    await game.login('a@example.invalid', 'test');
    api.buyEgg.mockRejectedValueOnce(new ApiError('network'));
    await game.buyEgg();
    api.open.mockResolvedValue({ ...wallet, revision: 1, gold: 50000000, starterEgg: { status: 'incubating', id: dragon.id, waitMs: 299000 } });
    await game.check(true);
    expect(api.buyEgg).toHaveBeenCalledTimes(1);
    expect(game.snapshot().wallet?.gold).toBe(50000000);
  });
  it('does not repeat a committed hatch after reconnect', async () => {
    const { api, game } = setup();
    const id = 'f3412f08-1718-4972-91bd-41de18001701';
    api.open.mockResolvedValue({ ...wallet, starterEgg: { status: 'incubating', id, waitMs: 0 } });
    await game.login('a@example.invalid', 'test');
    api.claimEgg.mockRejectedValueOnce(new ApiError('network'));
    await game.claimEgg(null);
    api.open.mockResolvedValue({ ...wallet, starterEgg: { status: 'hatched', id }, dragons: [...wallet.dragons, { ...dragon, id, speciesId: 'sprout', habitatId: null, producing: false }] });
    await game.check(true);
    expect(api.claimEgg).toHaveBeenCalledTimes(1);
    expect(game.snapshot().wallet?.dragons).toHaveLength(2);
  });
  it('blocks purchases offline and invalid egg snapshots', async () => {
    const { api, game } = setup();
    await game.login('a@example.invalid', 'test');
    game.disconnected();
    await game.buyEgg();
    expect(api.buyEgg).not.toHaveBeenCalled();
    expect(() => parseStarterEgg({ status: 'incubating', id: dragon.id, wait_ms: -1 })).toThrow();
  });
  it('reconciles committed breeding after a lost response', async () => {
    const { api, game } = setup();
    const b = {...dragon, id: 'f3412f08-1718-4972-91bd-41de18002101', speciesId:'sprout', producing:false, habitatId:null };
    const before = {...wallet, dragons:[dragon,b]};
    api.open.mockResolvedValue(before);
    await game.login('a@example.invalid','test');
    api.startBreed.mockRejectedValueOnce(new ApiError('network'));
    await game.startBreed(dragon.id,b.id);
    api.open.mockResolvedValue({...before, revision:1, gold:70000000, breedEgg:{id:b.id,speciesId:'magma',waitMs:900000}});
    await game.check(true);
    expect(api.startBreed).toHaveBeenCalledTimes(1);
    expect(game.snapshot().wallet?.breedEgg?.speciesId).toBe('magma');
  });
  it('blocks offline breeding and identical parents', async () => {
    const { api, game } = setup();
    await game.login('a@example.invalid','test');
    await game.startBreed(dragon.id,dragon.id);
    game.disconnected();
    await game.startBreed(dragon.id,'other');
    expect(api.startBreed).not.toHaveBeenCalled();
  });
  it('projects server roster without local economy, food or save fields', () => {
    const input = {...wallet, dragons: [dragon, {...dragon, id:'stored', habitatId:null, producing:false}, {...dragon, id:'locked', habitatId:'origin_warm_rocks' as const}]};
    const p = projectOnlineWorld(input);
    expect(p.dragons.map(d => d.uid)).toEqual([dragon.id]);
    expect(p.food.drops).toEqual([]);
    expect(Object.keys(p).sort()).toEqual(['dragons','food']);
    const consume = vi.fn(() => 'rejected' as const);
    const world = new LivingWorld({ consume });
    world.sync(p);
    world.step(1000,1000);
    expect(consume).not.toHaveBeenCalled();
    expect(world.agents.has(dragon.id)).toBe(true);
    world.sync(projectOnlineWorld({...wallet, dragons:[]}));
    expect(world.agents.size).toBe(0);
    expect(input.gold).toBe(wallet.gold);
  });
  it('only confirms visual care after accepted server response and world refresh', async () => {
    const {api,game} = setup();
    await game.login('a@example.invalid','test');
    api.care.mockResolvedValueOnce({status:'cooldown'});
    expect(await game.care(dragon.id,'pet')).toBe(false);
    expect(await game.care(dragon.id,'pet')).toBe(true);
    game.disconnected();
    expect(await game.care(dragon.id,'feed')).toBe(false);
  });
  it('renders unsupported rare dragon safely without inventing sprites', () => {
    const world = new LivingWorld({ consume: () => 'rejected' });
    world.sync(projectOnlineWorld({...wallet, origin:{...wallet.origin,warmUnlocked:true,thermalDiscovered:true},dragons:[{...dragon,speciesId:'magma',habitatId:'origin_warm_rocks'}]}));
    expect(() => world.step(1000,1000)).not.toThrow();
    expect(world.agents.get(dragon.id)?.speciesId).toBe('magma');
  });
  it('maps HTTP 429 to bounded rate-limit backoff', async () => {
    const send = vi.fn<typeof fetch>().mockResolvedValue(new Response('{}', {status:429,headers:{'Retry-After':'15'}}));
    const api = new RestOnlineApi('https://example.supabase.co','sb_publishable_test',send);
    await expect(api.status(auth)).rejects.toMatchObject({kind:'rate',retryAfterMs:15000});
  });
  it('respects rate backoff even on forced reconnect, then reconciles once', async () => {
    let now = 0;
    const {api,game} = setup(() => now);
    await game.login('a@example.invalid','test');
    api.collect.mockRejectedValueOnce(new ApiError('rate',10000));
    await game.collect();
    expect(game.snapshot().phase).toBe('reconnecting');
    expect(game.snapshot().rateUntil).toBe(10000);
    await game.check(true);
    expect(api.status).toHaveBeenCalledTimes(1);
    now = 10000;
    await game.check(true);
    expect(api.collect).toHaveBeenCalledTimes(2);
    expect(api.collect.mock.calls[0]).toEqual(api.collect.mock.calls[1]);
    expect(game.snapshot().phase).toBe('ready');
  });
  it('blocks login retries during rate backoff', async () => {
    let now = 0;
    const {api,game} = setup(() => now);
    api.login.mockRejectedValueOnce(new ApiError('rate',10000));
    await game.login('a@example.invalid','test');
    await game.login('a@example.invalid','test');
    expect(api.login).toHaveBeenCalledTimes(1);
    now = 10000;
    await game.login('a@example.invalid','test');
    expect(game.snapshot().phase).toBe('ready');
  });
  it('allows placement for supported non-starter dragons', async () => {
    const {api,game} = setup();
    api.open.mockResolvedValue({...wallet,dragons:[{...dragon,speciesId:'sprout'}]});
    await game.login('a@example.invalid','test');
    await game.place(dragon.id,null,false);
    expect(api.place).toHaveBeenCalledTimes(1);
  });
  it('clears local state and reports an unconfirmed global sign-out', async () => {
    const {api,game} = setup();
    await game.login('a@example.invalid','test');
    api.logout.mockRejectedValueOnce(new ApiError('network'));
    await game.logout('global');
    expect(api.logout).toHaveBeenCalledWith(auth,'global');
    expect(game.snapshot().wallet).toBeNull();
    expect(game.snapshot().logoutUnconfirmed).toBe(true);
    await game.check(true);
    expect(api.status).toHaveBeenCalledTimes(1);
  });
  it('resumes initial available claim after status transport failure', async () => {
    const {api,game} = setup();
    api.status.mockRejectedValueOnce(new ApiError('network')).mockResolvedValueOnce({status:'available',generation:0});
    await game.login('a@example.invalid','test');
    expect(game.snapshot().phase).toBe('reconnecting');
    await game.check(true);
    expect(api.login).toHaveBeenCalledTimes(1);
    expect(api.claim).toHaveBeenCalledWith(auth,0);
    expect(game.snapshot().phase).toBe('ready');
  });
  it('resumes uncertain initial claim only for the same available generation', async () => {
    const {api,game} = setup();
    api.status.mockResolvedValue({status:'available',generation:0});
    api.claim.mockRejectedValueOnce(new ApiError('network'));
    await game.login('a@example.invalid','test');
    await game.check(true);
    expect(api.claim).toHaveBeenCalledTimes(2);
    expect(api.claim.mock.calls[0]).toEqual(api.claim.mock.calls[1]);
    expect(game.snapshot().phase).toBe('ready');
  });
  it('does not silently reclaim when initial claim response is lost and generation advanced', async () => {
    const {api,game} = setup();
    api.status.mockResolvedValueOnce({status:'available',generation:0}).mockResolvedValueOnce({status:'available',generation:2});
    api.claim.mockRejectedValueOnce(new ApiError('network'));
    await game.login('a@example.invalid','test');
    await game.check(true);
    expect(api.claim).toHaveBeenCalledTimes(1);
    expect(game.snapshot().phase).toBe('occupied');
    await game.takeover();
    expect(api.claim).toHaveBeenLastCalledWith(auth,2);
  });
  it('recovers a committed initial claim without sending another claim', async () => {
    const {api,game} = setup();
    api.status.mockResolvedValueOnce({status:'available',generation:0});
    api.claim.mockRejectedValueOnce(new ApiError('network'));
    await game.login('a@example.invalid','test');
    await game.check(true);
    expect(api.claim).toHaveBeenCalledTimes(1);
    expect(game.snapshot().phase).toBe('ready');
  });
  it('keeps lost lease locked across repeated polls, even active status, until explicit takeover', async () => {
    const {api,game} = setup();
    await game.login('a@example.invalid','test');
    api.status.mockResolvedValueOnce({status:'occupied',generation:2}).mockResolvedValueOnce({status:'available',generation:3}).mockResolvedValueOnce({status:'active',generation:4});
    await game.check(true);
    await game.check(true);
    await game.check(true);
    expect(game.snapshot().phase).toBe('sessionEnded');
    expect(game.snapshot().wallet).toBeNull();
    expect(api.open).toHaveBeenCalledTimes(1);
    expect(api.claim).not.toHaveBeenCalled();
    api.claim.mockResolvedValueOnce({status:'active',generation:4});
    await game.takeover();
    expect(game.snapshot().phase).toBe('ready');
  });
  it('does not start initial claim after disconnect during status request', async () => {
    const {api,game} = setup();
    api.status.mockImplementationOnce(async () => { game.disconnected(); return {status:'available',generation:0}; });
    await game.login('a@example.invalid','test');
    expect(api.claim).not.toHaveBeenCalled();
    expect(game.snapshot().phase).toBe('reconnecting');
    api.status.mockResolvedValueOnce({status:'available',generation:0});
    await game.check(true);
    expect(api.claim).toHaveBeenCalledTimes(1);
    expect(game.snapshot().phase).toBe('ready');
  });
  it('does not send gameplay mutation if network drops during token refresh', async () => {
    let now = 0;
    const {api,game} = setup(() => now);
    await game.login('a@example.invalid','test');
    now = 950000;
    api.refresh.mockImplementationOnce(async () => {game.disconnected();return {...auth,expiresAt:2000000};});
    await game.collect();
    expect(api.collect).not.toHaveBeenCalled();
    expect(game.snapshot().phase).toBe('reconnecting');
    await game.check(true);
    expect(api.collect).toHaveBeenCalledTimes(1);
    expect(game.snapshot().phase).toBe('ready');
  });
  it('does not replay acknowledged no-revision action after snapshot failure', async () => {
    const {api,game} = setup();
    await game.login('a@example.invalid','test');
    api.originAction.mockRejectedValueOnce(new ApiError('network'));
    await game.originAction('survey','origin_pondbank');
    api.open.mockResolvedValueOnce(wallet).mockRejectedValueOnce(new ApiError('network'));
    await game.check(true);
    expect(api.originAction).toHaveBeenCalledTimes(2);
    await game.check(true);
    expect(api.originAction).toHaveBeenCalledTimes(2);
    expect(game.snapshot().phase).toBe('ready');
  });
  it('restricts the local test build to the disposable loopback project', () => {
    const key='sb_publishable_test';
    expect(RestOnlineApi.configured('http://127.0.0.1:54321',key)).toBeNull();
    expect(RestOnlineApi.configured('http://127.0.0.1:54321',key,true)).not.toBeNull();
    expect(RestOnlineApi.configured('https://ecyszmbcymvuftfdwiyk.supabase.co',key,true)).toBeNull();
    expect(RestOnlineApi.configured('http://127.0.0.1:54321','sb_secret_test',true)).toBeNull();
    expect(RestOnlineApi.configured('http://localhost:54321',key,true)).toBeNull();
  });
  it('invokes native browser fetch with its global receiver', async () => {
    const previous = globalThis.fetch;
    const nativeLike = function(this: unknown) {
      if (this !== globalThis) throw new TypeError('Illegal invocation');
      return Promise.resolve(new Response(JSON.stringify({status:'available',generation:0})));
    };
    try {
      globalThis.fetch = nativeLike as typeof fetch;
      const api = new RestOnlineApi('https://example.supabase.co','sb_publishable_test');
      await expect(api.status(auth)).resolves.toEqual({status:'available',generation:0});
    } finally { globalThis.fetch = previous; }
  });
  it('rejects untrusted wallet response', () => {
    expect(parseWallet({ status: 'session_conflict' })).toBeNull();
    expect(() => parseWallet({ status: 'ready', revision: 0, gold_micro: -1, habitats: [] })).toThrow();
  });
});
