// Disposable P1 load and recovery rehearsal. No external origin or player data.
import assert from 'node:assert/strict';
import { randomBytes, randomUUID } from 'node:crypto';
import { spawn, spawnSync } from 'node:child_process';
import { once } from 'node:events';
import { mkdtempSync, mkdirSync, writeFileSync, rmSync } from 'node:fs';
import { isAbsolute, join, resolve } from 'node:path';
import { tmpdir } from 'node:os';
import { setTimeout as wait } from 'node:timers/promises';
import { backup, restore } from '../staging-backup.mjs';
import { hash } from '../staging.mjs';
delete process.env.DEBUG;
const { Client } = await import('@colyseus/sdk');

const read = Buffer.alloc(32);
read.writeInt32LE(0x01435244);
read.fill(0xff, 12);

function command(id, uid) {
  const header = Buffer.from(read.subarray(0, 12));
  header.writeBigInt64LE(1n, 4);
  const parts = [header];
  for (const value of [id, uid, 'intro.complete_or_skip', null, 'mode=skip']) {
    const length = Buffer.alloc(4);
    length.writeInt32LE(value === null ? -1 : Buffer.byteLength(value));
    parts.push(length, Buffer.from(value ?? ''));
  }
  return Buffer.concat(parts);
}

// IslandReply / IslandSnapshotCodec. Verify each profile identity exactly,
// including on resume. A successful web socket handshake alone is insufficient.
function inspect(reply, seq, id) {
  assert.equal(reply.readUInt32LE(), 0x01535244);
  assert.equal(reply.readInt32LE(4), -1);
  assert.equal(reply.readBigInt64LE(32), seq);
  assert.equal(reply.readUInt32LE(52), 0x49565244);
  assert.equal(reply[57], 5);
  const bush = 52 + 6 + 8 + 8 + 4 + 4 + 4 + 8 + 1;
  const account = bush + 1 + (reply[bush] ? 8 : 0);
  assert.equal(reply.readInt32LE(account), 32);
  const uid = reply.toString('ascii', account + 4, account + 36);
  assert.match(uid, /^[a-f0-9]{32}$/);
  const size = 52 + reply.readInt32LE(48);
  if (!id) assert.equal(reply.readInt32LE(size), -1);
  else {
    assert.equal(reply.readInt32LE(size), reply.length - size - 4);
    const receipt = reply.subarray(size + 4);
    assert.equal(receipt[5], 6);
    assert.equal(receipt.readInt32LE(6), 32);
    assert.equal(receipt.toString('ascii', 10, 42), id);
    assert.equal(receipt[42], 1); // Accepted
  }
  return uid;
}

function deadline(promise, ms = 15000) {
  let timeout;
  const limit = new Promise((_, reject) => { timeout = setTimeout(() => reject(Error('Timeout')), ms); });
  return Promise.race([promise, limit]).finally(() => clearTimeout(timeout));
}

async function send(room, bytes = read) {
  let off;
  const reply = new Promise(resolve => {
    off = room.onMessage(2, data => resolve(Buffer.from(data)));
  });
  try {
    room.sendBytes(1, bytes);
    return await deadline(reply);
  } finally { off(); }
}

function summary(samples) {
  const sorted = [...samples].sort((a, b) => a - b);
  const percentile = p => Number(sorted[Math.ceil(sorted.length * p) - 1].toFixed(2));
  return { n: sorted.length, p50: percentile(.50), p95: percentile(.95), p99: percentile(.99) };
}

let stage = 'configuration';
async function withHost(root, action) {
  const env = {
    DRAVIO_DEPLOYMENT: 'alpha-p1', DRAVIO_REALTIME_P1: '1',
    DRAVIO_ALPHA_ROOT: root, DRAVIO_REALTIME_PORT: '0',
    DRAVIO_EXPEDITIONS: '1', DRAVIO_SURVIVAL: '1', DRAVIO_BATTLE_CAPTURE: '1',
  };
  for (const key of ['PATH','HOME','TMPDIR','DOTNET_ROOT','DOTNET_ROOT_X64','DRAVIO_ISLAND_SERVER'])
    if (process.env[key]) env[key] = process.env[key];
  const host = spawn(process.execPath,['server.mjs'],{cwd:resolve(import.meta.dirname,'..'),env,stdio:['ignore','pipe','pipe']});
  const exited = once(host,'exit');
  let stderr = '';
  host.stderr.on('data', bytes => { if (stderr.length < 65536) stderr += bytes.toString(); });
  try {
    const [line] = await deadline(Promise.race([once(host.stdout,'data'),exited]));
    const port = Number(line);
    assert.ok(port > 0 && port <= 65535);
    const origin = 'http://127.0.0.1:' + port;
    const health = async () => {
      const response = await fetch(origin+'/healthz',{signal:AbortSignal.timeout(4000)});
      assert.ok(response.ok);
      const status = await response.json();
      // Linux-only worker RSS: report sum, never PIDs or command lines.
      const ps = spawnSync('ps',['-o','rss=','--ppid',String(host.pid)],{encoding:'utf8'});
      const workerRssBytes = (ps.stdout ?? '').trim().split(/\s+/).reduce((sum,v)=>sum+Number(v)*1024,0);
      return {...status,workerRssBytes};
    };
    await action(new Client(origin),health,origin);
  } finally {
    if (host.exitCode === null) host.kill();
    const timer = setTimeout(()=>host.kill('SIGKILL'),8000);
    try {
      assert.equal((await exited)[0],0);
      assert.ok(!stderr.includes(root) && !/[a-f0-9]{64}/.test(stderr));
    } finally { clearTimeout(timer); }
  }
}

