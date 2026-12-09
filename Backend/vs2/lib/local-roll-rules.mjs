import { manifest,loadCatalog } from '../../../GameData/resolve-implementation.mjs';
import { compileRollRules } from './seeded-rolls.mjs';
export const localRollRules=compileRollRules(manifest,loadCatalog);
