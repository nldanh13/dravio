import { manifest,loadCatalog } from '../../../GameData/resolve-implementation.mjs';
import { localMovementRules } from './local-movement-rules.mjs';
import { localTargetRules } from './local-target-rules.mjs';
import { localHealthRules } from './local-health-rules.mjs';
import { compileBasicDuelRules } from './basic-battle-harness.mjs';
export const localBasicDuelRules=compileBasicDuelRules(manifest,loadCatalog,localMovementRules,localTargetRules,localHealthRules);
