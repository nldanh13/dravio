// Feature kill switches: pause one subsystem in seconds while the rest of
// the realm keeps running. State lives in one Redis hash per realm and every
// change is announced on a channel, so hosts react without a restart. A host
// keeps its last known state when Redis is briefly unreachable; it never
// assumes "all open" after a failed read.
//
// Only new actions are refused (FEATURE_LOCKED, no side effect). Timers that
// were already running, such as a breeding job, still settle: if the exploit
// is in settlement itself use full maintenance instead.

// Registry of switchable features. A new module must add itself here before
// it ships, together with every island endpoint prefix or social op it owns.
import { realmKey } from './redis-keys.mjs';
export const FEATURES = Object.freeze({
  breeding:    { island: ['UI_breed_'] },
  hatchery:    { island: ['UI_hatch_'] },
  crafting:    { island: ['UI_craft_'] },
  gear:        { island: ['UI_gear_view_'] },
  mail:        { island: ['UI_mail_'] },
  quests:      { island: ['UI_quest_claim', 'UI_story_claim'] },
  pve:         { island: ['UI_pve_resolve', 'battle.resolve'] },
  expeditions: { island: ['mission.'] },
  survival:    { island: ['core.'] },
  research:    { island: ['research.'] },
  rally:       { social: ['rally', 'support', 'resolve'] },
  beacon:      { social: ['beacon'] },
  duel:        { social: ['challenge', 'accept', 'decline'] },
  chat:        { social: ['chat', 'read'] },
  alliance:    { social: ['create', 'join', 'leave', 'set_rank', 'set_mask', 'kick', 'transfer', 'disband', 'cancel_disband'] },
  tickets:     { social: ['ticket'] },
});

export const key = realmId => realmKey(realmId, 'kill');
export const channel = realmId => realmKey(realmId, 'kill', 'changed');

export function validFeature(name) {
  return typeof name === 'string' && Object.hasOwn(FEATURES, name);
}

// Parse the Redis hash. Unknown fields or malformed values are ignored so a
// typo cannot pause an unrelated feature or crash the host.
export function decode(hash) {
  const paused = new Map();
  for (const [name, raw] of Object.entries(hash ?? {})) {
    if (!validFeature(name)) continue;
    try {
      const value = JSON.parse(raw);
      if (value?.paused === true) paused.set(name, {
        reason: typeof value.reason === 'string' ? value.reason.slice(0, 200) : '',
        since: Number.isSafeInteger(value.since) ? value.since : 0,
      });
    } catch {}
  }
  return paused;
}

export function islandPrefixes(paused) {
  return [...paused.keys()].flatMap(name => FEATURES[name].island ?? []);
}

export function blocksIsland(paused, endpoint) {
  if (typeof endpoint !== 'string') return null;
  for (const name of paused.keys())
    if ((FEATURES[name].island ?? []).some(p => endpoint.startsWith(p))) return name;
  return null;
}

export function blocksSocial(paused, op) {
  for (const name of paused.keys())
    if ((FEATURES[name].social ?? []).includes(op)) return name;
  return null;
}

// Live view for one host. `redis` is the host's command client; a duplicate
// connection carries the subscription. A periodic refresh covers a missed
// message and a Redis restart.
export async function watchSwitches(redis, realmId, { refreshMs = 5000, onChange = () => {} } = {}) {
  let paused = decode(await redis.hGetAll(key(realmId)));
  let version = 0;
  const reload = async () => {
    try {
      const next = decode(await redis.hGetAll(key(realmId)));
      const before = JSON.stringify([...paused.keys()].sort());
      paused = next;
      if (JSON.stringify([...next.keys()].sort()) !== before) { version++; onChange(paused); }
    } catch { /* keep the last known state */ }
  };
  const subscriber = redis.duplicate();
  subscriber.on('error', () => {});
  let subscribed = false;
  try {
    await subscriber.connect();
    await subscriber.subscribe(channel(realmId), () => { reload(); });
    subscribed = true;
  } catch { /* polling still applies the change within refreshMs */ }
  const timer = setInterval(reload, refreshMs);
  timer.unref?.();
  return {
    get paused() { return paused; },
    get version() { return version; },
    reload,
    async close() {
      clearInterval(timer);
      if (subscribed) await subscriber.unsubscribe().catch(() => {});
      if (subscriber.isOpen) subscriber.destroy();
    },
  };
}

// Operator write. Caller records the audit row first (see ops.mjs).
export async function setSwitch(redis, realmId, feature, paused, reason = '') {
  if (!validFeature(feature)) throw Error('Unknown feature');
  if (paused) {
    await redis.hSet(key(realmId), feature,
      JSON.stringify({ paused: true, reason: String(reason).slice(0, 200), since: Math.floor(Date.now() / 1000) }));
  } else await redis.hDel(key(realmId), feature);
  await redis.publish(channel(realmId), feature);
}
