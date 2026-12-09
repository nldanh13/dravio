import { manifest } from '../../../GameData/resolve-implementation.mjs';
import { localElementalDuelRules } from './local-elemental-duel-rules.mjs';
import { localRollRules } from './local-roll-rules.mjs';
import { localStatusRules } from './local-status-rules.mjs';
import { compileSeededDuelRules } from './basic-battle-harness.mjs';
export const localSeededDuelRules=compileSeededDuelRules(manifest,localElementalDuelRules,localRollRules,localStatusRules);
