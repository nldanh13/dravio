import { createServer } from 'node:http';
import { once } from 'node:events';
import { createConfigChannel } from './config.mjs';
import { createMailbox, ensureMail } from './mail.mjs';
import { WebSocketServer, WebSocket } from 'ws';
import { govOps } from './governance.mjs';
import { createAllianceService, cleanText } from './alliance.mjs';
import { createDuels, reject } from './battle.mjs';
import { compatible } from './version.mjs';
import { createSupport } from './support.mjs';
import { createInvites } from './invites.mjs';
import { ambientFlights } from './ambient.mjs';
import { inArea, nearby, bucket } from './area.mjs';
import { blocksSocial } from './killswitch.mjs';
import { limitUpgrades } from './edge.mjs';
import { sealMode, openSeal } from './seal.mjs';

const seconds = () => Math.floor(Date.now() / 1000);
const duels = new Set(['challenge','accept','decline']);
const guild = new Set(['create','join','leave','chat','rally','support','resolve','beacon','block','unblock','report']);
const invalid = 'Không thể đồng bộ. Vui lòng thử lại.';
// Cost classes per command. Every command already shares the per-socket
// bucket (burst 10, 4/s) and is followed by a snapshot read. Commands that
// write membership, governance, reports or tickets take row locks and
// several statements, so a valid account may not repeat them at that rate:
// they also draw from a slow per-account bucket (burst 6, 6 per minute).
// Chat keeps its own database-backed limit in alliance.mjs.
export const heavyOps = new Set(['create','join','leave','rally','block','unblock','report','ticket',...govOps]);
export const HEAVY_BURST = 6, HEAVY_PER_MINUTE = 6;
export const heavyBucket = () => bucket(HEAVY_BURST, HEAVY_PER_MINUTE / 60);

