// Executed only by run-local after the real fresh schema and pgTAP/lint pass.
// Read-only proof of Docker/project binding and current SQL inspection.
import assert from 'node:assert/strict';
import {diagnose,parseArguments} from '../dev/fixture-doctor.mjs';
const [project,container]=process.argv.slice(2);
assert.equal(project,process.env.DRAVIO_VS1_DISPOSABLE);
let result,stage='inspect';
try{
 result=await diagnose(parseArguments(['--project',project,'--container',container]));
 stage='verify_current_schema';
 assert.equal(result.schema,'current_015');assert.equal(result.migration,'already_applied');
 assert.equal(result.manual_care_migration,'already_applied');assert.equal(result.manual_feeds,0);
 assert.equal(result.quest_progress,'visible');assert.equal(result.mode,'inspect');assert.equal(result.enrollment,'empty');
 assert.equal(result.pending_requests,0);
 console.log(JSON.stringify({status:'PASS',fixture_doctor:result,scope:'fresh disposable current schema; no migration applied, no enrollment renewed'}));
}catch(error){
 console.error(JSON.stringify({status:'FAIL',fixture_doctor_stage:stage,reason:error.safeCode??'ASSERTION_FAILED',result}));
 process.exitCode=1;
}
