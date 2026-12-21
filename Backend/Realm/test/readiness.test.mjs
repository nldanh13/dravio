import { test } from 'node:test';
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import pg from 'pg';
import { compatible, minimumVersion } from '../version.mjs';
import { ambientFlights } from '../ambient.mjs';
import { ensureAccounts, provision, leaseRealm } from '../accounts.mjs';
import { ensureFtue, observeFtue, ftueSummary } from '../ftue.mjs';
import { mergeReadiness } from '../inspect.mjs';

test('legacy and current realm clients coexist; an invalid or unsupported wire fails closed', () => {
  for (const value of [undefined,1,2]) assert.equal(compatible(value),true);
  for (const value of [null,0,'2',3,2.1,{},[]]) assert.equal(compatible(value),false);
  assert.equal(compatible(undefined,2),false);
  assert.equal(compatible(1,2),false);
  assert.equal(compatible(2,2),true);
  assert.equal(minimumVersion('2'),2);
  assert.throws(()=>minimumVersion('3'));
});
test('cosmetic NPC patrols stay bounded, explicit and deterministic', () => {
  const focus={x:1,y:4};
  const rows=ambientFlights(focus,1800000000,1);
  assert.ok(rows.length>0);
  assert.deepEqual(rows,ambientFlights(focus,1800000000,1));
  assert.ok(rows.every(r=>r.npc===true && r.name==='NPC' && !('id' in r) && !('stock' in r)));
  assert.deepEqual(ambientFlights(focus,1800000000,8),[]);
  for(const x of [0,8,16,24,31]) for(const y of [0,8,16,23])
    assert.ok(ambientFlights({x,y},1800000000,0).length<=8);
});

const connectionString=process.env.DRAVIO_TEST_DATABASE_URL;
test('merge inspection is read-only; FTUE counts first observations and deduplicates; expired and stale host excluded',
  {skip:!connectionString,timeout:15000},async t=>{
    const schema='ready_'+randomUUID().replaceAll('-','');
    const admin=new pg.Pool({connectionString});
    await admin.query('CREATE SCHEMA '+schema);
    const pool=new pg.Pool({connectionString,options:'-c search_path='+schema});
    let lease;
    t.after(async()=>{
      await lease?.release();
      await pool.end();
      await admin.query('DROP SCHEMA '+schema+' CASCADE');
      await admin.end();
    });
    await ensureAccounts(pool,'s1',5000);
    await ensureAccounts(pool,'s2',5000);
    const a=await provision(pool,'s1'), b=await provision(pool,'s1'), c=await provision(pool,'s2');
    lease=await leaseRealm(pool,'s1',assert.fail);
    const report=await mergeReadiness(pool,'s1','s2');
    assert.equal(report.combinedAccounts,3);
    assert.equal(report.remainingCapacity,4997);
    assert.equal(report.canExecute,false);
    await assert.rejects(mergeReadiness(pool,'s1','s1'),/Invalid/);
    await assert.rejects(mergeReadiness(pool,'s1','missing'),/Unknown/);
    await pool.query('CREATE TABLE dravio_guilds(realm_id text,name_key text)');
    await pool.query("INSERT INTO dravio_guilds VALUES ('s1','same'),('s2','same')");
    assert.equal((await mergeReadiness(pool,'s1','s2')).nameConflicts,1);
    await ensureFtue(pool);
    const blank={newTutorial:true,intro:false,hatch:false,harvest:false,tutorial:false,hq3:false,coreTended:false};
    const see=(account,state,fence=lease.fence)=>observeFtue(pool,'s1',fence,account.accountId,state);
    await see(a,blank);
    await see(a,{...blank,newTutorial:false,intro:true,hatch:true});
    await see(a,{...blank,newTutorial:false,intro:true,hatch:true});
    await see(b,{...blank,newTutorial:false,intro:true,tutorial:true});
    await see(c,blank,randomUUID());
    assert.equal((await ftueSummary(pool,'s1')).opened,0);
    await pool.query("UPDATE dravio_ftue SET first_at=now()-interval '31 minutes'");
    await see(a,{...blank,harvest:true,hq3:true});
    assert.deepEqual(await ftueSummary(pool,'s1'),{opened:1,intro:1,hatch:1,harvest:0,tutorial:0,hq3:0,coreTended:0});
    assert.equal((await pool.query('SELECT count(*)::int AS n FROM dravio_ftue')).rows[0].n,2);
    assert.equal((await pool.query('SELECT count(*)::int AS n FROM dravio_profiles')).rows[0].n,3);
  });
