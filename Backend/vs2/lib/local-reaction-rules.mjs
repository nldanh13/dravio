import { manifest,loadCatalog } from '../../../GameData/resolve-implementation.mjs';
import { localStatusRules } from './local-status-rules.mjs';
import { compileReactionRules } from './reaction-plans.mjs';
export const localReactionRules=compileReactionRules(manifest,loadCatalog,localStatusRules);
