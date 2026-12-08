// SEA_TRAVEL_V1 (Docs/GDD-2.0/01-Gameplay/D15-Sea-Travel.md): mọi rồng bay trên bản đồ, biển không đổi giờ tới. Kiểm từ dữ liệu, không runtime.
import {readFileSync} from 'node:fs';
const get=k=>JSON.parse(readFileSync(new URL(k+'.json',import.meta.url),'utf8')).data;
const read=p=>readFileSync(new URL('../../'+p,import.meta.url),'utf8');
const pois=get('world_pois'),routes=get('world_routes'),m=get('mission_rules'),prof=get('dragon_profiles');
const P=Object.fromEntries(pois.map(p=>[p.id,p])),HOME='POI_019';
const fails=[];const ok=(c,msg)=>{if(!c)fails.push(msg);};
ok(m.feature==='P2'&&m.enabled===false,'mission_rules phải là P2 và đang tắt');
ok(JSON.stringify(m.travel_speed_tiles_per_hour)==='{"fly":30}','tốc độ phải chỉ có bay 30 ô/giờ');
ok(!('sea_current' in m)&&/every dragon flies/.test(m.team_speed),'team_speed phải là cả đoàn bay, không hải lưu');
for(const r of routes)ok(JSON.stringify(r.allowed_modes)==='["fly"]'&&r.npc_transport_available===false,'tuyến phải chỉ cho bay '+r.id);
ok(routes.filter(r=>r.terrain==='sea').length===16&&routes.filter(r=>r.terrain==="land").length===10,'số tuyến biển/đất lệch tài liệu');
ok(prof.length===30&&prof.filter(p=>p.anatomy.wings===0).length===20,'số loài không cánh lệch §2.4');
// Dijkstra theo thời gian bay
function eta(src,dst){const d=Object.fromEntries(pois.map(p=>[p.id,Infinity]));d[src]=0;const done=new Set();
  for(;;){let u=null;for(const k in d)if(!done.has(k)&&(u===null||d[k]<d[u]))u=k;if(u===null||d[u]===Infinity)break;done.add(u);
    for(const r of routes){const v=r.from_id===u?r.to_id:(r.to_id===u&&r.bidirectional?r.from_id:null);if(v){const t=d[u]+r.distance_tiles/m.travel_speed_tiles_per_hour.fly*60;if(t<d[v])d[v]=t;}}}return d[dst];}
const map2=read('Docs/GDD-2.0/06-UX-UI/screens/S72-world-map-design.md');
for(const p of pois){if(p.id===HOME)continue;const o=eta(HOME,p.id),b=eta(p.id,HOME);
  ok(Number.isFinite(o)&&Math.abs(o-b)<1e-9,'không bay tới/về được hoặc lệch chiều '+p.id);
  const row=map2.split('\n').find(l=>l.startsWith(`| ${p.id} |`));ok(row&&row.trim().endsWith(`| ${Math.round(o)} |`),'bảng §2 S72 lệch phút bay '+p.id+' = '+Math.round(o));}
ok(Math.round(eta(HOME,'POI_005'))===18,'W81: Rừng Gió Nhẹ phải 18 phút');
const html=read('Docs/GDD-2.0/06-UX-UI/wireframes/wireframes.html');
ok(html.includes('18 phút · tới lúc 22:03')&&!html.includes('Dòng Ấm')&&!html.includes('🛶'),'W81 lệch luật cả đoàn bay');
const doc=read('Docs/GDD-2.0/01-Gameplay/D15-Sea-Travel.md');
ok(doc.includes('từ 91 xuống 73 phút')&&Math.round(eta(HOME,'POI_024'))===73,'§4 lệch Đảo Hội Ngộ');
const an11=read('Docs/GDD-2.0/07-Animation/AN11-Extended-Clips.md');for(const c of ['glide_takeoff','glide_loop','glide_land'])ok(an11.includes('#### `'+c+'`'),'AN11 thiếu clip '+c);
if(fails.length){console.error(fails.join('\n'));process.exitCode=1;}else console.log('PASS SEA_TRAVEL_V1');
