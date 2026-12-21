// Redis key convention for every realm-scoped key.
//
// The realm id sits inside a hash tag: `dravio:{home}:kill`. Redis Cluster
// (and Valkey Cluster) hashes only the text between the braces, so every key
// of one realm lands in the same slot and a MULTI, Lua script or multi-key
// command over them keeps working after the move from one node to a cluster.
// Without the tag the same command fails with CROSSSLOT. New keys must be
// built with realmKey(); never concatenate a realm id by hand. Keys that
// group by something smaller than a realm (an alliance, a player) put that
// id in the tag instead, e.g. realmKey(realm, 'guild', gid) is NOT enough for
// a cross-guild script: such a script must only touch keys of one tag.
const SAFE = /^[a-z0-9][a-z0-9_-]{0,47}$/;

export function realmKey(realmId, ...parts) {
  if (!SAFE.test(realmId ?? '')) throw Error('realm id');
  return 'dravio:{' + realmId + '}' + (parts.length ? ':' + parts.join(':') : '');
}

// Keys written before the hash-tag convention. Moved once at startup on the
// single-node deployment (RENAME is same-slot only, which a single node
// always is). Without this a paused feature would silently resume.
const LEGACY = [['kill'], ['events']];

export async function migrateLegacyKeys(redis, realmId) {
  const moved = [];
  for (const parts of LEGACY) {
    const from = 'dravio:' + realmId + ':' + parts.join(':'), to = realmKey(realmId, ...parts);
    if (await redis.exists(from) && !await redis.exists(to)) {
      await redis.rename(from, to);
      moved.push(parts.join(':'));
    }
  }
  return moved;
}
