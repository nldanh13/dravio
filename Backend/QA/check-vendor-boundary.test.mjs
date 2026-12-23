import test from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, mkdirSync, writeFileSync, rmSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { tmpdir } from 'node:os';
import { checkVendorBoundary } from './check-vendor-boundary.mjs';

test('vendor SDKs and outbound calls stay inside providers/', t => {
  const dir = mkdtempSync(join(tmpdir(), 'dravio-vendor-qa-'));
  t.after(() => rmSync(dir, { recursive: true, force: true }));
  const write = (path, value) => { mkdirSync(dirname(join(dir, path)), { recursive: true }); writeFileSync(join(dir, path), value); };
  const policy = { servers: ['Srv'], providers_dir: 'Srv/providers', infrastructure: ['pg'], provider_packages: ['vendor-push'],
    forbidden_outside_providers: ['\\bfetch\\s*\\('], loopback_tools: { 'Srv/local.mjs': 'health' },
    outbound_modules: { 'Srv/alerts.mjs': { vendors: ['Slack'], resilience: 'breaker' } } };
  write('Srv/alerts.mjs', "await fetch(hook, { signal: AbortSignal.timeout(5000) });");
  write('Srv/local.mjs', "await fetch('http://127.0.0.1:2568/healthz');");
  write('Srv/package.json', '{"dependencies":{"pg":"1","vendor-push":"1"}}');
  write('Srv/host.mjs', "import pg from 'pg';\nimport { x } from './providers/index.mjs';\nimport { y } from 'node:fs';\nimport {\n  a,\n  b,\n} from './multi.mjs';\nthrow Error(name + ' must come from ' + name);");
  write('Srv/providers/push.mjs', "import sdk from 'vendor-push';\nawait fetch('https://example.invalid');");
  write('Srv/test/a.test.mjs', "import sdk from 'vendor-push';");
  assert.deepEqual(checkVendorBoundary(dir, policy), []);
  write('Srv/package.json', '{"dependencies":{"pg":"1","vendor-push":"1","left-pad":"1"}}');
  write('Srv/local.mjs', "await fetch('https://api.example.invalid/x');");
  write('Srv/alerts.mjs', "await fetch(hook);");
  write('Srv/alliance.mjs', "const { send } = await import('vendor-push/client');\nimport tr from '@acme/translate';\nawait fetch(url);");
  assert.deepEqual(checkVendorBoundary(dir, policy), [
    'Srv/alerts.mjs: outbound module without AbortSignal.timeout',
    'Srv/alliance.mjs: imports @acme/translate (not registered)',
    'Srv/alliance.mjs: imports vendor-push outside providers/',
    'Srv/alliance.mjs: outbound call \\bfetch\\s*\\( outside providers/',
    'Srv/local.mjs: loopback tool fetches a non-loopback address',
    'Srv/package.json: left-pad is neither infrastructure nor a registered provider package',
  ]);
});
