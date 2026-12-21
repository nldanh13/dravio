import test from 'node:test';
import assert from 'node:assert/strict';
import {randomUUID} from 'node:crypto';
import pg from 'pg';
import {ensureAccounts,leaseRealm,provision} from '../accounts.mjs';
import {createSupport} from '../support.mjs';

const database=process.env.DRAVIO_TEST_DATABASE_URL;
test('support accepts only structured private requests; retries, limits, stale fences and retention',
  {skip:!database,timeout:15000},async t=>{
    const schema='support_'+randomUUID().replaceAll('-','');
    const admin=new pg.Pool({connectionString:database});
    await admin.query('CREATE SCHEMA '+schema);
    const pool=new pg.Pool({connectionString:database,options:'-c search_path='+schema});
    const leases=[],services=[];
    t.after(async()=>{
      await Promise.all(services.map(s=>s.close()));
      await Promise.all(leases.map(l=>l.release()));
      await pool.end();
      try{await admin.query('DROP SCHEMA '+schema+' CASCADE');}finally{await admin.end();}
    });
    const realm='support', other='other';
    await ensureAccounts(pool,realm,5000);await ensureAccounts(pool,other,5000);
    const {accountId:a}=await provision(pool,realm), {accountId:b}=await provision(pool,realm);
    const {accountId:c}=await provision(pool,other);
    const lease=await leaseRealm(pool,realm,assert.fail);leases.push(lease);
    const support=await createSupport({pool,realmId:realm,fence:lease.fence});services.push(support);
    const req=(category='progress')=>({op:'ticket',id:randomUUID().replaceAll('-',''),category});
    const first=req();
    const ids=await Promise.all([support.submit(a,first,2),support.submit(a,first,2)]);
    assert.equal(ids[0],ids[1]);assert.equal((await support.list(a)).length,1);
    assert.deepEqual(await support.list(b),[]);
    await assert.rejects(support.submit(c,req(),2),e=>/Tài khoản/.test(e.publicMessage));
    await assert.rejects(support.submit(a,{...first,category:'account'},2),e=>/đã dùng/.test(e.publicMessage));
    await assert.rejects(support.submit(a,{...req(),accountId:b},2),e=>/không hợp lệ/.test(e.publicMessage));
    await assert.rejects(support.submit(a,{...req(),text:'secret'},2),e=>/không hợp lệ/.test(e.publicMessage));
    await assert.rejects(support.submit(a,req(),999),e=>/không hợp lệ/.test(e.publicMessage));
    const results=await Promise.allSettled([support.submit(a,req('account'),2),support.submit(a,req('connection'),1),support.submit(a,req('other'),2)]);
    assert.equal(results.filter(x=>x.status==='fulfilled').length,2);
    assert.equal((await support.list(a)).length,3);
    assert.equal(await support.submit(a,first,2),ids[0]);
    await pool.query("UPDATE dravio_support_tickets SET created_at=now()-interval '31 days' WHERE ticket_id=$1",[ids[0]]);
    assert.equal((await support.list(a)).length,2);
    const next=await createSupport({pool,realmId:realm,fence:lease.fence});services.push(next);
    assert.equal((await pool.query('SELECT 1 FROM dravio_support_tickets WHERE ticket_id=$1',[ids[0]])).rowCount,0);
    await lease.release();
    const replacement=await leaseRealm(pool,realm,assert.fail);leases.push(replacement);
    await assert.rejects(support.submit(a,req(),2),e=>/hết hạn/.test(e.publicMessage));
    assert.deepEqual(await support.list(a),[]);
  });
