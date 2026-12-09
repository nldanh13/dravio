export function runRollCases(assert,r,api){
 let n=0;const eq=(a,b,l)=>{assert.equal(a,b,l);n++;};
 const init=()=>api.seedPrivateRng('01000000020000000300000004000000');
 const vec=[
 ['01000000020000000300000004000000',[11520,0,5927040,70819200,2031721883,1637235492,1287239034,3734860849,3729100597,4258142804,337829053,2142557243],[732694577,3850432822,1098276040,1542782851]],
 ['000102030405060708090a0b0c0d0e0f',[124836505,3156578125,2270891520,2401556266,1551397785,3265571350,1869022106,106310901,3659867253,1990353349,2924881487,1299166548],[1087296406,2451703220,1492518359,1380690381]],
 ['ffffffffffffffffffffffffffffffff',[4294962679,4294962679,4292019319,2943360,1509943680,246671744,2681405836,4051244843,1053453815,832600121,1848454571,932178925],[2151515911,661257280,808033727,3823774148]]
 ];
 for(const [hex,values,words] of vec){
  let s=api.seedPrivateRng(hex);
  for(const v of values){const out=api.nextPrivateU32(s);eq(out.value,v,'golden raw word');s=out.state;}
  eq(JSON.stringify(s.words),JSON.stringify(words),'golden final words');eq(s.draws,12,'draw count');
 }
 const seed=init();
 eq(JSON.stringify(seed.words),'[1,2,3,4]','little endian');
 eq(Object.isFrozen(seed.words),true,'immutable seed words');
 eq(api.privateChanceBp(seed,0).state.draws,0,'zero chance no draw');
 eq(api.privateChanceBp(seed,10000).success,true,'certain');eq(api.privateChanceBp(seed,10000).state.draws,0,'certain no draw');
 const reject=api.privateChanceBp(api.seedPrivateRng(vec[2][0]),9320);
 eq(reject.state.draws,3,'two rejected raw words');eq(reject.success,true,'accepted residue 9319');
 eq(api.privateChanceBp(seed,1520).success,false,'strict threshold');eq(api.privateChanceBp(seed,1521).success,true,'one above threshold');
 eq(seed.draws,0,'input unchanged');
 const h={eligible:true,blinded:false,crit_chance_bp:500,crit_multiplier_milli:1500};
 const hit=(s,x={})=>api.planPrivateHitRolls(r,s,{...h,...x});
 eq(hit(seed,{eligible:false}).state.draws,0,'invalid action');
 eq(hit(seed,{crit_chance_bp:0}).state.draws,0,'no crit');
 eq(hit(seed).critical,false,'noncritical');
 const first=api.nextPrivateU32(seed).state;
 eq(hit(first,{blinded:true}).hit,false,'blind misses on zero');eq(hit(first,{blinded:true}).state.draws,2,'miss skips crit');
 const capped=hit(seed,{crit_chance_bp:90000,crit_multiplier_milli:9000});
 eq(capped.critical,true,'critical');eq(capped.multiplier_milli,1750,'multiplier cap');
 const noCrit=hit(api.nextPrivateU32(first).state,{crit_chance_bp:90000});
 eq(noCrit.critical,false,'chance cap at 3500, residue 7040');
 const proc={tick:30,hit:true,target_alive:true,status_eligible:true,element:'wood',last_success_tick:null};
 const status=(s,x={})=>api.planPrivateStatusRoll(r,s,{...proc,...x});
 eq(status(first).status_id,'STS_002','root candidate');
 for(const change of [{hit:false},{target_alive:false},{status_eligible:false},{element:null},{last_success_tick:1}]){
  const o=status(seed,change);eq(o.status_id,null,'ineligible status');eq(o.state.draws,0,'no draw');
 }
 eq(status(first,{last_success_tick:0}).status_id,'STS_002','exact gap');
 for(const rule of r.statusByElement)eq(status(first,{element:rule.element}).status_id,rule.status_id,'catalog mapping');
 for(const f of [()=>api.seedPrivateRng('0'.repeat(32)),()=>api.seedPrivateRng('A'.repeat(32)),()=>api.seedPrivateRng('abc'),
  ()=>api.nextPrivateU32({words:[1,2,3,4],draws:1000000}),()=>api.privateChanceBp(seed,10001),
  ()=>hit(seed,{crit_chance_bp:-1}),()=>status(seed,{element:'unknown'}),()=>status(seed,{last_success_tick:31})]){
   assert.throws(f,TypeError);n++;
 }
 // Independently expressed BigInt reference; 1000 public test seeds only.
 const mask=0xffffffffn,rot=(a,k)=>((a<<k)|(a>>(32n-k)))&mask;
 function ref(s){
  let [a,b,c,d]=s;const value=(rot((b*5n)&mask,7n)*9n)&mask,t=(b<<9n)&mask;
  c^=a;d^=b;b^=c;a^=d;c^=t;d=rot(d,11n);return {value:Number(value),words:[a,b,c,d]};
 }
 let random=0x1966f431;const rand=()=>random=(Math.imul(random,1664525)+1013904223)>>>0;
 let wordsChecked=0,hitRolls=0,crit=0,miss=0,procRolls=0;
 for(let i=0;i<1000;i++){
  const words=Array.from({length:4},rand),hex=words.map(w=>[0,8,16,24].map(k=>((w>>>k)&255).toString(16).padStart(2,'0')).join('')).join('');
  let s=api.seedPrivateRng(hex),b=words.map(BigInt);
  for(let j=0;j<32;j++){const x=api.nextPrivateU32(s),y=ref(b);assert.equal(x.value,y.value);assert.equal(JSON.stringify(x.state.words),JSON.stringify(y.words.map(Number)));s=x.state;b=y.words;wordsChecked++;}
  const obs={eligible:true,blinded:i%2===0,crit_chance_bp:500,crit_multiplier_milli:1500};
  const x=api.planPrivateHitRolls(r,s,obs),y=api.planPrivateHitRolls(r,api.seedPrivateRng(hex),obs);
  // Repeat the exact 32 raw draws to reconstruct the same pre-hit state.
  let replay=api.seedPrivateRng(hex);for(let j=0;j<32;j++)replay=api.nextPrivateU32(replay).state;
  assert.equal(JSON.stringify(x),JSON.stringify(api.planPrivateHitRolls(r,replay,obs)));
  assert.ok(x.state.draws>=32&&x.state.draws<=34);assert.ok(x.hit||!x.critical);
  if(x.hit){hitRolls++;if(x.critical)crit++;const p=status(x.state,{element:r.statusByElement[i%9].element});if(p.status_id)procRolls++;}
  else miss++;
  assert.ok(y.state.draws<=2);
 }
 assert.ok(crit>0&&miss>0&&procRolls>0);
 return {assertions:n,seeds:1000,raw_words:wordsChecked,hit_rolls:hitRolls,critical:crit,misses:miss,status_candidates:procRolls};
}
