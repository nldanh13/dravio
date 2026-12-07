// Offline reference acceptance fixtures for the four proposed P1 actions.
// Not an API implementation; no provider, DB, actual token generator or runtime permissions.
import assert from 'node:assert/strict';
import {loadCatalog} from '../resolve-implementation.mjs';
const rules=loadCatalog('skill_learning_rules').data;
let checks=0;const eq=(a,b,m)=>{assert.deepEqual(a,b,m);checks++;};
const initial=()=>({uid:'u',epoch:2,revision:7,config:1,gold:100,food:20,stack:3,job:{id:'j',uid:'u',status:'started',paid:{gold:11,food:5},reserved:{},remaining:95},dragon:{id:'d',uid:'u',level:10,active:true,idle:true,learned:['s1','s2','s3'],equipped:['s1'],templates:{},cooldowns:{s1:20}},preview:null,receipts:{}});
const preview=(s,action,p,now)=>({uid:s.uid,epoch:s.epoch,config:s.config,revision:s.revision,action,p:structuredClone(p),expires:now+120,used:false});
const canon=v=>JSON.stringify(v,Object.keys(v).sort()); // fixture payloads only; not general canonical JSON
function usePreview(s,t,action,p,now){
 return !!t&&!t.used&&t.uid===s.uid&&t.epoch===s.epoch&&t.config===s.config&&t.revision===s.revision&&t.action===action&&canon(t.p)===canon(p)&&now<t.expires;
}
function cancel(s,t,p,now){
 if(!usePreview(s,t,'cancel',p,now)||s.job.uid!==s.uid||s.job.id!==p.job_id||!['started','queued'].includes(s.job.status))return false;
 if(s.job.status==='started')for(const k of ['gold','food'])s[k]+=Math.floor((s.job.paid[k]??0)*.5);
 else s.job.reserved={}; // reservations are not a second credit
 s.job.status='cancelled';t.used=true;s.revision++;return true;
}
function speed(s,t,p,now){
 if(!usePreview(s,t,'use',p,now)||p.target_id!==s.job.id||s.job.uid!==s.uid||s.job.status!=='started'||p.item_id!=='ITM_002'||!Number.isSafeInteger(p.quantity)||p.quantity<1||p.quantity>s.stack||s.job.remaining<=0)return false;
 const used=Math.min(p.quantity,Math.ceil(s.job.remaining/60));s.stack-=used;s.job.remaining=Math.max(0,s.job.remaining-used*60);t.used=true;s.revision++;return true;
}
function template(s,op,p,requestId,rev){
 const key=JSON.stringify([op,p,rev]);if(s.receipts[requestId])return s.receipts[requestId]===key?'retry':'conflict';
 if(rev!==s.revision||p.dragon_id!==s.dragon.id||s.dragon.uid!==s.uid||!s.dragon.active||!s.dragon.idle||!rules.manual_slot_presets.includes(p.template))return false;
 const ids=op==='save'?p.skill_ids:s.dragon.templates[p.template];const cap=rules.slot_unlocks.filter(x=>x[0]<=s.dragon.level).at(-1)[1];
 if(!Array.isArray(ids)||ids.length>cap||new Set(ids).size!==ids.length||ids.some(id=>!s.dragon.learned.includes(id)))return false;
 if(op==='save')s.dragon.templates[p.template]=[...ids];else s.dragon.equipped=[...ids];
 s.receipts[requestId]=key;s.revision++;return true;
}
let s=initial(),p={job_id:'j'},t=preview(s,'cancel',p,0);
eq(s.gold,100,'preview read only');eq(cancel(s,t,p,119),true);eq([s.gold,s.food],[105,22],'floor original paid');eq(cancel(s,t,p,119),false,'single use');eq([s.gold,s.food],[105,22]);
s=initial();s.job.status='queued';s.job.reserved={gold:11};t=preview(s,'cancel',p,0);eq(cancel(s,t,p,1),true);eq(s.gold,100,'release only');eq(s.job.reserved,{});
for(const change of [x=>x.uid='other',x=>x.epoch++,x=>x.config++,x=>x.revision++,x=>x.job.status='finished']){s=initial();t=preview(s,'cancel',p,0);change(s);eq(cancel(s,t,p,1),false);eq(s.gold,100);}
s=initial();t=preview(s,'cancel',p,0);eq(cancel(s,t,p,120),false,'expiry boundary');
const item={item_id:'ITM_002',target_id:'j',quantity:3};t=preview(s,'use',item,0);eq(speed(s,t,{...item,quantity:2},1),false,'bound quantity');eq(speed(s,t,item,1),true);eq([s.stack,s.job.remaining],[1,0],'do not spend extra units');eq(speed(s,t,item,1),false);
s=initial();const save={dragon_id:'d',template:'work',skill_ids:['s2','s3']},apply={dragon_id:'d',template:'work'};
eq(template(s,'save',save,'a',7),true);eq(s.dragon.equipped,['s1'],'save does not apply');eq(template(s,'save',save,'a',7),'retry');eq(template(s,'save',{...save,skill_ids:['s1']},'a',7),'conflict');
eq(template(s,'apply',apply,'b',8),true);eq(s.dragon.equipped,['s2','s3']);eq(s.dragon.cooldowns,{s1:20},'keep cooldown');eq(template(s,'apply',apply,'b',8),'retry');
for(const bad of [['s2','s2'],['unknown'],['s1','s2','s3','s4']])eq(template(s,'save',{...save,skill_ids:bad},'c',9),false);
s.dragon.idle=false;eq(template(s,'apply',apply,'c',9),false);s.dragon.idle=true;s.dragon.active=false;eq(template(s,'apply',apply,'c',9),false);
eq(s.revision,9,'rejections no mutation');eq(s.gold,100,'templates no cost');
console.log(JSON.stringify({status:'offline_reference_only',checks,actions:4,production_allowed:false,limitations:'No auth/DB/concurrency, no real request or preview token; proposed semantics only.'}));
