// Sequential offline reference only; actual DB constraints/concurrency/auth are VS1.
import assert from 'node:assert/strict';
import {loadCatalog} from '../resolve-implementation.mjs';
const steps=loadCatalog('tutorial_steps').data.filter(x=>x.section==='mandatory');
const initial=()=>({uid:'u',epoch:1,revision:0,verifiedRegion:false,completed:[],food:500,egg:null,job:null,dragon:null,farm:null,leader:null,introAt:null,receipts:new Map()});
const canonical=x=>JSON.stringify([x.endpoint,x.payload,x.revision]);
function command(s,x,now){
 if(x.uid!==s.uid||x.epoch!==s.epoch)return 'SESSION_REPLACED';
 const key=canonical(x),prior=s.receipts.get(x.id);
 if(prior)return prior.key===key?prior.receipt:'REQUEST_CONFLICT';
 const next=steps[s.completed.length],k=x.endpoint,p=x.payload;
 if(!next||next.structured.action!==k)return 'REQ_MISSING';
 if(x.revision!==s.revision)return 'VERSION_MISMATCH';
 switch(k){
 case 'region.profile_confirm':if(!s.verifiedRegion)return 'REGION_LOCKED';s.introAt=now;break;
 case 'intro.complete_or_skip':if(now<s.introAt+(p.mode==='skip'?3:15))return 'NOT_READY';break;
 case 'leader.create':if(!['m','f'].includes(p.template)||[...p.name].length<3||[...p.name].length>16)return 'NAME_REJECTED';s.leader={...p};break;
 case 'tutorial.find_egg':s.egg='starter-egg';break;
 case 'tutorial.place_egg':if(p.egg_id!==s.egg||p.nest_id!=='owned-nest')return 'NOT_OWNED';s.job={id:'starter-job',due:now+7};break;
 case 'tutorial.hatch_complete':if(p.job_id!==s.job.id)return 'NOT_OWNED';if(now<s.job.due)return 'NOT_READY';s.dragon??={id:'starter-dragon',species:'DRG_001',age:'baby',level:1};s.egg=null;break;
 case 'tutorial.dragon_seen':if(p.dragon_id!==s.dragon.id)return 'NOT_OWNED';break;
 case 'tutorial.build_farm':s.farm={id:'starter-farm',buffer:200};break;
 case 'building.collect':if(p.building_id!==s.farm.id)return 'NOT_OWNED';if(s.farm.buffer<200)return 'NOT_READY';s.farm.buffer-=200;s.food+=200;break;
 case 'tutorial.feed':if(p.dragon_id!==s.dragon.id)return 'NOT_OWNED';if(s.food<50)return 'INSUFFICIENT_FOOD';s.food-=50;s.dragon.level=2;break;
 case 'tutorial.complete':break;
 default:throw Error('missing mapping');
 }
 s.completed.push(next.id);s.revision++;
 const receipt=Object.freeze({step:next.id,revision:s.revision,food:s.food,dragon:s.dragon?.id??null});
 s.receipts.set(x.id,{key,receipt});return receipt;
}
const s=initial();let now=0,checks=0;
const eq=(a,b,m)=>{assert.deepEqual(a,b,m);checks++;};
const request=(endpoint,payload={},id='r'+s.revision)=>({uid:s.uid,epoch:s.epoch,id,endpoint,payload,revision:s.revision});
const run=(endpoint,payload={})=>{const q=request(endpoint,payload),receipt=command(s,q,now);assert.equal(typeof receipt,'object',endpoint);eq(command(s,q,now+100),receipt,'exact retry');return receipt;};
eq(command(s,request('tutorial.find_egg'),now),'REQ_MISSING');
eq(command(s,request('region.profile_confirm'),now),'REGION_LOCKED');
s.verifiedRegion=true;run('region.profile_confirm');
eq(command(s,request('intro.complete_or_skip',{mode:'skip'}),2),'NOT_READY');now=3;run('intro.complete_or_skip',{mode:'skip'});
run('leader.create',{name:'Moc Long',template:'m'});run('tutorial.find_egg');
eq(command(s,request('tutorial.place_egg',{egg_id:'foreign',nest_id:'owned-nest'}),now),'NOT_OWNED');
run('tutorial.place_egg',{egg_id:'starter-egg',nest_id:'owned-nest'});
eq(command(s,request('tutorial.hatch_complete',{job_id:'starter-job'}),9),'NOT_READY');
now=10;run('tutorial.hatch_complete',{job_id:'starter-job'});
eq(command(s,request('tutorial.hatch_complete',{job_id:'starter-job'}),now),'REQ_MISSING');
run('tutorial.dragon_seen',{dragon_id:'starter-dragon'});run('tutorial.build_farm');
s.farm.buffer+=10;run('building.collect',{building_id:'starter-farm'});eq(s.food,700);eq(s.farm.buffer,10);
run('tutorial.feed',{dragon_id:'starter-dragon'});eq(s.food,650);eq(s.dragon.level,2);eq(s.dragon.age,'baby');
run('tutorial.complete');eq(s.completed,steps.map(x=>x.id));eq(s.revision,11);
eq(command(s,request('tutorial.feed',{dragon_id:'starter-dragon'}),now),'REQ_MISSING');eq(s.food,650);
const old={uid:'u',epoch:1,id:'r9',endpoint:'tutorial.feed',payload:{dragon_id:'starter-dragon'},revision:9};
eq(command(s,{...old,payload:{dragon_id:'other'}},now),'REQUEST_CONFLICT');
s.epoch=2;eq(command(s,old,now),'SESSION_REPLACED');eq(command(s,{...old,epoch:2},now).food,650);
eq(command(s,{...old,uid:'foreign',epoch:2},now),'SESSION_REPLACED');
console.log(JSON.stringify({status:'sequential_reference_only',steps:s.completed.length,checks,food:s.food,dragon:s.dragon,limitations:'No provider, DB, scheduler, concurrency or actual runtime. Terminal rejects and receipt registry require VS1 review.'}));
