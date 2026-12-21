import test from 'node:test';
import assert from 'node:assert/strict';
import {parseAapt2, parseManifestSource, evaluate, loadPolicy} from '../check-android-permissions.mjs';

const policy = loadPolicy();

test('aapt2 output: requested permissions only', () => {
  const out = `package: com.dravio.game
uses-permission: name='android.permission.INTERNET'
uses-permission: name='android.permission.ACCESS_NETWORK_STATE'
permission: com.dravio.game.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION
uses-permission: name='com.dravio.game.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION'
`;
  const perms = parseAapt2(out);
  assert.deepEqual(perms, ['android.permission.ACCESS_NETWORK_STATE', 'android.permission.INTERNET',
    'com.dravio.game.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION']);
  assert.equal(evaluate(perms, policy).ok, true);
});

test('a merged SDK permission fails the build', () => {
  const r = evaluate(['android.permission.INTERNET', 'android.permission.READ_PHONE_STATE',
    'android.permission.QUERY_ALL_PACKAGES', 'com.example.sdk.permission.C2D'], policy);
  assert.equal(r.ok, false);
  assert.deepEqual(r.denied.map(d => d.permission), ['android.permission.READ_PHONE_STATE', 'android.permission.QUERY_ALL_PACKAGES']);
  assert.deepEqual(r.unknown, ['com.example.sdk.permission.C2D']);
});

test('source manifest: tools:node="remove" is the fix, not a leak', () => {
  const xml = `<manifest xmlns:android="http://schemas.android.com/apk/res/android" xmlns:tools="http://schemas.android.com/tools">
  <uses-permission android:name="android.permission.INTERNET" />
  <uses-permission android:name="com.google.android.gms.permission.AD_ID" tools:node="remove" />
  <uses-permission android:name="android.permission.ACCESS_FINE_LOCATION"/>
</manifest>`;
  assert.deepEqual(parseManifestSource(xml), ['android.permission.ACCESS_FINE_LOCATION', 'android.permission.INTERNET']);
});

test('policy lists do not overlap', () => {
  for (const p of policy.allowed) assert.ok(!Object.hasOwn(policy.always_denied, p), p);
});
