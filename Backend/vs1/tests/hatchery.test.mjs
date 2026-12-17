import test from 'node:test';
import assert from 'node:assert/strict';
import {randomUUID} from 'node:crypto';
import {hatcheryInstalled} from '../lib/hatchery-inspection.mjs';
import {startLoopbackHttp} from '../lib/loopback-http.mjs';
import {localCommandSql} from './local-http-fixture.mjs';

const identity={uid:randomUUID(),sessionId:randomUUID()};
const query={session_epoch:1,config_version:1,payload:{egg_id:'egg-1'}};
const start={...query,request_id:randomUUID(),payload:{...query.payload,slot_id:'nest-1',preview_id:'ticket'}};
const claim={...query,request_id:randomUUID(),payload:{job_id:'job-1'}};
const cases=[['egg.hatch_preview',query],['egg.hatch_start',start],['egg.hatch_claim',claim]];
const raw=body=>Buffer.from(JSON.stringify(body));
const plan=(ep,body,supportsHatch=true)=>localCommandSql(identity,ep,raw(body),{supportsHatch});

test('legacy stacks and partial installations keep founder feeding and no hatch routes',async()=>{
 assert.equal(await hatcheryInstalled(undefined),false);
 for(const records of [['f'],['t','f'],['t','t','f'],['t','t','t']]){
  let index=0;
  assert.equal(await hatcheryInstalled(async()=>records[index++]),records.every(value=>value==='t'));
  assert.equal(index,records.length);
 }
 const feed={...claim,payload:{dragon_id:'founder',food_qty:1}};
 assert.match(plan('dragon.feed',feed,false).statement,/^select game\.run_local_manual_feed\(/);
 assert.match(plan('dragon.feed',feed).statement,/^select game\.p1_action\(/);
 const server=await startLoopbackHttp({});
 try{
  for(const [endpoint] of cases){
   const r=await fetch(server.base+'/'+endpoint,{method:'POST'});
   assert.equal(r.status,404);
   assert.deepEqual(await r.json(),{error:'FIXTURE_ROUTE_DISABLED'});
  }
 }finally{await server.close();}
});

test('reward hatches use the closed slice wire, server identity and exact request receipts',()=>{
 for(const [endpoint,command] of cases){
  const {statement,validate}=plan(endpoint,command);
  assert.match(statement,/^select game\.p1_action\(/);
  assert.ok(statement.includes(identity.uid)&&statement.includes(identity.sessionId));
  for(const extra of [{uid:identity.uid},{duration_seconds:0},{species_id:'DRG_001'},{ready_at:'now'}])
   assert.throws(()=>plan(endpoint,{...command,payload:{...command.payload,...extra}}),TypeError);
  const rejection={status:'rejected',revision:1,server_time:'2026-01-01T01:02:03Z',error_params:{},error_code:'NOT_OWNED'};
  if(command.request_id)rejection.request_id=command.request_id;
  assert.equal(validate(raw(rejection)).error_code,'NOT_OWNED');
  assert.throws(()=>validate(raw({...rejection,error_code:'INVALID_REQUEST'})),TypeError);
  assert.throws(()=>validate(raw({...rejection,request_id:randomUUID()})));
 }
 assert.throws(()=>plan('egg.hatch_preview',{...query,request_id:randomUUID()}),TypeError);
 assert.throws(()=>plan('egg.hatch_start',{...start,payload:query.payload}),TypeError);
 assert.throws(()=>plan('egg.hatch_claim',{...claim,payload:query.payload}),TypeError);
});
