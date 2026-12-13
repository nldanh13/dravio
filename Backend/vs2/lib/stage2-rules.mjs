// Private, disposable settlement inputs. All reward quantities come from the resolver.
import { createHash } from 'node:crypto';
import { pathToFileURL } from 'node:url';
import { manifest, loadCatalog } from '../../../GameData/resolve-implementation.mjs';
import { localPveRewardRules } from './local-pve-reward-rules.mjs';
import { localPveRules } from './local-pve-rules.mjs';
import { localBattleLifecycle } from './local-battle-lifecycle.mjs';

const progression=loadCatalog('progression_rules').data;
// The local founder has no approved potential adjustment. Block admission to
// an ambiguous level instead of banking XP or assuming a particular genome cap.
const safeLevel=progression.rarity_level_cap[0]+progression.potential_adjustment_range[0];
const levels=loadCatalog('dragon_xp_levels').data.map(({level,cumulative_xp})=>({level,cumulative_xp}));
const limits=localBattleLifecycle;
if(limits.lease_ms!==15000||limits.deadline_ms!==120000||limits.max_attempts!==3||
   localPveRewardRules.repeat_cap!==3||!progression.no_xp_bank_at_cap)throw Error('Fixture limits changed');
const rules={max_ticks:limits.max_ticks,levels,safeLevel,repeat_cap:localPveRewardRules.repeat_cap,stages:Object.fromEntries(localPveRewardRules.stages.map(s=>[s.stage_id,s]))};
export const configChecksum=createHash('sha256')
  .update(JSON.stringify({manifest,localPveRules,limits,rules})).digest('hex');
if(process.argv[1] && import.meta.url===pathToFileURL(process.argv[1]).href){
  console.log("insert into game.local_stage_rules values ('"+configChecksum+"','"+
    JSON.stringify(rules).replaceAll("'","''")+"'::jsonb);");
}
