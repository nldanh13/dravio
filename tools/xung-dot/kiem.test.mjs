import test from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { analyse, fetchAgain, plan, problemsOf } from './kiem.mjs';

test('tìm xung đột với main và giữa hai PR, không báo nhầm', () => {
  const dir = mkdtempSync(join(tmpdir(), 'xung-dot-'));
  try {
    const git = (...a) => execFileSync('git', ['-C', dir, '-c', 'user.name=t', '-c', 'user.email=t@t', ...a], { encoding: 'utf8' }).trim();
    const branch = (name, from, files) => {
      git('checkout', '-q', '-B', name, from);
      for (const [f, text] of Object.entries(files)) writeFileSync(join(dir, f), text);
      git('add', '.');
      git('commit', '-qm', name);
      return git('rev-parse', 'HEAD');
    };
    git('init', '-q', '-b', 'main');
    git('commit', '-qm', 'dau', '--allow-empty');
    const rows = Array.from({ length: 12 }, (_, i) => `dong ${i}`);
    const edit = (i, s) => rows.map((r, j) => (j === i ? s : r)).join('\n');
    const base = branch('main', 'HEAD', { 'chữ.txt': rows.join('\n'), 'b.txt': 'goc' });
    const prs = [
      { number: 1, sha: branch('mot', base, { 'chữ.txt': edit(0, 'mot') }) },
      { number: 2, sha: branch('hai', base, { 'chữ.txt': edit(0, 'hai') }) },
      { number: 3, sha: branch('ba', base, { 'chữ.txt': edit(11, 'ba') }) },
      { number: 4, sha: branch('bon', base, { 'b.txt': 'bon' }) },
    ];
    const main = branch('main', base, { 'b.txt': 'main moi' });
    const r = analyse(dir, main, prs);
    assert.deepEqual(r.withMain.filter((p) => p.conflicts.length), [{ number: 4, conflicts: ['b.txt'] }]);
    assert.deepEqual(r.pairs, [
      { a: 1, b: 2, shared: ['chữ.txt'], conflicts: ['chữ.txt'] },
      { a: 1, b: 3, shared: ['chữ.txt'], conflicts: [] },
      { a: 2, b: 3, shared: ['chữ.txt'], conflicts: [] },
    ]);
    assert.equal(problemsOf(3, r).length, 0);
    assert.match(problemsOf(1, r)[0].line, /#2/);
  } finally {
    rmSync(dir, { recursive: true, force: true });
  }
});

test('chỉ nhắc mới khi có xung đột mới', () => {
  const x = { keys: ['main:a'], line: '- a' };
  const y = { keys: ['9:b'], line: '- b' };
  assert.equal(plan(undefined, []).action, 'none');
  const first = plan(undefined, [x]);
  assert.equal(first.action, 'create');
  assert.equal(plan(first, [x]).action, 'none');
  const second = plan(first, [x, y]);
  assert.equal(second.action, 'create');
  assert.equal(plan(second, [x]).action, 'update');
  const cleared = plan(first, []);
  assert.equal(cleared.action, 'update');
  assert.equal(plan(cleared, []).action, 'none');
  assert.equal(plan(cleared, [x]).action, 'create');
});

test('gọi lại khi mạng đứt, trừ POST', async () => {
  const real = globalThis.fetch;
  let calls = 0;
  globalThis.fetch = async () => {
    if (++calls < 3) throw new TypeError('fetch failed');
    return { status: 200 };
  };
  try {
    assert.equal((await fetchAgain('x', { method: 'GET' }, 0)).status, 200);
    assert.equal(calls, 3);
    calls = 0;
    await assert.rejects(fetchAgain('x', { method: 'POST' }, 0));
    assert.equal(calls, 1);
  } finally {
    globalThis.fetch = real;
  }
});
