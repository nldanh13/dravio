export function runGrowthCases(assert,r,project){
 let n=0;const eq=(a,b,label)=>{assert.equal(a,b,label);n++;};
 const born=1000000,feed=born+60000;
 const h={species_id:'DRG_001',born_at_ms:born,first_feed_at_ms:feed,proof:'idle-active-founder-only',
  tutorial_completed:11,other_growth_modifiers:false,other_biology_events:false,first_feed_full:true};
 const p={as_of_ms:feed,age:'baby',satiety_milli:100000,energy_milli:100000,health_milli:100000,level:2,activity:'idle',active:true};
 const at=t=>project(r,h,p,born+t);
 eq(r.base_baby_ms,5400000,'base baby');eq(r.base_juvenile_ms,32400000,'base juvenile');
 eq(r.baby_ms,4860000,'well-fed baby');eq(r.juvenile_ms,29160000,'well-fed juvenile');
 eq(at(r.baby_ms-1).snapshot.age,'baby','before boundary');
 const j=at(r.baby_ms);eq(j.snapshot.age,'juvenile','exact juvenile');eq(j.transitions.length,1,'one transition');
 eq(j.transitions[0].at_ms,born+r.baby_ms,'transition time');
 eq(j.snapshot.level,2,'level unchanged');eq(j.snapshot.health_milli,100000,'health unchanged');
 eq(j.snapshot.energy_milli,100000,'energy unchanged');eq(j.snapshot.satiety_milli,98667,'absolute loss');
 const adult=r.baby_ms+r.juvenile_ms;
 eq(at(adult-1).snapshot.age,'juvenile','before adult');
 const a=at(adult);eq(a.snapshot.age,'adult','adult boundary');eq(a.transitions.length,2,'ordered transitions');
 eq(a.transitions[0].to,'juvenile','first transition');eq(a.transitions[1].to,'adult','second transition');
 const staged=project(r,h,j.snapshot,born+adult);
 eq(JSON.stringify(staged.snapshot),JSON.stringify(a.snapshot),'split vs one shot');
 eq(staged.transitions.length,1,'no duplicate juvenile transition');
 const retry=project(r,h,a.snapshot,born+adult);eq(retry.transitions.length,0,'same watermark no duplicate');
 eq(JSON.stringify(retry.snapshot),JSON.stringify(a.snapshot),'same watermark state');
 eq(at(feed-born+90000000).snapshot.satiety_milli,75000,'exact 75 threshold');
 eq(at(feed-born+90000001).reason,'WELL_FED_INTERVAL_UNPROVEN','fraction below 75 blocked');
 eq(project(r,{...h,other_biology_events:true},p,born+r.baby_ms).reason,'UNSUPPORTED_HISTORY','unknown biology');
 eq(project(r,{...h,other_growth_modifiers:true},p,born+r.baby_ms).reason,'UNSUPPORTED_HISTORY','modifier blocked');
 eq(project(r,{...h,first_feed_full:false},p,born+r.baby_ms).reason,'UNSUPPORTED_HISTORY','feed not proven full');
 eq(project(r,{...h,proof:'client'},p,born+r.baby_ms).reason,'UNSUPPORTED_HISTORY','unsupported proof type');
 eq(project(r,{...h,tutorial_completed:10},p,born+r.baby_ms).reason,'UNSUPPORTED_HISTORY','tutorial incomplete');
 eq(project(r,h,{...p,active:false},born+r.baby_ms).reason,'CHECKPOINT_MISMATCH','preserved blocked');
 eq(project(r,h,{...p,activity:'assigned'},born+r.baby_ms).reason,'CHECKPOINT_MISMATCH','assigned blocked');
 eq(project(r,h,{...p,age:'adult'},born+r.baby_ms).reason,'CHECKPOINT_MISMATCH','forged age');
 eq(project(r,h,{...p,satiety_milli:99999},born+r.baby_ms).reason,'CHECKPOINT_MISMATCH','satiety mismatch');
 eq(project(r,h,{...p,health_milli:99999},born+r.baby_ms).reason,'CHECKPOINT_MISMATCH','health mismatch');
 eq(Object.isFrozen(a.snapshot),true,'immutable state');eq(Object.isFrozen(a.transitions[0]),true,'immutable events');
 assert.throws(()=>project(r,h,p,feed-1),TypeError);n++;
 assert.throws(()=>project(r,h,p,feed+0.5),TypeError);n++;
 // All times are in fixed integer milliseconds. Partition 1000 deterministic
 // intervals and compare terminal state and exactly the same transition list.
 let seed=123456789;
 for(let i=0;i<1000;i++){
   seed=(Math.imul(seed,1664525)+1013904223)>>>0;
   const end=feed+seed%89999999;
   seed=(Math.imul(seed,1664525)+1013904223)>>>0;
   const mid=feed+seed%(end-feed+1);
   const whole=project(r,h,p,end),first=project(r,h,p,mid),second=project(r,h,first.snapshot,end);
   assert.equal(JSON.stringify(whole.snapshot),JSON.stringify(second.snapshot),'partition state');
   assert.equal(JSON.stringify(whole.transitions),JSON.stringify([...first.transitions,...second.transitions]),'partition transitions');
 }
 return {assertions:n,partition_cases:1000,partition_assertions:2000};
}
