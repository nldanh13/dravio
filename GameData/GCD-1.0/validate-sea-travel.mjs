// SEA_TRAVEL_V1 (Docs/GDD-2.0/01-Gameplay/D15-Sea-Travel.md): kiểm di chuyển trên biển từ dữ liệu, không runtime.
// Hải lưu (§4, SEA_CURRENT_V1) đã duyệt, đang tắt: hệ số đọc từ mission_rules.sea_current.
import {readFileSync} from 'node:fs';
const get=k=>JSON.parse(readFileSync(new URL(k+'.json',import.meta.url),'utf8')).data;
const pois=get('world_pois'),routes=get('world_routes'),m=get('mission_rules'),prof=get('dragon_profiles');
const doc=readFileSync(new URL('../../Docs/GDD-2.0/01-Gameplay/D15-Sea-Travel.md',import.meta.url),'utf8');
const P=Object.fromEntries(pois.map(p=>[p.id,p])),S=m.travel_speed_tiles_per_hour,HOME='POI_019';
const sc=m.sea_current||{};const CUR={swim:sc.swim_bp/1e4,npc_transport:sc.npc_transport_bp/1e4,fly:sc.fly_bp/1e4,walk:sc.walk_bp/1e4};
const fails=[];const ok=(c,msg)=>{if(!c)fails.push(msg);};
ok(m.feature==='P2'&&m.enabled===false,'mission_rules phải là P2 và đang tắt');
ok(sc.id==='SEA_CURRENT_V1'&&sc.feature==='P2'&&sc.enabled===false&&sc.direction==='east','sea_current phải có, P2, đang tắt, hướng đông');
ok(sc.swim_bp===2000&&sc.npc_transport_bp===1000&&sc.fly_bp===0&&sc.walk_bp===0,'hệ số hải lưu lệch D15-Sea-Travel §4.1');
ok(S.fly===30&&S.swim===24&&S.npc_transport===24&&S.walk===18,'tốc độ lệch với D15-Sea-Travel §2');
for(const r of routes){ok(r.npc_transport_available===true&&r.allowed_modes.includes('npc_transport'),'tuyến thiếu vận chuyển NPC '+r.id);ok(r.allowed_modes.includes('fly'),'tuyến không cho bay '+r.id);
  ok(r.terrain==='sea'?r.allowed_modes.includes('swim')&&!r.allowed_modes.includes('walk'):r.allowed_modes.includes('walk')&&!r.allowed_modes.includes('swim'),'allowed_modes lệch địa hình '+r.id);}
const modes={};for(const p of prof)modes[p.movement_mode]=(modes[p.movement_mode]||0)+1;
ok(modes.fly===10&&modes.swim===5&&modes.walk===15&&prof.length===30,'số loài theo cách đi lệch §2.1: '+JSON.stringify(modes));
function leg(team,r,a,b,cur){const A=P[a].position,B=P[b].position,c=cur&&r.terrain==='sea'?(B[0]-A[0])/Math.hypot(B[0]-A[0],B[1]-A[1]):0;const sp=x=>S[x]*(1+CUR[x]*c);
  let v=sp('npc_transport');if(team.every(x=>r.allowed_modes.includes(x)))v=Math.max(v,Math.min(...team.map(sp)));return r.distance_tiles/v*60;}
function eta(team,cur,src,dst){const d=Object.fromEntries(pois.map(p=>[p.id,Infinity]));d[src]=0;const done=new Set();
  for(;;){let u=null;for(const k in d)if(!done.has(k)&&(u===null||d[k]<d[u]))u=k;if(u===null||d[u]===Infinity)break;done.add(u);
    for(const r of routes){const v=r.from_id===u?r.to_id:(r.to_id===u&&r.bidirectional?r.from_id:null);if(v){const t=d[u]+leg(team,r,u,v,cur);if(t<d[v])d[v]=t;}}}return d[dst];}
const teams={fly:['fly'],swim:['swim'],walk:['walk'],flyswim:['fly','swim'],flywalk:['fly','walk']};
let maxAbs=0;const rt={};
for(const p of pois){if(p.id===HOME)continue;
  for(const [n,t] of Object.entries(teams)){const o0=eta(t,false,HOME,p.id),b0=eta(t,false,p.id,HOME),o1=eta(t,true,HOME,p.id),b1=eta(t,true,p.id,HOME);
    ok(Number.isFinite(o0)&&Number.isFinite(b0),'không tới được '+p.id+' với đoàn '+n);
    const d=(o1+b1)/(o0+b0)-1;rt[n]=rt[n]||[];rt[n].push(d);maxAbs=Math.max(maxAbs,Math.abs(o1+b1-o0-b0));
    ok(Math.abs(d)<=0.05,'hải lưu lệch khứ hồi quá 5% '+p.id+' '+n);
    const boat=eta(['walk'],true,HOME,p.id);ok(o1<=boat+1e-9,'đoàn '+n+' chậm hơn thuyền tới '+p.id);
    if(n==='fly')ok(Math.abs(o1-o0)<1e-9&&Math.abs(b1-b0)<1e-9,'hải lưu không được đổi giờ bay '+p.id);}}
// W81: Rừng Gió Nhẹ bằng thuyền NPC 23 phút khi tắt hải lưu
ok(Math.round(eta(['walk'],false,HOME,'POI_005'))===23,'bảng §2 S72: Rừng Gió Nhẹ bằng thuyền không còn 23 phút');
const w81=Math.round(eta(['walk'],true,HOME,'POI_005'));ok(w81===21,'W81 có hải lưu phải là 21 phút, tính ra '+w81);
const html=readFileSync(new URL('../../Docs/GDD-2.0/06-UX-UI/wireframes/wireframes.html',import.meta.url),'utf8');ok(html.includes('21 phút · tới lúc 22:06')&&html.includes('Dòng Ấm chảy về đông'),'W81 trong wireframes.html lệch hải lưu');
const pct=a=>(a*100).toFixed(1).replace('.',',').replace('-','−');
const lo=x=>Math.min(...rt[x]),hi=x=>Math.max(...rt[x]);
ok(doc.includes(`khứ hồi đoàn bơi nhanh hơn ${pct(-hi('swim')).replace('−','')}–${pct(-lo('swim'))}%`),'§4.2 lệch khoảng khứ hồi đoàn bơi: '+pct(lo('swim'))+'..'+pct(hi('swim')));
ok(doc.includes(`đoàn thuyền chậm hơn ${pct(lo('walk'))}–${pct(hi('walk'))}%`),'§4.2 lệch khoảng khứ hồi đoàn thuyền: '+pct(lo('walk'))+'..'+pct(hi('walk')));
ok(doc.includes(`Lệch lớn nhất là ${maxAbs.toFixed(1).replace('.',',')} phút`),'§4.3 lệch lớn nhất: '+maxAbs.toFixed(2));
if(fails.length){console.error(fails.join('\n'));process.exitCode=1;}else console.log('PASS SEA_TRAVEL_V1');
