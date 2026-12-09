import { manifest,loadCatalog } from '../../../GameData/resolve-implementation.mjs';
import { compileCastRules } from './cast-clock.mjs';
export const localCastRules=compileCastRules(manifest,loadCatalog);
