// Offline/test canonical projection, not a production resolver.
import {readFileSync} from 'node:fs';
import {resolve,dirname} from 'node:path';
import {fileURLToPath} from 'node:url';
import {manifest,blobSha} from '../resolve-implementation.mjs';
const root=resolve(dirname(fileURLToPath(import.meta.url)),'../..'),dir='GameData/GCD-1.0/';
const permitted={research:'gated_design',breeding:'baseline',genetics_rules:'baseline',enemies:'baseline',evolutions:'baseline',evolution_rules:'baseline',error_catalog:'contract',art_assets:'contract',release_profiles:'control'};
export function pinned(key,{purpose='implementation'}={}){
 if(!['implementation','design'].includes(purpose)||manifest.production_ready!==false||manifest.deployment_allowed!==false||!Object.hasOwn(permitted,key))throw Error('schema v2 purpose/key denied');
 const row=manifest.catalogs.find(x=>x.path===dir+key+'.json');
 if(!row||row.role!==permitted[key]||(!['baseline','contract'].includes(row.role)&&purpose!=='design'))throw Error('catalog role denied '+key);
 const bytes=readFileSync(resolve(root,row.path));if(blobSha(bytes)!==row.git_blob_sha)throw Error('catalog drift '+key);return JSON.parse(bytes.toString('utf8')).data;
}
const canonicalId=(id,rows)=>{const row=rows.find(x=>x.id===id||x.canonical_id===id);if(!row)throw Error('unknown ID '+id);return row.canonical_id;};
export const canonicalResearchId=(id,rows=pinned('research',{purpose:'design'}))=>canonicalId(id,rows);
export const canonicalBreedingId=(id,rows=pinned('breeding'))=>canonicalId(id,rows);
export function loadSchemaV2(key,opts={}){
 const rows=pinned(key,opts);
 if(key==='research')return rows.map(({id,canonical_id,branch,branch_key,canonical_prerequisites,prerequisites,effect,levels,...rest})=>({...rest,id:canonical_id,legacy_id:id,branch:branch_key,prerequisites:canonical_prerequisites,levels:levels.map(({seconds,...l})=>l)}));
 if(key==='breeding')return rows.map(({id,canonical_id,child_species_weights,...rest})=>({...rest,id:canonical_id,legacy_id:id,child_species_weights:child_species_weights.map(({id,probability_bp})=>({id,probability_bp}))}));
 if(key==='enemies')return rows.map(({element,...r})=>r);
 if(key==='evolutions')return rows.map(({seconds,...r})=>r);
 return rows;
}
export function effectsAtLevel(row,n){
 if(row.effect_status!=='mapped_design_only')throw Error('unresolved research effect '+row.id);
 if(!Number.isInteger(n)||n<0||n>row.max_level)throw Error('invalid research level');
 if(n===0)return [];
 return row.effects.map(({values_by_level,...e})=>({...e,value:values_by_level[n-1]}));
}
export function errorMessage(row,locale,params={}){
 const key=locale==='vi-VN'?'message_vi':locale==='en-US'?'message_en':null;if(!key)throw Error('unsupported locale');
 const normalized={...params};for(const [old,next] of Object.entries(row.legacy_parameter_aliases||{})){if(Object.hasOwn(normalized,old)){if(Object.hasOwn(normalized,next)&&normalized[old]!==normalized[next])throw Error('parameter alias conflict');normalized[next]=normalized[old];delete normalized[old];}}
 for(const k of row.parameter_keys)if(!Object.hasOwn(normalized,k)||!['string','number'].includes(typeof normalized[k]))throw Error('missing error parameter '+k);
 return row[key].replace(/\{([a-zA-Z_][a-zA-Z0-9_]*)\}/g,(_,k)=>String(normalized[k]));
}
const chain={E1:['evolution_e1'],E2:['evolution_e1','evolution_e2'],E3:['evolution_e1','evolution_e2','evolution_e3'],EX:['evolution_e1','evolution_e2','evolution_e3','evolution_ex'],primordial:['evolution_e1','evolution_e2','evolution_e3','evolution_ex','evolution_primordial']};
// Necessary content gate only. No client-supplied flags or approval accepted in production.
export function evolutionContentGate(row,{featureFlags=manifest.feature_flags,contentFlags=manifest.content_release_policy?.flags??{},assets=pinned('art_assets'),currentExForm=null}={}){
 const tier=row.id==='EX_PRIMORDIAL_REFINE'?'primordial':row.tier,needed=chain[tier];
 if(!needed||featureFlags[row.feature]!==true||needed.at(-1)!==row.required_subflag||!needed.every(k=>contentFlags[k]===true))return {allowed:false,reason:'FEATURE_LOCKED'};
 const form=tier==='primordial'?currentExForm:row;
 if(!row.asset_approval_required||!form||!form.asset_id||(tier==='primordial'&&(form.tier!=='EX'||form.required_subflag!=='evolution_ex'))||!assets.some(x=>x.id===form.asset_id&&x.owner_id===form.id&&x.status==='approved'))return {allowed:false,reason:'ASSET_NOT_READY'};
 return {allowed:true,reason:null};
}
