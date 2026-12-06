import {readFileSync,readdirSync} from 'node:fs';
import {resolve,dirname} from 'node:path';
import {fileURLToPath} from 'node:url';
const root=resolve(dirname(fileURLToPath(import.meta.url)),'../..'),d='GameData/GCD-1.0/',docs='Docs/GDD-2.0/';
const read=p=>readFileSync(resolve(root,p),'utf8'),data=k=>JSON.parse(read(d+k+'.json')).data,ok=(x,m)=>{if(!x)throw Error(m);};
const s=data('ui_screens'),a=data('screen_actions'),e=data('error_catalog'),u=data('ux_action_additions'),m=data('mission_rules'),b=data('buildings');
const sid=new Set([...s,...u.screens].map(x=>x.id)),aid=new Set([...a,...u.actions].map(x=>x.id)),eid=new Set(e.map(x=>x.id));
ok(sid.size===s.length+u.screens.length&&aid.size===a.length+u.actions.length&&eid.size===e.length,'duplicate contract');
const ux=read(docs+'06-UX-UI/UX02-Screen-Inventory.md').split('\n').filter(l=>/^\| S\d+ \|/.test(l)).flatMap(l=>[...l.split('|')[2].matchAll(/`([^`]+)`/g)].map(x=>x[1]));
ok(ux.length===70&&ux.every(x=>sid.has(x)),'UX inventory drift');
ok(new Set(ux).size === ux.length, 'duplicate UX screen in UX02');
const chatInventory = read(docs+'08-Chat/README.md').split('\n').find(line => line.startsWith('- **Màn [Mới]:**'));
ok(chatInventory, 'missing chat screen inventory');
const chat = [...chatInventory.split(';')[0].matchAll(/`([a-z_]+)`/g)].map(match => match[1]);
const registeredChat = s.filter(screen => screen.source === docs+'08-Chat/README.md');
ok(new Set(chat).size === chat.length && chat.length === registeredChat.length &&
  registeredChat.every(screen => chat.includes(screen.id) && screen.feature === 'P3' && screen.enabled === false),
  'chat screen inventory or phase differs from catalog');
ok(new Set([...ux, ...chat]).size === sid.size, 'catalog contains undocumented screen');
ok(sid.size===81&&s.length===41&&u.screens.length===40,'screen totals');
const errText=read(docs+'08-Chat/CH04-Backend.md')+'\n'+read(docs+'08-Chat/CH06-Friends.md');for(const id of new Set(errText.match(/\b(?:CHAT|FRIEND|GROUP|ALLIANCE_ROLE|PLAYTIME|NAME|CODE_ROTATE)_[A-Z_]+\b/g)))ok(eid.has(id),'missing chat error '+id);
for (const error of e.filter(row => row.source?.includes('/08-Chat/'))) {
  ok(new RegExp('\\b' + error.id + '\\b').test(errText), 'undocumented chat error ' + error.id);
}
const endpoints=new Set(errText.split('\n').filter(l=>/^\| `(?:chat[._]|friend\.|privacy\.|group\.|player_code\.)/.test(l)).flatMap(l=>[...l.split('|')[1].matchAll(/`((?:chat[._]|friend\.|privacy\.|group\.|player_code\.)[a-z_]+)`/g)].map(x=>x[1])));
const chatActions=a.filter(x=>x.source?.includes('08-Chat/'));ok(endpoints.size===chatActions.length&&chatActions.every(x=>endpoints.has(x.endpoint)),'chat endpoint coverage');
for(const x of chatActions){ok(sid.has(x.screen_id),'action screen '+x.id);ok(x.error_codes.every(y=>eid.has(y)),'action error '+x.id);ok(x.enabled===false&&x.feature==='P3'&&x.request_id_required===(x.operation==='mutation')&&x.contract_status==='payload_review_required','chat action gate '+x.id);}
for(const x of s)ok(x.action_spec_ids.every(id=>aid.has(id)),'screen action '+x.id);
const cw=readdirSync(resolve(root,docs+'08-Chat/wireframes')).filter(x=>/^CW\d+\.png$/.test(x));const mapped=new Set(s.flatMap(x=>[...(x.wireframe_ids||[]),...(x.optional_chat_entry?.wireframe_ids||[]),...(x.optional_chat_tabs?.wireframe_ids||[])]));ok(cw.length===23&&cw.every(x=>mapped.has(x.slice(0,-4))),'chat wireframe coverage');
const w=readdirSync(resolve(root,docs+'06-UX-UI/wireframes')).filter(x=>/^W\d+\.png$/.test(x));ok(w.length===79,'UX wireframe count drift');
ok(data('animation_specs').rigs.length===10&&data('animation_specs').clips.length===25&&data('animation_clip_specs').length===78&&data('animation_keyframes').clips.length===49,'animation scope drift');
ok(m.feature==='P2'&&m.enabled===false&&m.entry_hq===3&&m.require_bench_building===false&&b.find(x=>x.id==='BLD_015').unlock_hq===5,'map rule drift');
const map=read(docs+'06-UX-UI/screens/S72-world-map.md'),map2=read(docs+'06-UX-UI/screens/S72-world-map-design.md'),prod=read(docs+'05-Production/PRODUCTION_PLAN.md');
ok(map.includes('require_bench_building = false')&&map2.includes('require_bench_building = false')&&!map.includes('Nhà chính 3; công trình Bến viễn chinh'),'map docs drift');
ok(prod.includes('70 mã UX + 11 mã chat = 81')&&prod.includes('25 định nghĩa cơ sở + 49 clip keyframe mở rộng')&&!prod.includes('13 màn hình (GCD C27)'),'production counts drift');
console.log('PASS: 81 screens, 23 chat wireframes, '+endpoints.size+' endpoint placeholders, error coverage, animation counts, map gate; no feature activation');
