// Local fake accounts ONLY. Password login here exercises Supabase Auth itself,
// not a proposed production login method for Wings to Light.
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { randomUUID,randomBytes } from 'node:crypto';
import assert from 'node:assert/strict';
import { localAuthConfig,authCall,verifyLocalAccessToken } from '../lib/local-auth.mjs';
import { openingWallet } from '../lib/opening-wallet.mjs';
const exec=promisify(execFile);
const info=JSON.parse((await exec('supabase',['status','--output','json'],{timeout:30000})).stdout);
const config=localAuthConfig(info),db=new URL(info.DB_URL);
assert.ok(['postgres:','postgresql:'].includes(db.protocol));
assert.ok(['localhost','127.0.0.1','[::1]'].includes(db.hostname));
assert.equal(db.pathname,'/postgres');assert.equal(decodeURIComponent(db.username),'postgres');assert.equal(db.search,'');
const env={...process.env};
for(const k of Object.keys(env))if(k.startsWith('PG'))delete env[k];
Object.assign(env,{PGHOST:db.hostname.replace(/^\[|\]$/g,''),PGPORT:db.port,PGDATABASE:'postgres',PGUSER:'postgres',
  PGPASSWORD:decodeURIComponent(db.password),PGSSLMODE:'disable',PGCONNECT_TIMEOUT:'5',PGAPPNAME:'wings_auth_fixture'});
const sql=async s=>(await exec('psql',['-X','-qAt','-v','ON_ERROR_STOP=1','-c',s],{env,timeout:90000})).stdout.trim();
const quote=s=>"'"+s.replaceAll("'","''")+"'";
const email='vs1-'+randomUUID()+'@example.invalid', password=randomBytes(24).toString('base64url')+'Aa1!';
const creds={email,password};
const signup=await authCall(config,'/signup',{body:creds});
assert.ok(signup.access_token,'local email confirmation must be disabled for disposable test');
const a=await verifyLocalAccessToken(config,signup.access_token);
const login=await authCall(config,'/token?grant_type=password',{body:creds});
const b=await verifyLocalAccessToken(config,login.access_token);
assert.equal(a.uid,b.uid);assert.notEqual(a.sessionId,b.sessionId);
const bad=login.access_token.split('.');
bad[2]=(bad[2][0]==='A'?'B':'A')+bad[2].slice(1);
await assert.rejects(()=>verifyLocalAccessToken(config,bad.join('.')));
await assert.rejects(()=>verifyLocalAccessToken(config,'fake'));
const uid=quote(a.uid),sidA=quote(a.sessionId),sidB=quote(b.sessionId);
await sql('begin;insert into game.accounts(uid) values('+uid+');select game.initialize_wallet('+uid+','+quote(randomUUID())+',1,'+quote(JSON.stringify(openingWallet()))+'::jsonb);commit;');
const bind=async sid=>JSON.parse(await sql('select game.bind_session('+uid+','+sid+",clock_timestamp()+interval '1 hour')"));
assert.equal((await bind(sidA)).session_epoch,1);
assert.deepEqual(await bind(sidB),{status:'takeover_required',expected_previous_epoch:1});
const request=quote(randomUUID());
const take=()=>sql('select game.takeover_session('+uid+','+sidB+','+request+",1,true,1,clock_timestamp()+interval '1 hour')");
let i=0;const receipts=[];
await Promise.all(Array.from({length:10},async()=>{while(i<100){i++;receipts.push(JSON.parse(await take()));}}));
assert.equal(receipts.length,100);
for(const receipt of receipts){assert.equal(receipt.session_epoch,2);assert.deepEqual(receipt,receipts[0]);}
await assert.rejects(()=>sql('select game.require_session('+uid+','+sidA+',1)'),/SESSION_REPLACED/);
await sql('select game.require_session('+uid+','+sidB+',2)');
assert.equal(await sql('select count(*) from game.request_registry where uid='+uid+" and endpoint='session.takeover'"),'1');
await authCall(config,'/logout?scope=local',{token:login.access_token});
await assert.rejects(()=>sql('select game.require_session('+uid+','+sidB+',2)'),/Invalid auth binding/);
console.log(JSON.stringify({status:'PASS',real_local_auth:true,two_sessions:true,tampered_token:'denied',takeover_retries:100,epoch:2,old_session:'denied',logged_out_session:'denied',limits:'Disposable email/password fixture; not Google/anonymous/region/legal/production policy evidence'}));
