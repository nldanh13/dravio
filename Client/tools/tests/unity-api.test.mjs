import test from 'node:test';
import assert from 'node:assert/strict';
import {scan} from '../check-unity-api.mjs';

test('bắt API lỗi thời trong mã', () => {
  assert.equal(scan('var id = root.GetInstanceID();').length, 1);
  assert.equal(scan('FindObjectsByType<Light>(FindObjectsSortMode.None)').length, 1);
  assert.equal(scan('#if UNITY_EDITOR || DEVELOPMENT_BUILD').length, 1);
  assert.equal(scan('var a = Assembly.LoadFrom(file);').length, 1);
  assert.equal(scan('var x = FindObjectOfType<Camera>();').length, 1);
});

test('bỏ qua chú thích, chuỗi và API thay thế', () => {
  assert.equal(scan('// thay GetInstanceID() bằng hash').length, 0);
  assert.equal(scan('var s = "Assembly.LoadFrom(x)";').length, 0);
  assert.equal(scan('FindObjectsByType<Light>()').length, 0);
  assert.equal(scan('CurrentAssemblies.LoadFromPath(file)').length, 0);
  assert.equal(scan('#if UNITY_EDITOR || DEBUG').length, 0);
});
