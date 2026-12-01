// Fixed local-only fixture operations: never expose clock controls as RPCs.
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { basename, dirname } from 'node:path';
export function fixtureClock(config,statusFile,userId) {
  assert.ok(basename(dirname(statusFile)).startsWith('dravio-replay-'),'Disposable replay directory required');
  assert.match(userId,/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i);
  assert.ok(['http://127.0.0.1:54321','http://localhost:54321'].includes(config.API_URL),'Local Auth required');
  const db=new URL(config.DB_URL);
  assert.ok(['postgres:','postgresql:'].includes(db.protocol)&&['127.0.0.1','localhost'].includes(db.hostname)&&db.port==='54322'&&db.username==='postgres'&&db.pathname==='/postgres'&&!db.search&&!db.hash,'Refusing non-local database');
  const run=(body)=>{
    const sql=`do $$
declare uid uuid:='${userId}'; n integer;
begin
 if not exists(select 1 from auth.users where id=uid and email like 'dravio-local-%@example.com') then
   raise exception 'not a disposable test account';
 end if;
 ${body}
end $$;`;
    const result=spawnSync('psql',['--no-psqlrc','--no-password','-h','127.0.0.1','-p','54322','-U','postgres','-d','postgres','-v','ON_ERROR_STOP=1','-q'],{
      input:sql,encoding:'utf8',timeout:15000,env:{PATH:process.env.PATH,PGPASSWORD:decodeURIComponent(db.password),PGCONNECT_TIMEOUT:'5',PGSSLMODE:'disable'}
    });
    if(result.status!==0)throw Error('Local fixture timestamp update failed: '+(result.error?.code??'SQL error'));
  };
  return {
    starterReady(){
      run(`update dravio_private.online_starter_egg set bought_at=clock_timestamp()-interval '6 minutes',ready_at=clock_timestamp()-interval '1 minute' where user_id=uid and claimed_at is null;
      get diagnostics n=row_count; if n<>1 then raise exception 'expected one starter egg'; end if;`);
    },
    adultsAndProduction(){
      run(`update dravio_private.online_dragon set hatched_at=clock_timestamp()-interval '3 hours' where user_id=uid and species_id in ('emberling','sprout');
      get diagnostics n=row_count; if n<>2 then raise exception 'expected two founders'; end if;
      update dravio_private.idle_habitat set settled_ms=floor(extract(epoch from clock_timestamp())*1000)::bigint-7200000 where user_id=uid and habitat_id='starter-pilot' and rate_micro_per_sec=52000;
      get diagnostics n=row_count; if n<>1 then raise exception 'expected active 52k production'; end if;`);
    },
    breedReady(){
      run(`update dravio_private.online_breed_egg set started_at=clock_timestamp()-interval '1 hour',ready_at=clock_timestamp()-interval '1 minute' where user_id=uid and claimed_at is null;
      get diagnostics n=row_count; if n<>1 then raise exception 'expected one breed egg'; end if;`);
    }
  };
}
