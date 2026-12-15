import { manifest, loadCatalog } from '../../../GameData/resolve-implementation.mjs';
import { compileEngineRules } from './battle-engine.mjs';
export const localBattleEngineRules = compileEngineRules(manifest, loadCatalog);
