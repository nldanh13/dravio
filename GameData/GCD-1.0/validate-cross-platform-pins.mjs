import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import {blobSha, loadCatalog} from '../resolve-implementation.mjs';

// Git blob pins must describe canonical LF content, not the checkout's EOL style.
const lf = Buffer.from('alpha\nbeta\n', 'utf8');
const crlf = Buffer.from('alpha\r\nbeta\r\n', 'utf8');
assert.equal(blobSha(lf), blobSha(crlf), 'CRLF checkout must hash like LF checkout');

// Exercise the real resolver path as well as the isolated hash helper.
const dragons = loadCatalog('dragons');
assert.ok(Array.isArray(dragons.data) && dragons.data.length > 0, 'pinned dragons catalog resolves');
const source = readFileSync(fileURLToPath(new URL('../../Backend/vs1/lib/mutation-wire.mjs', import.meta.url)));
assert.equal(blobSha(source), 'dd0a0a5d734cafe02b4a6e2cb79ea850e803910f', 'backend wire pin');

console.log('PASS cross-platform Git blob pin normalization');
