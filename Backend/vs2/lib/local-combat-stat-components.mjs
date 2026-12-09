import { readFileSync } from 'node:fs';
import { manifest,loadCatalog } from '../../../GameData/resolve-implementation.mjs';
import { compileStatComponents } from './combat-stat-components.mjs';
const schema=JSON.parse(readFileSync(new URL('../../../GameData/contracts/vertical-slice-v1/schema.json',import.meta.url),'utf8'));
if(schema.id!=='VERTICAL_SLICE_WIRE_V1'||schema.production_allowed!==false)throw Error('Unexpected local schema');
export const localStatComponents=compileStatComponents(manifest,loadCatalog,schema.endpoints['battle.resolve'].request.properties.payload.properties.stage_id.enum);
