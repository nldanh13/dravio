import {test} from 'node:test';
import assert from 'node:assert/strict';
import {execFileSync} from 'node:child_process';
import {resolve} from 'node:path';

test('play-prompt launches campaign with operator endpoints, never inherited credential or DB secret',()=>{
  const keys=['DRAVIO_REALTIME_TOKEN','DATABASE_URL','REDIS_URL','DRAVIO_LOCAL_PG',
    'DRAVIO_LOCAL_REDIS','DRAVIO_EDITOR_MODE','DRAVIO_EDITOR_CONNECTION'];
  const env={...process.env,...Object.fromEntries(keys.map(k=>[k,'synthetic-test-value']))};
  const script='console.log(JSON.stringify({url:process.env.DRAVIO_REALTIME_URL,social:process.env.DRAVIO_REALM_SOCIAL_URL,clean:'+
    JSON.stringify(keys)+'.every(k=>!(k in process.env))}))';
  const result=JSON.parse(execFileSync(process.execPath,[
    resolve(import.meta.dirname,'../local.mjs'),'play-prompt',process.execPath,'-e',script
  ],{env,encoding:'utf8'}));
  assert.deepEqual(result,{url:'http://127.0.0.1:2567/',social:'ws://127.0.0.1:2568/',clean:true});
});
