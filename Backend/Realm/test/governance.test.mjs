import test from 'node:test';
import assert from 'node:assert/strict';
import {randomUUID} from 'node:crypto';
import pg from 'pg';
import {createClient} from 'redis';
import {ensureAccounts,leaseRealm,provision} from '../accounts.mjs';
import {createAllianceService} from '../alliance.mjs';

const connectionString=process.env.DRAVIO_TEST_DATABASE_URL, redisUrl=process.env.DRAVIO_TEST_REDIS_URL;
const request=(op,fields={})=>({op,requestId:randomUUID().replaceAll('-',''),...fields});
const kick=id=>request('kick',{id,confirmed:true});
const code=expected=>e=>e.publicCode===expected;

test('closed governance atomically enforces ranks, rolling quotas, replay, leadership and lifecycle',
  {skip:!connectionString||!redisUrl,timeout:45000},async t=>{
    const schema='gov'+randomUUID().replaceAll('-','');
    const admin=new pg.Pool({connectionString});
    await admin.query('CREATE SCHEMA '+schema);
    const pool=new pg.Pool({connectionString,options:'-c search_path='+schema});
    const redis=createClient({url:redisUrl});
    const services=[],leases=[];
    t.after(async()=>{
      await Promise.all(services.map(s=>s.close()));
      await Promise.all(leases.map(l=>l.release()));
      if(redis.isOpen)redis.destroy();
      await pool.end();
      await admin.query('DROP SCHEMA '+schema+' CASCADE');
      await admin.end();
    });
    await redis.connect();
    const profiles=new Map(), profile=id=>profiles.get(id);
    async function launch(realmId,governance){
      await ensureAccounts(pool,realmId,5000);
      const lease=await leaseRealm(pool,realmId,assert.fail);
      leases.push(lease);
      const args={pool,redis,realmId,profile,notify:()=>{},fence:lease.fence,governance};
      const service=await createAllianceService(args);
      services.push(service);
      return {...service,args};
    }
    async function account(realmId,n){
      const {accountId}=await provision(pool,realmId);
      profiles.set(accountId,{name:'Đảo '+n,hq:5,power:240});
      return accountId;
    }
    const realm=schema,legacyRealm=schema+'b';
    const legacy=await launch(legacyRealm,false);
    const stranger=await account(legacyRealm,99);
    await legacy.action(stranger,{op:'create',name:'Bình Minh'});
    assert.equal((await legacy.snapshot(stranger)).governance,undefined);
    await assert.rejects(legacy.action(stranger,request('disband',{confirmed:true})),/chưa được bật/);
    await assert.rejects(createAllianceService({...legacy.args,governance:true}),/requires a new realm/);

    const svc=await launch(realm,true), {action,snapshot}=svc;
    const ids=await Promise.all(Array.from({length:30},(_,i)=>account(realm,i)));
    const [leader,...others]=ids, officers=others.slice(0,4), targets=others.slice(4);
    await action(leader,{op:'create',name:'Bình Minh'});
    const gid=(await snapshot(leader)).guildId;
    await Promise.all(others.map(id=>action(id,{op:'join',id:gid})));
    assert.equal((await snapshot(leader)).governance.rank,5);
    assert.equal((await snapshot(targets[0])).governance.rank,1);
    await assert.rejects(createAllianceService({...svc.args,governance:false}),/cannot fall back/);
    await assert.rejects(action(leader,{op:'leave'}),/chuyển quyền/);
    await assert.rejects(action(targets[0],request('set_rank',{id:officers[0],rank:4})),code('ERR_ALLIANCE_PERMISSION'));
    for(const id of officers)await action(leader,request('set_rank',{id,rank:4}));
    await assert.rejects(action(officers[0],kick(targets[0])),code('ERR_PROBATION_ACTIVE'));
    await assert.rejects(action(leader,{...kick(targets[0]),rank:5}),code('ERR_ALLIANCE_PERMISSION'));
    await assert.rejects(action(targets[0],{op:'rally'}),/quyền phát động/);
    await action(leader,request('set_mask',{id:officers[0],mask:0}));
    await assert.rejects(action(officers[0],{op:'rally'}),/quyền phát động/);
    await action(leader,request('set_mask',{id:officers[0],mask:3}));
    await pool.query("UPDATE dravio_members SET promoted_at=now()-interval '49 hours' WHERE realm_id=$1 AND rank=4",[realm]);
    await assert.rejects(action(officers[0],kick(officers[1])),code('ERR_ALLIANCE_PERMISSION'));

    const commands=targets.slice(0,20).map(kick);
    const first=await Promise.allSettled(commands.slice(0,5).map(cmd=>action(officers[0],cmd)));
    assert.equal(first.filter(x=>x.status==='fulfilled').length,3);
    assert.ok(first.filter(x=>x.status==='rejected').every(x=>x.reason.publicCode==='ERR_DAILY_KICK_QUOTA'));
    const succeeded=commands[first.findIndex(x=>x.status==='fulfilled')];
    await action(officers[0],succeeded); // exact retry, no additional kick
    await assert.rejects(action(officers[0],{...succeeded,id:targets[23]}),code('ERR_REQUEST_CONFLICT'));
    const remaining=await Promise.allSettled(commands.slice(5).map((cmd,i)=>action(officers[1+Math.floor(i/5)],cmd)));
    assert.equal(remaining.filter(x=>x.status==='fulfilled').length,7);
    assert.ok(remaining.filter(x=>x.status==='rejected').every(x=>x.reason.publicCode==='ERR_DAILY_KICK_QUOTA'));
    let s=await snapshot(leader);
    assert.equal(s.members.length,20);
    assert.equal(s.governance.guildKicksLeft,0);
    assert.equal((await snapshot(officers[0])).governance.kicksLeft,0);
    assert.equal((await snapshot(targets[24])).governanceAudit.length,0);
    assert.ok((await snapshot(officers[0])).governanceAudit.some(x=>x.action==='kick'));
    const counts=await pool.query("SELECT actor_id,count(*)::int AS n FROM dravio_gov_audit WHERE realm_id=$1 AND action='kick' AND detail=4 GROUP BY actor_id",[realm]);
    assert.equal(counts.rows.reduce((sum,x)=>sum+x.n,0),10);
    assert.ok(counts.rows.every(x=>x.n<=3));
    await assert.rejects(action(succeeded.id,{op:'join',id:gid}),/24 giờ/);
    await action(leader,kick(targets[24])); // R5 exempt
    assert.equal((await snapshot(leader)).governance.guildKicksLeft,0);
    await action(leader,{op:'rally'});
    const raid=(await snapshot(leader)).rally;
    await action(officers[0],{op:'support',id:raid.id});
    await pool.query("UPDATE dravio_rallies SET ends_at=now()-interval '1 second' WHERE realm_id=$1 AND raid_id=$2",[realm,raid.id]);
    await action(leader,{op:'resolve',id:raid.id});

    const restarted=await createAllianceService(svc.args);
    services.push(restarted);
    await restarted.action(officers[0],succeeded);
    assert.equal((await restarted.snapshot(leader)).members.length,19);
    assert.equal((await restarted.snapshot(officers[0])).governance.kicksLeft,0);
    await pool.query("UPDATE dravio_gov_audit SET at=now()-interval '25 hours' WHERE realm_id=$1 AND actor_id=$2 AND action='kick'",[realm,officers[0]]);
    await restarted.action(officers[0],kick(targets[23]));
    assert.equal((await restarted.snapshot(officers[0])).governance.kicksLeft,2);
    await assert.rejects(action(leader,request('transfer',{id:officers[0],confirmed:true})),code('ERR_ALLIANCE_PERMISSION'));
    await pool.query("UPDATE dravio_members SET joined_at=now()-interval '8 days' WHERE realm_id=$1 AND rank=4",[realm]);
    const transfers=await Promise.allSettled(officers.slice(1,3).map(id=>action(leader,request('transfer',{id,confirmed:true}))));
    assert.equal(transfers.filter(x=>x.status==='fulfilled').length,1);
    const newLeader=officers[1+transfers.findIndex(x=>x.status==='fulfilled')];
    assert.equal((await snapshot(newLeader)).governance.rank,5);
    assert.equal((await snapshot(leader)).governance.rank,4);
    assert.equal((await snapshot(newLeader)).members.filter(x=>x.rank===5).length,1);

    const age=async(id,interval)=>pool.query('UPDATE dravio_gov_presence SET seen_at=now()-$3::interval WHERE realm_id=$1 AND account_id=$2',[realm,id,interval]);
    await age(newLeader,'5 days 1 hour');
    assert.equal((await snapshot(officers[0])).governance.leaderAway,true);
    await svc.governanceTick();
    assert.equal((await snapshot(newLeader)).governance.rank,5);
    await age(newLeader,'7 days 1 hour');
    await svc.observe(newLeader,240);
    await svc.governanceTick();
    assert.equal((await snapshot(newLeader)).governance.rank,5);
    // Officer 0 has a resolved raid since joining and is active.
    await pool.query("UPDATE dravio_gov_presence SET seen_at=now()-interval '8 days' WHERE realm_id=$1",[realm]);
    await svc.observe(officers[0],240);
    await svc.observe(officers[3],240);
    await Promise.all([svc.governanceTick(),restarted.governanceTick()]);
    const successor=officers[0];
    assert.equal((await snapshot(successor)).governance.rank,5);
    assert.equal((await pool.query("SELECT 1 FROM dravio_gov_audit WHERE realm_id=$1 AND action='auto_successor'",[realm])).rowCount,1);
    await pool.query("UPDATE dravio_gov_presence SET seen_at=now()-interval '31 days' WHERE realm_id=$1",[realm]);
    await svc.governanceTick();
    assert.equal((await snapshot(successor)).governance.dormant,true);
    const outsider=await account(realm,100);
    assert.deepEqual((await snapshot(outsider)).guilds,[]);
    await svc.observe(successor,240);
    assert.equal((await snapshot(successor)).governance.dormant,false);
    assert.equal((await snapshot(outsider)).guilds.length,1);

    await action(successor,request('disband',{confirmed:true}));
    assert.ok((await snapshot(successor)).governance.disbandAt>Date.now()/1000+71*3600);
    await svc.governanceTick();
    assert.equal((await snapshot(successor)).guildId,gid);
    await assert.rejects(action(outsider,{op:'join',id:gid}),/không tuyển/);
    await assert.rejects(action(successor,{op:'rally'}),/chờ giải tán/);
    await action(successor,request('cancel_disband'));
    assert.equal((await snapshot(successor)).governance.disbandAt,0);
    await action(successor,request('disband',{confirmed:true}));
    await pool.query("UPDATE dravio_guilds SET disband_at=now()-interval '1 second' WHERE realm_id=$1 AND guild_id=$2",[realm,gid]);
    await svc.governanceTick();
    assert.equal((await snapshot(successor)).guildId,'');
    assert.equal((await snapshot(successor)).rallyReports[0].id,raid.id);
    assert.equal((await pool.query("SELECT 1 FROM dravio_gov_audit WHERE realm_id=$1 AND action='disband_done'",[realm])).rowCount,1);
    assert.equal((await legacy.snapshot(stranger)).guildName,'Bình Minh');
    await pool.query("UPDATE dravio_gov_audit SET at=now()-interval '31 days' WHERE realm_id=$1",[realm]);
    await svc.governanceTick();
    assert.equal((await pool.query('SELECT 1 FROM dravio_gov_audit WHERE realm_id=$1',[realm])).rowCount,0);
  });
