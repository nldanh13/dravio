import type { MutationType, Personality } from '../types/game';
import type { RenderWorldSnapshot, RenderDragon } from '../rendering/livingWorld';
import { hashSeed } from '../engine/core/rng';
import type { OriginState, Wallet } from './onlineApi';

const personalities: readonly Personality[] = ['playful','calm','curious','shy'];
function mutation(value: string): MutationType {
  if (value === 'normal' || value === 'crystal' || value === 'golden' || value === 'prismatic') return value;
  throw new Error('Invalid online mutation');
}
export function unlockedOrigin(origin: OriginState): string[] {
  return ['origin_meadow', ...(origin.warmUnlocked ? ['origin_warm_rocks'] : []), ...(origin.pondUnlocked ? ['origin_pondbank'] : [])];
}

/** Projection for rendering only. No GameState, SaveManager, wallet mutation, or local food command. */
export function projectOnlineWorld(wallet: Wallet): RenderWorldSnapshot {
  const unlocked = unlockedOrigin(wallet.origin);
  const dragons: RenderDragon[] = wallet.dragons.flatMap(d => {
    if (d.habitatId === null || !unlocked.includes(d.habitatId)) return [];
    return [{
      uid: d.id, speciesId: d.speciesId, xpSec: d.xpSec, mutation: mutation(d.mutation),
      location: { kind: 'zone' as const, zoneId: 'origin', habitatId: d.habitatId },
      // Server does not yet store personality; deterministic cosmetic choice, not gameplay data.
      personality: personalities[hashSeed('online-cosmetic', d.id) % personalities.length] ?? 'calm',
    }];
  });
  return { dragons, food: { drops: [] } };
}
