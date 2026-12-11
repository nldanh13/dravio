import {readFileSync} from 'node:fs';
import {resolve,dirname} from 'node:path';
import {fileURLToPath,pathToFileURL} from 'node:url';
import {createHash} from 'node:crypto';
const root=resolve(dirname(fileURLToPath(import.meta.url)),'..');
export const manifest=JSON.parse(readFileSync(resolve(root,'GameData/implementation-profile.json'),'utf8'));
export function blobSha(bytes){
 const normalized=Buffer.from(bytes.toString('utf8').replace(/\r\n/g,'\n'),'utf8');
 return createHash('sha1').update('blob '+normalized.length+'\0').update(normalized).digest('hex');
}
export function loadCatalog(key,{profile='release_candidate',purpose='implementation',role='baseline'}={}){
 if(profile!==manifest.profile||purpose!=='implementation'||manifest.deployment_allowed!==false||manifest.production_ready!==false)throw Error('Profile/purpose denied');
 if(typeof key!=='string'||!Object.hasOwn(manifest.lookup,key))throw Error('Unknown or blocked catalog: '+key);
 const path=manifest.lookup[key],row=manifest.catalogs.find(x=>x.path===path);
 if(!row||row.role!==role||!['baseline','contract'].includes(role))throw Error('Catalog role denied: '+key);
 const bytes=readFileSync(resolve(root,path));if(blobSha(bytes)!==row.git_blob_sha)throw Error('Catalog drift: '+key);
 return JSON.parse(bytes.toString('utf8'));
}
if(process.argv[1]&&import.meta.url===pathToFileURL(resolve(process.argv[1])).href){
 const args=process.argv.slice(2);try{
 if(args.length===1&&args[0]==='--list')console.log(JSON.stringify({profile:manifest.profile,production_ready:false,lookup:manifest.lookup,roles:Object.fromEntries(manifest.catalogs.map(x=>[x.path,x.role]))},null,2));
 else if(args.length===2&&['--catalog','--contract'].includes(args[0]))console.log(JSON.stringify(loadCatalog(args[1],{role:args[0]==='--catalog'?'baseline':'contract'}),null,2));
 else throw Error('Use --list, --catalog <key>, or --contract <key>. No production/overlay options.');
 }catch(e){console.error(e.message);process.exitCode=1;}
}
