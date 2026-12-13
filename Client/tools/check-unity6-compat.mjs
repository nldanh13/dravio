import assert from 'node:assert/strict';
import {existsSync, readFileSync, readdirSync, realpathSync} from 'node:fs';
import {dirname, resolve} from 'node:path';
import {fileURLToPath} from 'node:url';

const toolsDir = dirname(fileURLToPath(import.meta.url));

// These two targeted source checks cover the uGUI 2.6 API changes used by our
// custom layout components. They do not parse/type-check all C# or replace an
// Editor compile. Contract: https://docs.unity.cn/Packages/com.unity.ugui@2.6/api/UnityEngine.UI.ILayoutElement.html
// and https://docs.unity.cn/Packages/com.unity.ugui@2.6/api/UnityEngine.UI.LayoutGroup.html
function codeOnly(source) {
  return source.replace(/@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*'|\/\/[^\r\n]*|\/\*[\s\S]*?\*\//g,
    value => value.replace(/[^\r\n]/g, ' '));
}

function braceDepth(source, end) {
  let depth = 0;
  for (let i = 0; i < end; i++) {
    if (source[i] === '{') depth++;
    else if (source[i] === '}') depth--;
  }
  return depth;
}

export function assertUiButtonLayoutMaxMembers(source) {
  const code = codeOnly(source);
  const declaration = /\bclass\s+UiButton\s*:\s*([^{}]+)\{/.exec(code);
  assert.ok(declaration && /\bILayoutElement\b/.test(declaration[1]),
    'UiButton layout source guard requires its direct ILayoutElement implementation; review this check if refactoring it');
  const start = declaration.index + declaration[0].length;
  let end = start, depth = 1;
  for (; end < code.length && depth > 0; end++) {
    if (code[end] === '{') depth++;
    else if (code[end] === '}') depth--;
  }
  assert.equal(depth, 0, 'UiButton source guard could not locate the class body');
  const body = code.slice(start, end - 1);
  const missing = ['maxWidth', 'maxHeight'].filter(member => {
    const getter = new RegExp(`\\b(?:public\\s+(?:(?:virtual|override|sealed|new)\\s+)*float\\s+${member}|float\\s+(?:UnityEngine\\.UI\\.)?ILayoutElement\\.${member})\\s*(?:=>|\\{\\s*get\\b)`, 'g');
    return ![...body.matchAll(getter)].some(match => braceDepth(body, match.index) === 0);
  });
  assert.deepEqual(missing, [], `UiButton is missing uGUI 2.6 ILayoutElement getter(s): ${missing.join(', ')}. Run the Unity Editor for compilation validation.`);
  return 2;
}

export function assertWrappingLayoutInputCalls(source) {
  const code = codeOnly(source);
  const calls = [...code.matchAll(/\bSetLayoutInputForAxis\s*\(/g)];
  assert.ok(calls.length > 0, 'WrappingLayoutGroup source guard found no SetLayoutInputForAxis calls; review this check if refactoring it');
  for (const call of calls) {
    const start = call.index + call[0].length;
    let depth = 0, commas = 0, end = start;
    for (; end < code.length; end++) {
      const ch = code[end];
      if (ch === ')' && depth === 0) break;
      if ('([{'.includes(ch)) depth++;
      else if (')]}'.includes(ch)) depth--;
      else if (ch === ',' && depth === 0) commas++;
    }
    assert.ok(end < code.length && depth === 0, 'WrappingLayoutGroup source guard found an unbalanced layout call');
    const count = code.slice(start, end).trim() ? commas + 1 : 0;
    assert.equal(count, 5,
      `WrappingLayoutGroup SetLayoutInputForAxis requires 5 arguments in uGUI 2.6 (min, max, preferred, flexible, axis); found ${count}. Run the Unity Editor for compilation validation.`);
  }
  return calls.length;
}

export function checkUnity6Compatibility(clientDir = resolve(toolsDir, '..')) {
  const projectVersionPath = resolve(clientDir, 'ProjectSettings', 'ProjectVersion.txt');
  assert.ok(existsSync(projectVersionPath), 'Client/ProjectSettings/ProjectVersion.txt is required');
  const projectVersion = readFileSync(projectVersionPath, 'utf8').match(/^m_EditorVersion:\s*(\S+)/m)?.[1];
  assert.ok(projectVersion?.startsWith('6000.'), `Unity 6 project version required, got ${projectVersion ?? 'missing'}`);

  const sourceRoot = resolve(clientDir, 'Assets', '_Project');
  const files = [], metas = [];
  function walk(dir) {
    for (const entry of readdirSync(dir, {withFileTypes: true})) {
      const path = resolve(dir, entry.name);
      if (entry.isDirectory()) walk(path);
      else if (entry.isFile() && entry.name.endsWith('.cs')) files.push(path);
      else if (entry.isFile() && entry.name.endsWith('.meta')) metas.push(path);
    }
  }
  walk(sourceRoot);

  const guids = new Map();
  for (const path of metas) {
    const guid = readFileSync(path, 'utf8').match(/^guid:[ \t]*([a-f0-9]{32})[ \t]*\r?$/m)?.[1];
    assert.ok(guid, `Invalid Unity GUID: ${path}`);
    assert.ok(!guids.has(guid), `Duplicate Unity GUID: ${path} and ${guids.get(guid)}`);
    guids.set(guid, path);
  }
  const legacy = [];
  for (const path of files) {
    const text = readFileSync(path, 'utf8');
    if (/\bFindObjects?OfType\s*</.test(text)) legacy.push(path);
  }
  assert.deepEqual(legacy, [], `legacy Unity object lookup remains: ${legacy.join(', ')}`);
  const buttonMembers = assertUiButtonLayoutMaxMembers(readFileSync(resolve(sourceRoot, 'UI/Kit/UiButton.cs'), 'utf8'));
  const layoutCalls = assertWrappingLayoutInputCalls(readFileSync(resolve(sourceRoot, 'UI/Kit/WrappingLayoutGroup.cs'), 'utf8'));
  return {status: 'PASS', scope: 'static-source-only', unity_compilation: 'not_run', unity: projectVersion,
    csharp_files: files.length, legacy_object_lookups: 0, validated_meta_files: metas.length,
    ui_button_maximum_getters: buttonMembers, wrapping_layout_input_calls: layoutCalls};
}

if (process.argv[1] && existsSync(process.argv[1]) && realpathSync(process.argv[1]) === realpathSync(fileURLToPath(import.meta.url)))
  console.log(JSON.stringify(checkUnity6Compatibility()));
