import { manifest,loadCatalog } from '../../../GameData/resolve-implementation.mjs';
import { compileFounderGrowth } from './founder-growth.mjs';
export const localFounderGrowth=compileFounderGrowth(manifest,loadCatalog);
