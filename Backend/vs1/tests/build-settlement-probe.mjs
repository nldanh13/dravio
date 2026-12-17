// Emit only for the rollback-only tutorial test. Reconstruct the old body
// from the reviewed delta. The migration checks its original hash in SQL.
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {guardedBuildSettlement,guardedQuestProgress} from '../lib/fixture-inspection.mjs';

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

// Recreate the reviewed earned-only function and exercise the operator patch
// inside the same rollback-only completed island, without changing its data.
const earned=readFileSync(new URL('../schema/012_local_inventory.sql',import.meta.url),'utf8')
 .match(/^create function game\.p1_quests\([\s\S]*?^\$\$;/m)[0].replace('create function','create or replace function');
// 015 journals egg removals. Exercise the exact reviewed 014 source in
// this savepoint only, keeping the operator's legacy fingerprint check.
const journal014=readFileSync(new URL('../schema/009_tutorial_farm.sql',import.meta.url),'utf8')
 .match(/^create function game\.local_farm_journal\([\s\S]*?^\$\$;/m)[0].replace('create function','create or replace function');
const upgrade=guardedQuestProgress('ordered');
assert.ok(upgrade.startsWith('begin;\n')&&upgrade.endsWith('commit;\n'));
process.stdout.write(`savepoint progress_patch;
create temp table progress_before as select * from game.accounts;
${earned}
${journal014}
${upgrade.slice('begin;\n'.length,-'commit;\n'.length)}
select ok(not exists(select * from progress_before except select * from game.accounts),
 'quest projection upgrade preserves the island revision');
select ok((select game.p1_quests(uid,now()) from game.accounts) @> '[{"quest_id":"QST_051","progress":50,"claimable":false}]'::jsonb,
 'upgraded island exposes the already-recorded feed without replay');
rollback to progress_patch;
`);
