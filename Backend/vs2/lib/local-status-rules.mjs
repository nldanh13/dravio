import { manifest,loadCatalog } from '../../../GameData/resolve-implementation.mjs';
import { compileStatusRules } from './status-components.mjs';
export const localStatusRules=compileStatusRules(manifest,loadCatalog);
