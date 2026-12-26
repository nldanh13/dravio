import {test} from 'node:test';
import assert from 'node:assert/strict';
import {execFileSync} from 'node:child_process';
import {resolve} from 'node:path';

test('play-prompt launches campaign with operator endpoints, never inherited credential or DB secret',()=>{
  const keys=['WINGS_REALTIME_TOKEN','DATABASE_URL','REDIS_URL','WINGS_LOCAL_PG',
    'WINGS_LOCAL_REDIS','WINGS_EDITOR_MODE','WINGS_EDITOR_CONNECTION'];
  const env={...process.env,...Object.fromEntries(keys.map(k=>[k,'synthetic-test-value']))};
  const script='console.log(JSON.stringify({url:process.env.WINGS_REALTIME_URL,social:process.env.WINGS_REALM_SOCIAL_URL,clean:'+
    JSON.stringify(keys)+'.every(k=>!(k in process.env))}))';
  const result=JSON.parse(execFileSync(process.execPath,[
    resolve(import.meta.dirname,'../local.mjs'),'play-prompt',process.execPath,'-e',script
  ],{env,encoding:'utf8'}));
  assert.deepEqual(result,{url:'http://127.0.0.1:2567/',social:'ws://127.0.0.1:2568/',clean:true});
});
