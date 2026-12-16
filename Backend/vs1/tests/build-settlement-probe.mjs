// Emit only for the rollback-only tutorial test. Reconstruct the old body
// from the reviewed delta. The migration checks its original hash in SQL.
import assert from 'node:assert/strict';
import {guardedBuildSettlement} from '../lib/fixture-inspection.mjs';

const migration=guardedBuildSettlement();
assert.ok(migration.startsWith('begin;\n')&&migration.endsWith('commit;\n'));
const body=migration.slice('begin;\n'.length,-'commit;\n'.length);
const feed=body.match(/^create or replace function game\.run_local_manual_feed\([\s\S]*?^\$\$;/m)[0];
const original=feed.replace(/^ -- Transfer a due starter farm .*\r?\n perform game\.settle_builds\(p_uid,at_time\);\r?\n/m,'');
assert.notEqual(original,feed);
process.stdout.write(`savepoint settlement_test;
create temp table settlement_before as select * from game.accounts;
${original}
${body}
select ok(not exists(select * from settlement_before except select * from game.accounts),
 'updating the original feed function preserves the completed island revision');
rollback to settlement_test;
`);
