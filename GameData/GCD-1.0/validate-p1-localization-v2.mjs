import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
import assert from 'node:assert/strict';
const result=JSON.parse(execFileSync(process.execPath,[fileURLToPath(new URL('../project-p1-localization.mjs',import.meta.url)),'check'],{encoding:'utf8'}));
assert.equal(result.data.records,519);assert.equal(result.data.keys,889);assert.equal(result.data.production_allowed,false);
console.log(JSON.stringify(result.data));
