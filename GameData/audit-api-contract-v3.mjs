// Inventory, not typed API generation or runtime approval.
import {readFileSync} from 'node:fs';
import {pathToFileURL} from 'node:url';
import assert from 'node:assert/strict';
export function audit(){
 const rows=JSON.parse(readFileSync(new URL('./GCD-1.0/screen_actions.json',import.meta.url))).data;
 const local=rows.filter(x=>!x.endpoint),remote=rows.filter(x=>x.endpoint);
 assert(local.every(x=>x.operation==='local'&&!x.request_id_required));
 const counts={};
 for(const x of remote){const p=counts[x.feature]??={remote:0,populated:0,empty:0};p.remote++;p[x.request_fields.length?'populated':'empty']++;}
 return {total:rows.length,local:local.length,remote:remote.length,counts,empty_remote:remote.filter(x=>!x.request_fields.length).map(x=>({id:x.id,endpoint:x.endpoint,phase:x.feature,status:'blocked_payload_review'})),p1:remote.filter(x=>x.feature==='P1').map(x=>({id:x.id,endpoint:x.endpoint,operation:x.operation,request_fields:x.request_fields,typed_contract_status:'unverified',required_evidence:['typed_request','typed_response','authorization','error_parameters','fixtures','version','transaction_or_read_semantics']}))};
}
if(process.argv[1]&&import.meta.url===pathToFileURL(process.argv[1]).href)console.log(JSON.stringify(audit(),null,2));
