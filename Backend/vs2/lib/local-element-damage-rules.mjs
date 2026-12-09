import { manifest,loadCatalog } from '../../../GameData/resolve-implementation.mjs';
import { compileElementDamageRules } from './element-damage.mjs';
export const localElementDamageRules=compileElementDamageRules(manifest,loadCatalog);
