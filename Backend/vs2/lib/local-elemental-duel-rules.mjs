import { manifest,loadCatalog } from '../../../GameData/resolve-implementation.mjs';
import { localSkillDuelRules } from './local-skill-duel-rules.mjs';
import { localElementDamageRules } from './local-element-damage-rules.mjs';
import { compileElementalDuelRules } from './basic-battle-harness.mjs';
export const localElementalDuelRules=compileElementalDuelRules(manifest,loadCatalog,localSkillDuelRules,localElementDamageRules);
