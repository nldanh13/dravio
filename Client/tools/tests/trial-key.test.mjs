import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { execFileSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';
import { TRIAL_PASSWORD, TRIAL_USER, trialKeystore } from '../trial-key.mjs';

const digest = path => createHash('sha256').update(readFileSync(path)).digest('hex');

test('máy không có JDK vẫn tạo được khóa thử và lần sau dùng lại đúng khóa đó', t => {
  const home = mkdtempSync(join(tmpdir(), 'trial-home-'));
  t.after(() => rmSync(home, { recursive: true, force: true }));
  const env = { PATH: process.env.PATH, ProgramFiles: process.env.ProgramFiles };
  const keystore = trialKeystore(home, env);
  const first = digest(keystore);
  assert.equal(trialKeystore(home, env), keystore);
  assert.equal(digest(keystore), first);
  const listed = execFileSync('openssl', ['pkcs12', '-in', keystore, '-passin', 'pass:' + TRIAL_PASSWORD, '-nokeys'], { stdio: 'pipe' }).toString();
  assert.match(listed, new RegExp('friendlyName: ' + TRIAL_USER));
});
