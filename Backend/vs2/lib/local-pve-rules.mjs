import { readFileSync } from 'node:fs';
import { manifest,loadCatalog } from '../../../GameData/resolve-implementation.mjs';
import { decodeSliceRequest } from '../../vs1/lib/slice-contract.mjs';
import { compilePveRules,preflightNewPve } from './pve-preflight.mjs';
const schema=JSON.parse(readFileSync(new URL('../../../GameData/contracts/vertical-slice-v1/schema.json',import.meta.url),'utf8'));
if(schema.id!=='VERTICAL_SLICE_WIRE_V1'||schema.production_allowed!==false)throw Error('Unexpected local wire contract');
const stages=schema.endpoints['battle.resolve'].request.properties.payload.properties.stage_id.enum;
export const localPveRules=compilePveRules(manifest,loadCatalog,stages);
export function checkLocalPveCandidate(account,raw){
 return preflightNewPve(localPveRules,account,decodeSliceRequest('battle.resolve',raw));
}
