import test from 'node:test';
import assert from 'node:assert/strict';
import { mkdtemp, mkdir, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { checkWorkflow, checkUnityManifest, checkAll as toolchain } from '../check-toolchain.mjs';
import { materialUses, resourcesProblems, checkAll as hygiene } from '../check-runtime-hygiene.mjs';

const lock = { node: '22', dotnet: '8.0.x', unity: '6000.6.10f1' };

test('workflows: versions match the lock, actions use tags, npm uses the lockfile', () => {
  const good = `steps:
  - uses: actions/checkout@v4
  - uses: actions/setup-node@v4
    with:
      node-version: '22'
  - uses: game-ci/unity-test-runner@v4
    with:
      unityVersion: 6000.6.10f1
  - run: npm ci --ignore-scripts`;
  assert.deepEqual(checkWorkflow('ok.yml', good, lock), []);
  const bad = `steps:
  - uses: actions/checkout@main
  - uses: actions/setup-dotnet@v4
    with:
      dotnet-version: '9.0.x'
      node-version: 20
  - run: npm install`;
  assert.equal(checkWorkflow('bad.yml', bad, lock).length, 4);
  assert.deepEqual(checkUnityManifest({ dependencies: { a: '1.0.0', b: 'latest', c: 'https://x/y.git' } }).length, 2);
});

test('.material is refused in code, allowed in strings and comments', () => {
  assert.deepEqual(materialUses('r.material.color = c;\n// r.material\nvar s = "x.material";\nr.sharedMaterial = m;\nr.materials[0] = m;'), [1, 5]);
});

test('Resources: closed list, single folder, byte budget', async () => {
  const base = await mkdtemp(join(tmpdir(), 'res-'));
  try {
    const folder = 'Client/Assets/_Project/Resources';
    await mkdir(join(base, folder, 'Fonts'), { recursive: true });
    await mkdir(join(base, 'Client/Assets/Other/Resources'), { recursive: true });
    await writeFile(join(base, folder, 'Fonts/a.ttf'), Buffer.alloc(10));
    await writeFile(join(base, folder, 'Big.png'), Buffer.alloc(10));
    await writeFile(join(base, 'Client/Assets/Other/Resources/x.txt'), 'x');
    const problems = resourcesProblems({ folder, maxBytes: 15, maxFiles: 5, allowed: ['Fonts'] }, base);
    assert.equal(problems.length, 3, problems.join('\n'));
  } finally { await rm(base, { recursive: true, force: true }); }
});

test('repository passes both locks', () => {
  assert.deepEqual(toolchain(), []);
  assert.deepEqual(hygiene(), []);
});