export async function startSocial({pool, redis, realmId, authenticate, meter, fence, minimum = 1, edge = {trustProxy:false, perPrefix:64}, switches = null, events = null, battleInputs = null}) {
  const seal = sealMode();
  const port = Number(process.env.DRAVIO_REALM_SOCIAL_PORT ?? 2568);
  if (!Number.isInteger(port) || port < 0 || port > 65535) throw Error('Invalid social port');
  const ambient = process.env.DRAVIO_REALM_AMBIENT === '1';
  const players = new Map(), peers = new Map();
  const profile = id => players.get(id);
  let closing = false, refresh;
  const inflight = new Set();
  const stats = { connections: 0, commands: 0, limited: 0, throttled: 0, rejected: 0, duels: 0, capped: 0, unsealed: 0 };
  // Keyed by account, not socket: reconnecting does not refill the bucket.
  const heavy = new Map();
  const allowHeavy = id => {
    let allow = heavy.get(id);
    if (!allow) heavy.set(id, allow = heavyBucket());
    return allow();
  };
  // The roster is identical for every viewer: build it once per change, not
  // once per recipient (O(n) instead of O(n²) on each fan-out). Every change
  // to peers or player profiles goes through notify().
  let rosterVersion = 0, rosterBuilt = -1, roster = [];
  function sharedRoster() {
    if (rosterBuilt !== rosterVersion) {
      roster = [];
      for (const id of peers.keys()) {
        const { name, power, hq } = profile(id);
        roster.push({id, name, power, hq});
      }
      rosterBuilt = rosterVersion;
    }
    return roster;
  }
  function notify() {
    rosterVersion++;
    if (refresh || closing) return;
    refresh = setTimeout(() => {
      refresh = null;
      for (const peer of peers.values()) update(peer);
    }, 80);
  }
  const arena = await createDuels({pool, realmId, fence, profile, online: id => peers.has(id), battleInputs});
  const alliance = await createAllianceService({pool, redis, realmId, notify, profile, fence, online:()=>[...players].map(([id,p])=>({id,power:p.power}))});
  const support = process.env.DRAVIO_REALM_SUPPORT === '1' ? await createSupport({pool,realmId,fence}) : null;
  // Balance config hand-off: the version rides on every state push (heartbeat).
  const config = await createConfigChannel({onChange: () => notify()});
  const mail = process.env.DRAVIO_REALM_MAIL === '1' ? (await ensureMail(pool), createMailbox({pool,realmId,fence})) : null;
  const invites = process.env.DRAVIO_REALM_INVITES === '1' ? await createInvites({pool,realmId,fence}) : null;
  const status = createServer({headersTimeout: 5000, requestTimeout: 10000}, (req, res) => {
    const m = meter();
    if (req.method !== 'GET' || req.url !== '/healthz') return res.writeHead(404).end();
    res.writeHead(m.ready ? 200 : 503, { 'Content-Type':'application/json','Cache-Control':'no-store' })
      .end(JSON.stringify({...m, social:peers.size, ...stats}));
  });
  status.maxConnections = meter().limit * 2 + 32;
  const sockets = new WebSocketServer({server:status, path:'/', maxPayload:2048, perMessageDeflate:false});
  limitUpgrades(status, { ...edge, total: status.maxConnections, onLimited: () => { stats.capped++; } });
  const allowLogin = bucket(40, 20);
  const present = p => peers.get(p.id) === p && players.has(p.id);
  function send(p, payload) {
    if (p.ws.readyState !== WebSocket.OPEN) return;
    if (p.ws.bufferedAmount > 256 * 1024) return p.ws.terminate();
    p.ws.send(JSON.stringify(payload));
  }

  // Command replies are sequenced; async notifications coalesce behind an
  // in-flight reply so a stale guild snapshot never overwrites a new one.
  function track(work) {
    inflight.add(work);
    work.then(()=>inflight.delete(work),()=>inflight.delete(work));
    return work;
  }
  function update(p) {
    if (closing) return;
    if (p.processing) { p.dirty = true; return; }
    p.processing = true;
    return track(push(p, '').catch(() => send(p, {op:'error', ack:'', text:invalid}))
      .finally(() => finish(p)));
  }
  function finish(p) {
    p.processing = false;
    if (closing) { p.queued = null; p.dirty = false; return; }
    if (p.queued && present(p) && p.ws.readyState === WebSocket.OPEN) {
      const next = p.queued;
      p.queued = null;
      return run(p, next);
    }
    if (p.dirty && present(p)) { p.dirty = false; update(p); }
  }
  function run(p, data) {
    p.processing = true;
    stats.commands++;
    const started = performance.now();
    const op = data.op;
    return track(command(p, data).then(() => {
      if (p.id && op !== 'auth' && op !== 'refresh' && op !== 'watch')
        events?.emit('social.command', {player:events.player(p.id), op, ok:true, ms:Math.round(performance.now()-started)});
    }, err => {
      stats.rejected++;
      send(p, {op:'error', ack:data.op, text:err?.publicMessage || invalid, code:err?.publicCode});
    }).finally(() => finish(p)));
  }
  async function push(p, ack, receipt = null) {
    const details = await alliance.snapshot(p.id);
    const tickets = support ? await support.list(p.id) : [];
    const inbox = mail ? await mail.list(p.id) : [];
    const invitations = invites ? await invites.view(p.id) : null;
    if (!present(p)) return;
    const now = seconds();
    send(p, { op:'state', ack, me:p.id, now, hq:profile(p.id).hq,
      players:sharedRoster(), watch:p.focus, actors:[...nearby(players, p.focus, now), ...(ambient ? ambientFlights(p.focus, now, peers.size) : [])], ...details,
      sites:profile(p.id).sites.filter(s => inArea(p.focus, s.x, s.y)),
      ...arena.offer(p.id), duel:p.duel, supportAvailable:!!support, tickets, ticketReceipt:receipt,
      config:config.heartbeat(), mail:inbox,
      ...(invites ? {invites:invitations, inviteReceipt:p.inviteReceipt ?? null} : {}) });
    p.inviteReceipt = null;
  }

  async function onProfile(id, raw) {
    const data = raw && JSON.parse(raw);
    if (!data?.ready) {
      players.delete(id);
      peers.get(id)?.ws.close(4003);
      peers.delete(id);
      arena.drop(id);
    } else {
      const {hq,team,flights,sites} = data;
      let name;
      try { name = cleanText(data.name, {guild:true}); }
      catch { name = 'Thủ lĩnh ' + id.slice(0,4); }
      const power = team.reduce((sum, u) => sum + u.atk + u.def + Math.floor(u.hp / 10), 0);
      const first=!players.has(id);
      if(first)await alliance.observe(id,power);
      players.set(id, {name,hq,power,team,flights,sites});
    }
    notify();
  }
  async function command(p, data) {
    if (!p.id) {
      if (data.op !== 'auth' || !allowLogin()) return p.ws.close(4003);
      if (!compatible(data.client_version, minimum)) {
        send(p, {op:'error', ack:'auth', code:'CLIENT_UPDATE_REQUIRED'});
        return p.ws.close(4006);
      }
      const sealed = data.seal === 1 && seal !== 'off';
      if (seal === 'required' && !sealed) {
        stats.unsealed++;
        send(p, {op:'error', ack:'auth', code:'CLIENT_UPDATE_REQUIRED'});
        return p.ws.close(4006);
      }
      const id = await authenticate(data.token);
      if (p.ws.readyState !== WebSocket.OPEN || closing) return;
      if (!id || !players.has(id) || peers.has(id)) return p.ws.close(4003);
      // Reserve before the replay read, then validate presence after await.
      p.clientVersion = data.client_version ?? 1;
      p.id = id;
      peers.set(id, p);
      rosterVersion++;
      // Announce the nonce before any state, then accept only sealed frames.
      if (sealed) {
        p.seal = openSeal(data.token);
        send(p, {op:'seal', nonce:p.seal.nonce});
      }
      try { p.duel = await arena.load(id); }
      catch { return p.ws.close(1011); }
      if (p.ws.readyState !== WebSocket.OPEN || !present(p)) return;
      clearTimeout(p.timer);
      notify();
    } else if (!present(p)) return p.ws.close(4003);
    else if (heavyOps.has(data.op) && !allowHeavy(p.id)) {
      stats.throttled++;
      reject('Bạn thao tác quá nhanh. Vui lòng đợi một phút rồi thử lại.');
    }
    else if (switches && blocksSocial(switches.paused, data.op)) {
      // Kill switch: refuse only this subsystem, keep the socket and state.
      events?.emit('social.command', {player:events.player(p.id), op:data.op, paused:blocksSocial(switches.paused, data.op)});
      reject('Tính năng này đang tạm bảo trì. Các phần khác vẫn hoạt động bình thường.');
    } else if (data.op === 'watch') {
      if (!Number.isInteger(data.x) || data.x < 0 || data.x >= 32 ||
          !Number.isInteger(data.y) || data.y < 0 || data.y >= 24) reject('Vị trí ngoài bản đồ.');
      p.focus = {x:data.x, y:data.y};
    } else if (duels.has(data.op)) {
      const results = await arena.act(p.id, data);
      if (results) {
        stats.duels++;
        for (const [key, duel] of results) if (peers.has(key)) peers.get(key).duel = duel;
      }
      notify();
    } else if (data.op === 'ticket') {
      if (!support) reject('Hỗ trợ thử nghiệm chưa được bật.');
      const receipt = await support.submit(p.id,data,p.clientVersion);
      await push(p,data.op,receipt);
      return;
    } else if (data.op === 'read') await alliance.markRead(p.id, data.id);
    else if (data.op === 'config') {
      // The client reports the version it switched to at a scene transition.
      if (!Number.isInteger(data.version) || !config.accepts(data.version)) {
        send(p, {op:'error', ack:'config', code:'CONFIG_UPDATE_REQUIRED', config:config.heartbeat()});
        return;
      }
      p.config = data.version;
    } else if (data.op === 'mail_read') {
      if (!mail) reject('Hộp thư chưa được bật.');
      await mail.read(p.id, data.id);
    } else if (data.op === 'invite') {
      if (!invites) reject('Mời bạn thử nghiệm chưa được bật.');
      p.inviteReceipt = await invites.issue(p.id, data, profile(p.id).hq);
    } else if ((guild.has(data.op)||govOps.has(data.op))) await alliance.action(p.id, data);
    else if (data.op !== 'refresh') reject('Thao tác không hợp lệ.');
    await push(p, data.op);
  }

  sockets.on('connection', ws => {
    if (closing) { ws.close(1012); return; }
    stats.connections++;
    const p = {ws, focus:{x:1,y:4}, alive:true, allow:bucket(10, 4),
      timer:setTimeout(() => ws.terminate(), 8000)};
    ws.on('error', () => ws.terminate());
    ws.on('pong', () => { p.alive = true; });
    ws.on('close', () => {
      clearTimeout(p.timer);
      p.seal?.close();
      if (peers.get(p.id) === p) {
        peers.delete(p.id);
        arena.drop(p.id);
        notify();
      }
    });
    ws.on('message', (bytes, binary) => {
      if (closing) return ws.close(1012);
      if (binary || !p.allow()) { stats.limited++; return ws.close(4008); }
      let data;
      if (p.seal) {
        data = p.seal.open(bytes.toString('utf8'));
        if (!data) { stats.unsealed++; return ws.close(4009); }
      } else try { data = JSON.parse(bytes.toString('utf8')); } catch { return ws.close(4000); }
      if (typeof data?.op !== 'string' || data.op.length > 20) return ws.close(4000);
      // A click during an unsolicited push must not be lost. Bound the
      // queue to a single command from an authenticated session.
      if (p.processing) {
        if (p.queued || !present(p)) return ws.close(4008);
        p.queued = data;
      } else run(p, data);
    });
    ws.once('close', () => clearInterval(p.ping));
    p.ping = setInterval(() => {
      if (!p.alive) return ws.terminate();
      p.alive = false;
      ws.ping();
    }, 20000);
  });
  sockets.on('error', () => {});
  status.listen(port, '127.0.0.1');
  await once(status, 'listening');
  const poll = setInterval(() => {
    // After the grace window, sessions still on a retired config reload.
    // Legacy clients that never report a version are unaffected.
    for (const peer of peers.values()) if (peer.config !== undefined && !config.accepts(peer.config)) {
      send(peer, {op:'error', ack:'', code:'CONFIG_UPDATE_REQUIRED', config:config.heartbeat()});
      peer.ws.close(4011);
    }
    notify();
  }, 5000);
  return {
    onProfile, port:status.address().port,
    async shutdown() {
      closing = true;
      clearTimeout(refresh);
      clearInterval(poll);
      config.close();
      // No new work or queued non-acknowledged commands after the gate.
      // Await existing durable commands before closing services/pool.
      await Promise.allSettled([...inflight]);
      for (const ws of sockets.clients) ws.terminate();
      sockets.close();
      await new Promise(resolve => status.close(resolve));
      await alliance.close();
      await support?.close();
      await invites?.close();
    },
  };
}
