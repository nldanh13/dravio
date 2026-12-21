import test from 'node:test';
import assert from 'node:assert/strict';
import { check } from '../check-ui-lifetime.mjs';

const loc = ['Core/Loc.cs', 'public static class Loc { public static event Action<Lang> Changed; }'];

test('static event subscriptions must be named and removed in the same file', () => {
  assert.deepEqual(check([loc, ['A.cs', 'class A { void Awake() { Loc.Changed += OnLang; } void OnDestroy() { Loc.Changed -= OnLang; } }']]), []);
  assert.match(check([loc, ['B.cs', 'class B { void Awake() { Loc.Changed += _ => Relabel(); } }']])[0], /B\.cs:1: Loc\.Changed \+= lambda/);
  assert.match(check([loc, ['C.cs', 'class C { void Awake() { Loc.Changed += OnLang; } }']])[0], /không gỡ/);
  assert.match(check([loc, ['D.cs', 'class D { void Awake() { ctx.State.Changed += Refresh; } }']])[0], /State\.Changed/);
});

test('instance events of owned children and comments are not flagged', () => {
  assert.deepEqual(check([loc, ['E.cs', 'class E { void Awake() { _search.Changed += q => Filter(q); /* Loc.Changed += x => y; */ } }']]), []);
  assert.deepEqual(check([loc, ['F.cs', 'class F { string s = "Loc.Changed += _ => 1;"; }']]), []);
});

test('async void and raw vibration are refused', () => {
  const problems = check([['G.cs', 'class G { async void Start() { Handheld.Vibrate(); } }']]);
  assert.equal(problems.length, 2);
  assert.match(problems.join('\n'), /async void/);
  assert.match(problems.join('\n'), /Haptics/);
});
