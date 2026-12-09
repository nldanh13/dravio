// BATTLE_TX_V1 §4, pure local-review intent only. Never grant from this result.
// Under future transaction B: check terminal receipt, lock UID, verify engine,
// versions and reservation; read actual claims before planning. No writes.
const int=(v,min=0,max=Number.MAX_SAFE_INTEGER)=>Number.isSafeInteger(v)&&v>=min&&v<=max;
const need=(ok,label)=>{if(!ok)throw new TypeError('Invalid trusted reward fixture: '+label);};
const id=s=>typeof s==='string'&&s.length>0&&s.length<=128;
const unique=(a,key)=>new Set(a.map(key)).size===a.length;
function freeze(x){if(x&&typeof x==='object'){for(const v of Object.values(x))freeze(v);Object.freeze(x);}return x;}
export function compilePveRewardRules(manifest,loadCatalog,wireStages){
 need(manifest.profile==='release_candidate'&&manifest.production_ready===false&&manifest.deployment_allowed===false,'profile');
 need(manifest.battle_transaction_policy.contract==='BATTLE_TX_V1'&&manifest.battle_transaction_policy.runtime_deployed===false,'policy');
 const c=loadCatalog('mutation_contract',{role:'contract'}).data.battle_transaction_contract;
 need(c.id==='BATTLE_TX_V1'&&c.settlement.pve_reward_window==='finalize_server_utc_commit_day'&&
  c.settlement.repeat_cap_source==='pve_stages.repeat_reward_cap_account_per_day'&&
  c.settlement.first_win_unique==='uid+stage_id'&&c.settlement.first_win_and_repeat_mutually_exclusive===true&&
  c.settlement.no_charge_or_reward_on_abort===true,'contract');
 need(Array.isArray(wireStages)&&wireStages.length>0&&unique(wireStages,x=>x),'wire scope');
 const stages=loadCatalog('pve_stages').data,items=loadCatalog('items').data,dragons=loadCatalog('dragons').data;
 for(const rows of [stages,items,dragons])need(Array.isArray(rows)&&unique(rows,x=>x.id),'catalog identities');
 const available=stages.filter(s=>wireStages.includes(s.id)&&s.feature==='P1'&&manifest.feature_flags[s.feature]===true);
 need(available.length===wireStages.length,'stage coverage');
 const cap=available[0].repeat_reward_cap_account_per_day;
 need(int(cap,1)&&available.every(s=>s.repeat_reward_cap_account_per_day===cap&&
  s.repeat_reward_cap_scope==='account_all_pve_stages'&&s.on_defeat.reward===false&&s.on_defeat.permanent_loss===false),'cap');
 function reward(raw,first){
   need(raw&&Object.keys(raw).every(k=>['gold','food','items','dragon_xp_per_participant',...(first?['egg_species_id','extra_claims']:[])].includes(k)),'reward fields');
   need(int(raw.gold)&&int(raw.food)&&int(raw.dragon_xp_per_participant),'quantities');
   need(Array.isArray(raw.items)&&unique(raw.items,x=>x.id),'items');
   const grants=raw.items.map(x=>{
     need(items.some(i=>i.id===x.id&&i.feature==='P1'&&manifest.feature_flags[i.feature]===true)&&int(x.qty,1),'item gate');
     return {item_id:x.id,quantity:x.qty};
   });
   if(first)need(dragons.some(d=>d.id===raw.egg_species_id&&d.feature==='P1'&&manifest.feature_flags[d.feature]===true),'egg gate');
   const deferred=first?raw.extra_claims:[];
   need(Array.isArray(deferred)&&unique(deferred,x=>x.claim_id),'deferred identities');
   for(const x of deferred){
     need(id(x.claim_id)&&Object.hasOwn(manifest.feature_flags,x.feature)&&manifest.feature_flags[x.feature]===false&&Array.isArray(x.items),'deferred gate');
     need(x.items.every(y=>int(y.qty,1)&&items.some(i=>i.id===y.id&&i.feature===x.feature)),'deferred items');
   }
   return {resources:[{resource_id:'gold',amount:raw.gold},{resource_id:'food',amount:raw.food}].filter(x=>x.amount>0),
    items:grants,egg_species_id:first?raw.egg_species_id:null,xp_per_participant:raw.dragon_xp_per_participant,
    deferred_claim_ids:deferred.map(x=>x.claim_id)};
 }
 return freeze({repeat_cap:cap,stages:available.map(s=>({stage_id:s.id,first_win:reward(s.first_win,true),repeat_win:reward(s.repeat_win,false)}))});
}
// Trusted frozen DB finalize timestamp, never client or battle start.
export function utcRewardDay(ms){
 need(int(ms,0,253402300799999),'finalize clock');
 return new Date(ms).toISOString().slice(0,10);
}
// History is the locked view for ONE UID, repeat_used across all PvE stages
// for this exact UTC day. Terminal lookup must be performed by the adapter.
export function planPveReward(r,battle,history,finalizeMs){
 need(battle&&id(battle.uid)&&id(battle.battle_id)&&id(battle.stage_id)&&
  Array.isArray(battle.team_ids)&&battle.team_ids.length>=1&&battle.team_ids.length<=5&&
  battle.team_ids.every(id)&&unique(battle.team_ids,x=>x),'battle identity');
 need(history&&history.uid===battle.uid&&typeof history.terminal_exists==='boolean'&&
  Array.isArray(history.first_wins)&&history.first_wins.every(id)&&unique(history.first_wins,x=>x),'history');
 if(history.terminal_exists)return freeze({kind:'read_terminal',battle_id:battle.battle_id});
 const stage=r.stages.find(s=>s.stage_id===battle.stage_id);
 need(stage,'local stage');
 const day=utcRewardDay(finalizeMs);
 need(history.utc_day===day&&int(history.repeat_used,0,r.repeat_cap),'UTC repeat history');
 need(['win','loss','aborted'].includes(battle.outcome),'outcome');
 let kind='none',reason=battle.outcome==='aborted'?'BATTLE_ABORTED':'LOSS',selected=null;
 if(battle.outcome==='win'){
   if(!history.first_wins.includes(battle.stage_id)){kind='first_win';reason='FIRST_WIN';selected=stage.first_win;}
   else if(history.repeat_used<r.repeat_cap){kind='repeat_win';reason='REPEAT_WIN';selected=stage.repeat_win;}
   else reason='REPEAT_CAP';
 }
 const grants=selected?{
   resources:selected.resources.map(x=>({...x})),items:selected.items.map(x=>({...x})),
   egg_species_id:selected.egg_species_id,
   xp:battle.team_ids.map(dragon_id=>({dragon_id,requested_xp:selected.xp_per_participant})).filter(x=>x.requested_xp>0)
 }:{resources:[],items:[],egg_species_id:null,xp:[]};
 // XP cap, egg overflow/entitlements, claims and progress need actual settlement.
 return freeze({kind,reason,battle_id:battle.battle_id,uid:battle.uid,stage_id:battle.stage_id,utc_day:day,
  record_first_win:kind==='first_win',repeat_increment:kind==='repeat_win'?1:0,
  grants,deferred_claim_ids:selected?[...selected.deferred_claim_ids]:[],
  needs_atomic_settlement:true});
}
