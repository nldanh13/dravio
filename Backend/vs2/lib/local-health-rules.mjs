import { manifest,loadCatalog } from '../../../GameData/resolve-implementation.mjs';
import { compileHealthRules } from './health-effects.mjs';
export const localHealthRules=compileHealthRules(manifest,loadCatalog);
