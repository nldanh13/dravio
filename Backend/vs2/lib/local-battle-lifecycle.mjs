import { manifest,loadCatalog } from '../../../GameData/resolve-implementation.mjs';
import { compileBattleLifecycle } from './battle-lifecycle.mjs';
export const localBattleLifecycle=compileBattleLifecycle(manifest,loadCatalog);
