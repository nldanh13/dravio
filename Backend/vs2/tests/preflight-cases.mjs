export function runCases(assert,rules,check,math){
 let n=0;
 const equal=(a,b,label)=>{assert.equal(a,b,label);n++;};
 const account={uid:'fixture-a',session_epoch:1,config_version:1,revision:11,hq_level:1,tutorial_done:true,
  policy_allowed:true,battle_active:false,won_stages:[],dragons:[{dragon_id:'d1',owner_uid:'fixture-a',
   species_id:'DRG_001',active:true,age:'juvenile',health_milli:40000,activity:'idle',equipped_skill_ids:['SKL_004']}]};
 const request={request_id:'30000000-0000-4000-8000-000000000001',session_epoch:1,config_version:1,expected_revision:11,
  payload:{stage_id:'PVE_001',lineup:[{dragon_id:'d1',position:0}],tactics:[{dragon_id:'d1',target_priority:'nearest',skill_order:['SKL_004']}]}};
 const test=(change,expected,label)=>{const a=structuredClone(account),r=structuredClone(request);change(a,r);const result=check(a,r);equal(result.error_code??result.status,expected,label);};
 test(()=>{},'eligible_for_snapshot','eligible juvenile at exact threshold');
 test(a=>a.dragons[0].age='baby','DRAGON_INELIGIBLE','tutorial baby');
 test(a=>a.dragons[0].health_milli=39999,'DRAGON_INELIGIBLE','health below 40');
 test(a=>a.dragons[0].active=false,'DRAGON_INELIGIBLE','preserved');
 test(a=>a.dragons[0].activity='assigned','DRAGON_INELIGIBLE','assigned');
 test(a=>a.dragons[0].activity='battle_reserved','DRAGON_INELIGIBLE','reserved');
 test(a=>a.dragons[0].owner_uid='fixture-b','NOT_OWNED','foreign ownership');
 test(a=>a.dragons=[],'NOT_OWNED','absent dragon');
 test(a=>a.tutorial_done=false,'STAGE_LOCKED','tutorial incomplete');
 test(a=>a.policy_allowed=false,'FEATURE_LOCKED','policy denied');
 test(a=>a.battle_active=true,'BATTLE_BUSY','active battle');
 test((a,r)=>r.session_epoch=2,'SESSION_REPLACED','stale epoch');
 test((a,r)=>r.config_version=2,'VERSION_MISMATCH','config');
 test((a,r)=>r.expected_revision=10,'VERSION_MISMATCH','revision');
 test((a,r)=>delete r.expected_revision,'eligible_for_snapshot','optional revision');
 test((a,r)=>r.payload.stage_id='PVE_002','STAGE_LOCKED','previous stage');
 test((a,r)=>{a.won_stages=['PVE_001'];r.payload.stage_id='PVE_002';},'eligible_for_snapshot','previous cleared');
 test((a,r)=>{a.won_stages=['PVE_002'];r.payload.stage_id='PVE_003';},'STAGE_LOCKED','HQ below 2');
 test((a,r)=>{a.hq_level=2;a.won_stages=['PVE_002'];r.payload.stage_id='PVE_003';},'eligible_for_snapshot','HQ boundary');
 test((a,r)=>r.payload.lineup.push({dragon_id:'d1',position:1}),'LINEUP_INVALID','duplicate dragon');
 test((a,r)=>r.payload.lineup.push({dragon_id:'d2',position:0}),'LINEUP_INVALID','duplicate slot');
 test((a,r)=>r.payload.tactics[0].dragon_id='other','TACTICS_INVALID','tactics not lineup');
 test((a,r)=>r.payload.tactics.push({...r.payload.tactics[0]}),'TACTICS_INVALID','duplicate tactics');
 test((a,r)=>r.payload.tactics[0].skill_order=['SKL_002'],'TACTICS_INVALID','unequipped skill');
 test((a,r)=>r.payload.tactics[0].skill_order=[],'eligible_for_snapshot','empty skill order');
 const copy=structuredClone(account),payload=structuredClone(request),selected=check(copy,payload);
 copy.dragons[0].equipped_skill_ids.length=0;payload.payload.tactics[0].skill_order.length=0;
 equal(selected.selection[0].equipped_skill_ids[0],'SKL_004','detached selection');
 equal(selected.selection[0].skill_order[0],'SKL_004','detached tactics');
 equal(Object.isFrozen(selected.selection[0].skill_order),true,'immutable');
 equal(rules.stages.length,4,'local wire scope');
 equal(rules.combat.tick_hz,10,'10 Hz');
 equal(rules.combat.max_seconds,180,'180s');
 equal(rules.combat.max_replay_bytes,65536,'replay bound');
 equal(math.baseDamage(40000,30000,1000),31,'base formula');
 equal(math.baseDamage(3000,100000,1000),2,'half-up');
 equal(math.baseDamage(0,100000,1000),1,'minimum');
 equal(math.durationTicks(401,rules.combat.tick_hz),5,'ceil');
 equal(math.durationTicks(180000,rules.combat.tick_hz),1800,'max ticks');
 equal(math.shieldLimit(100001,rules.combat.max_shield_hp_percent),25000,'shield cap');
 assert.throws(()=>math.baseDamage(1.5,0,1000),RangeError);n++;
 assert.throws(()=>math.durationTicks(-1,10),RangeError);n++;
 assert.throws(()=>math.baseDamage(Number.MAX_SAFE_INTEGER,0,Number.MAX_SAFE_INTEGER),RangeError);n++;
 return n;
}
