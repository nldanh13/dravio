// Static guard for common ad SDK dependencies, identifiers, plugin names
// and source calls. Does not certify arbitrary binaries or final builds.
import { readFileSync,readdirSync,existsSync } from 'node:fs';
import { join,relative,resolve } from 'node:path';
import { fileURLToPath,pathToFileURL } from 'node:url';
const names=/(?:\bads\b|advertisement|admob|googlemobileads|applovin|levelplay|ironsource|unityads|audiencenetwork|vungle|chartboost|mintegral|pangle|facebookads)/i;
const source=/(?:UnityEngine\.Advertisements|Unity\.Services\.LevelPlay|GoogleMobileAds|AppLovinSdk|MaxSdk\.|IronSource\.|IronSourceAds|Android\.permission\.AD_ID|com\.google\.android\.gms\.permission\.AD_ID)/i;
export function checkAdFree(client) {
  const errors=[];
  for(const file of ['Packages/manifest.json','Packages/packages-lock.json']){
    const doc=JSON.parse(readFileSync(join(client,file),'utf8'));
    for(const pkg of Object.keys(doc.dependencies??{}))
      if(names.test(pkg)) errors.push(file+': '+pkg);
  }
  function walk(dir){
    if(!existsSync(dir))return;
    for(const f of readdirSync(dir,{withFileTypes:true})){
      const path=join(dir,f.name);
      if(f.isSymbolicLink())throw Error('Unexpected symlink in Assets');
      if(f.isDirectory()) {if(names.test(f.name))errors.push(relative(client,path));walk(path);continue;}
      if(!f.isFile()||f.name.endsWith('.meta'))continue;
      if(names.test(f.name))errors.push(relative(client,path));
      if(/(?:\.cs|AndroidManifest\.xml|\.gradle|\.gradle\.kts|\.plist)$/i.test(f.name)&&source.test(readFileSync(path,'utf8')))
        errors.push(relative(client,path)+': ad SDK/identifier marker');
    }
  }
  walk(join(client,'Assets'));
  return [...new Set(errors)].sort();
}
if(process.argv[1]&&import.meta.url===pathToFileURL(process.argv[1]).href){
  const client=resolve(fileURLToPath(new URL('../../Client',import.meta.url)));
  const errors=checkAdFree(client);
  console.log(JSON.stringify({status:errors.length?'FAIL':'PASS',scope:'static common ad SDK markers only',errors}));
  if(errors.length)process.exitCode=1;
}
