import { manifest,loadCatalog } from '../../../GameData/resolve-implementation.mjs';
import { localBasicDuelRules } from './local-basic-duel-rules.mjs';
import { localCastRules } from './local-cast-rules.mjs';
import { compileSkillDuelRules } from './basic-battle-harness.mjs';
export const localSkillDuelRules=compileSkillDuelRules(manifest,loadCatalog,localBasicDuelRules,localCastRules);
