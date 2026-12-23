// Project only the existing P1 types. The resolver validates the manifest and blob pins.
import {loadCatalog} from '../../GameData/resolve-implementation.mjs';
import {readFileSync, writeFileSync} from 'node:fs';
const path = new URL('../Assets/_Project/Domain/State/BuildingCatalog.cs', import.meta.url);
const source = readFileSync(path,'utf8').replaceAll('\r\n','\n');
const hq = loadCatalog('hq_levels').data;
const levels = loadCatalog('building_levels').data;
const seen = new Set();
const output = source.replace(/(Add\(new BuildingDef\("(BLD_\d+)"[^\n]*\n +\{\n)(?: +L\(.*\n)+/g, (_,header,id) => {
  if (seen.has(id)) throw Error(id);
  seen.add(id);
  const rows = id === 'BLD_001' ? hq.map(({id:level},i) => {
    const upgrade = i ? hq[i-1].next_upgrade : {cost:{},seconds:0};
    return {level,min_hq:Math.max(1,i),steps:1,cost_each_step:upgrade.cost,seconds_each_step:upgrade.seconds,
      rate_per_hour:0,capacity:0,protection_each_resource:0};
  }) : levels.filter(r=>r.building_id===id).sort((a,b)=>a.level-b.level);
  if (rows.length!==25) throw Error(id);
  return header+rows.map((r,i)=>{
    if (r.level!==i+1 || r.steps!==1) throw Error(id);
    const cost = Object.entries(r.cost_each_step).filter(([,v])=>v).map(([k,v])=>'("'+k+'", '+v+')').join(', ');
    const values = [r.seconds_each_step,r.rate_per_hour,r.capacity,r.protection_each_resource];
    if (!values.every(Number.isFinite)) throw Error(id);
    return '                L('+[r.level,r.min_hq,r.steps,'C('+cost+')',...values].join(', ')+'),\n';
  }).join('');
});
if (seen.size!==9) throw Error('P1 building set changed');
if (process.argv.includes('--write')) writeFileSync(path,output);
else if (source!==output) throw Error('Run node Client/tools/project-building-levels.mjs --write');
console.log('PASS 9 P1 building types x 25 release levels');
