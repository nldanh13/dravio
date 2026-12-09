import { manifest,loadCatalog } from '../../../GameData/resolve-implementation.mjs';
import { compileNaturalHealth } from './natural-health.mjs';
export const localNaturalHealth=compileNaturalHealth(manifest,loadCatalog);