async function run() {
  process.umask(0o077);
  const n = Number(process.argv[2] ?? 20), seconds = Number(process.argv[3] ?? 180);
  assert.ok(process.platform==='linux' && isAbsolute(process.env.DRAVIO_ISLAND_SERVER));
  assert.ok(Number.isInteger(n) && n>=2 && n<=50 && Number.isInteger(seconds) && seconds>=5 && seconds<=600);
  const parent = mkdtempSync(join(tmpdir(),'dravio-alpha-load-'));
  const live = join(parent,'live'), archive=join(parent,'archive'), recovered=join(parent,'recovered');
  const users = Array.from({length:n},(_,i)=>({ id:'tester-'+i, token:randomBytes(32).toString('hex'), requestId: randomUUID().replaceAll('-','') }));
  const latencies = { open:[], write:[], read:[], restore:[], retry:[] }, samples=[];
  let drained, saved, restored;
  mkdirSync(live,{mode:0o700});
  writeFileSync(join(live,'invites.json'),JSON.stringify(users.map(u=>({id:u.id,sha256:hash(u.token)}))),{mode:0o600});
  const started=performance.now();
  async function measure(name,fn,batch=n) {
    stage=name;
    for(let i=0;i<n;i+=batch) {
      await Promise.all(users.slice(i,i+batch).map(async user=>{
        const start=performance.now(); await fn(user); latencies[name].push(performance.now()-start);
      }));
      if(i+batch<n) await wait(150);
    }
  }
  async function disconnect(health) {
    await deadline(Promise.all(users.map(u=>u.room.leave())));
    for(let i=0;i<80;i++) {
      const status=await health();
      if(status.rooms===0 && status.workers===0 && status.sockets===0) return status;
      await wait(100);
    }
    throw Error('Sessions did not drain');
  }
  try {
    for(const resume of [false,true]) {
      stage=resume?'restore startup':'first startup';
      await withHost(resume?recovered:live,async (client,health,origin)=>{
        const connect=async u=>{
          const room=u.room=await deadline(client.create('island_p1',{token:u.token,p1_alpha:1}));
          room.reconnection.enabled=false; room.onMessage(3,()=>{});
          const reply=await send(room), uid=inspect(reply,resume?1n:0n);
          if(resume) assert.equal(uid,u.uid); else u.uid=uid;
        };
        if(!resume) {
          await assert.rejects(client.create('island_p1',{token:randomBytes(32).toString('hex'),p1_alpha:1}),{code:525});
          const r=await fetch(origin+'/matchmake/create/island',{method:'POST',body:'{}',signal:AbortSignal.timeout(5000)});
          assert.equal(r.status,400);
        }
        await measure(resume?'restore':'open',connect,5);
        assert.equal(new Set(users.map(u=>u.uid)).size,n);
        const active=await health();
        assert.equal(active.workers,n); assert.equal(active.sockets,n);
        await assert.rejects(client.create('island_p1',{token:users[0].token,p1_alpha:1}),{code:409});
        await measure(resume?'retry':'write',async u=>{
          const reply=await send(u.room,command(u.requestId,u.uid));
          assert.equal(inspect(reply,1n,u.requestId),u.uid);
          const receipt=reply.subarray(56+reply.readInt32LE(48));
          if(resume) assert.ok(receipt.equals(u.receipt)); else u.receipt=receipt;
        });
        if(!resume) {
          const end=performance.now()+seconds*1000;
          while(performance.now()<end) {
            await measure('read',async u=>assert.equal(inspect(await send(u.room),1n),u.uid));
            const status=await health();
            assert.equal(status.workers,n); assert.equal(status.sockets,n);
            assert.ok(status.workerRssBytes > 0);
            samples.push(status);
            await wait(3000);
          }
        }
        stage='drain';
        drained=await disconnect(health);
        if (!resume) {
          stage='admission spam guard';
          const replies=await Promise.all(Array.from({length:80},()=>fetch(origin+'/matchmake/create/island_p1',{
            method:'POST',headers:{'Content-Type':'application/json'},signal:AbortSignal.timeout(5000),
            body:JSON.stringify({token:randomBytes(32).toString('hex'),p1_alpha:1})
          })));
          await Promise.all(replies.map(r=>r.arrayBuffer()));
          assert.ok(replies.some(r=>r.status===429));
          assert.equal((await health()).workers,0);
        }
      });
      if(!resume) {
        stage='offline backup and restore';
        saved=backup(live,archive); restored=restore(archive,recovered);
        assert.equal(saved.profiles,n); assert.deepEqual(saved,restored);
      }
    }
    const memory=key=>({first:samples[0][key],last:samples.at(-1)[key],peak:Math.max(...samples.map(s=>s[key]))});
    console.log(JSON.stringify({players:n,soakSeconds:seconds,elapsedMs:Math.round(performance.now()-started),samples:samples.length,
      backup:saved,restore:restored,resumed:n,drained:{rooms:drained.rooms,workers:drained.workers,sockets:drained.sockets},
      hostRssBytes:memory('rssBytes'),workerRssBytes:memory('workerRssBytes'),
      ms:Object.fromEntries(Object.entries(latencies).map(([key,v])=>[key,summary(v)]))}));
  } finally { rmSync(parent,{recursive:true,force:true}); }
}
run().catch(()=>{process.stderr.write('Closed Alpha load check failed at '+stage+'.\n');process.exitCode=1;});
