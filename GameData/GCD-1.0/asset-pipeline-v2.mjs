// Offline spec manifest, NOT a bundle build; no approved assets currently.
import {loadCatalog,manifest} from '../resolve-implementation.mjs';
import {pathToFileURL} from 'node:url';
const data=(k,role='contract')=>loadCatalog(k,{role}).data;
export function plan({features=manifest.feature_flags,subflags=manifest.content_release_policy.flags,includeSpec=false}={}){
 const art=data('art_assets'),spec=data('animation_specs'),kf=data('animation_keyframes'),map=new Map(art.map(x=>[x.id,x]));
 const eligible=x=>features[x.feature]===true&&(!x.required_subflag||subflags[x.required_subflag]===true)&&(includeSpec||x.status==='approved');
 const can=(x,seen=new Set())=>{if(!x||!eligible(x)||seen.has(x.id))return false;return x.dependencies.every(id=>can(map.get(id),new Set([...seen,x.id])));};
 const selected=art.filter(x=>can(x)),clips=new Map();
 for(const x of selected){const p=x.animation_profile;if(!p||p.inherit_from_asset_id)continue;const key=p.rig_code;let set=clips.get(key);if(!set){set=new Set();clips.set(key,set);}
 for(const clip of spec.clip_sets[p.base_clip_set])set.add(clip);if(p.boss_extra)for(const clip of spec.clip_sets.boss_extra)set.add(clip);
 if(p.extended_catalog)for(const c of kf.clips)if(features[c.phase]===true&&c.families.includes(key))set.add(c.name);}
 return {mode:includeSpec?'spec_plan':'approved_assets_only',asset_ids:selected.map(x=>x.id),rig_clips:Object.fromEntries([...clips].map(([k,v])=>[k,[...v].sort()])),not_build_artifacts:true};
}
if(process.argv[1]&&import.meta.url===pathToFileURL(process.argv[1]).href)console.log(JSON.stringify(plan({includeSpec:process.argv.includes('--spec'),subflags:process.argv.includes('--e1-candidate')?{...manifest.content_release_policy.flags,evolution_e1:true}:manifest.content_release_policy.flags}),null,2));
