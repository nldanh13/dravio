import { loadCatalog } from '../../../GameData/resolve-implementation.mjs';
import { pathToFileURL } from 'node:url';
import { resolve } from 'node:path';
const required=['gold','food','wood','stone','crystal','diamond'];
export function openingWallet(){
  const rows=loadCatalog('resources').data;
  if(!Array.isArray(rows)||rows.length!==required.length)throw Error('Unexpected resource catalog');
  const out=Object.create(null);
  for(const row of rows){
    if(!required.includes(row.id)||Object.hasOwn(out,row.id)||!Number.isSafeInteger(row.initial)||row.initial<0)throw Error('Invalid opening resource');
    out[row.id]=row.initial;
  }
  return out;
}
if(process.argv[1]&&import.meta.url===pathToFileURL(resolve(process.argv[1])).href)console.log(JSON.stringify(openingWallet()));
