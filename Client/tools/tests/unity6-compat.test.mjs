import test from 'node:test';
import assert from 'node:assert/strict';
import {execFileSync} from 'node:child_process';
import {readFileSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import {assertUiButtonLayoutMaxMembers, assertWrappingLayoutInputCalls} from '../check-unity6-compat.mjs';

// Mutate the actual project sources: no replacement Unity interfaces or stubs
// can silently keep these guards on an older version of the uGUI contract.
const button = readFileSync(new URL('../../Assets/_Project/UI/Kit/UiButton.cs', import.meta.url), 'utf8');
const wrapping = readFileSync(new URL('../../Assets/_Project/UI/Kit/WrappingLayoutGroup.cs', import.meta.url), 'utf8');

function getter(member) {
  return new RegExp(`public\\s+float\\s+${member}\\s*=>\\s*LayoutUtility\\.DefaultMaxSize\\s*;`);
}

function withoutGetter(source, member) {
  assert.match(source, getter(member), `The ${member} mutation must remove a real getter`);
  return source.replace(getter(member), '');
}

test('current custom layout sources declare the uGUI 2.6 maximum-size contract', () => {
  assert.equal(assertUiButtonLayoutMaxMembers(button), 2);
  assert.equal(assertWrappingLayoutInputCalls(wrapping), 2);
});

for (const member of ['maxWidth', 'maxHeight']) {
  test(`removing UiButton.${member} reproduces the missing-interface-member guard`, () => {
    assert.throws(() => assertUiButtonLayoutMaxMembers(withoutGetter(button, member)),
      new RegExp(`missing uGUI 2\\.6 ILayoutElement getter\\(s\\): ${member}`));
  });
}

test('comments, strings, fields, static members and nested types cannot substitute for UiButton getters', () => {
  const missing = withoutGetter(withoutGetter(button, 'maxWidth'), 'maxHeight');
  const declarations = 'public float maxWidth => 1; public float maxHeight => 1;';
  const decoys = [
    `// ${declarations}\n`,
    `/* ${declarations} */`,
    `const string Hint = "${declarations}";`,
    'public float maxWidth = 1; public float maxHeight = 1;',
    'public static float maxWidth => 1; public static float maxHeight => 1;',
    `class OtherLayout { ${declarations} }`,
  ];
  for (const decoy of decoys) {
    const mutated = missing.replace('public float minWidth', `${decoy}\n        public float minWidth`);
    assert.throws(() => assertUiButtonLayoutMaxMembers(mutated), /getter\(s\): maxWidth, maxHeight/);
  }
});

test('ordinary property getters and explicit interface getters satisfy the narrow declaration check', () => {
  const block = button
    .replace(getter('maxWidth'), 'public float maxWidth { get { return LayoutUtility.DefaultMaxSize; } }')
    .replace(getter('maxHeight'), 'public float maxHeight { get { return LayoutUtility.DefaultMaxSize; } }');
  assert.equal(assertUiButtonLayoutMaxMembers(block), 2);
  const explicit = button
    .replace(getter('maxWidth'), 'float ILayoutElement.maxWidth => LayoutUtility.DefaultMaxSize;')
    .replace(getter('maxHeight'), 'float UnityEngine.UI.ILayoutElement.maxHeight => LayoutUtility.DefaultMaxSize;');
  assert.equal(assertUiButtonLayoutMaxMembers(explicit), 2);
});

for (const [index, axis] of ['horizontal', 'vertical'].entries()) {
  test(`removing the ${axis} maximum argument rejects the old four-argument layout API`, () => {
    let seen = 0;
    const mutated = wrapping.replace(/LayoutUtility\.DefaultMaxSize\s*,/g, value => seen++ === index ? '' : value);
    assert.equal(seen, 2, 'The mutation must locate the two real layout maximum arguments');
    assert.notEqual(mutated, wrapping);
    assert.throws(() => assertWrappingLayoutInputCalls(mutated), /requires 5 arguments.*found 4/);
  });
}

test('layout argument counting handles nested calls and ignores comments and string literals', () => {
  assert.match(wrapping, /Mathf\.Min\(48, minimum\)/);
  const nested = wrapping.replace('Mathf.Min(48, minimum)', 'Mathf.Min(48, Mathf.Max(0, minimum))');
  const decoys = '\n// SetLayoutInputForAxis(1, 2, 3, 4);\n/* SetLayoutInputForAxis(1); */\n';
  const literal = 'const string Hint = "SetLayoutInputForAxis(1, 2, 3, 4)";\n';
  assert.equal(assertWrappingLayoutInputCalls(nested + decoys + literal), 2);
});

test('CLI reports source-check scope without claiming Unity compilation', () => {
  const script = fileURLToPath(new URL('../check-unity6-compat.mjs', import.meta.url));
  const result = JSON.parse(execFileSync(process.execPath, [script], {encoding: 'utf8'}));
  assert.equal(result.status, 'PASS');
  assert.equal(result.scope, 'static-source-only');
  assert.equal(result.unity_compilation, 'not_run');
  assert.equal(result.ui_button_maximum_getters, 2);
  assert.equal(result.wrapping_layout_input_calls, 2);
  assert.ok(result.csharp_files > 0);
  assert.ok(result.validated_meta_files > 0);
});
