import assert from 'node:assert/strict';
import test from 'node:test';
import {findViolations} from '../check-runtime-hygiene.mjs';

test('flags rich text, TextMeshPro and main-thread disk writes', () => {
  const src = [
    'label.supportRichText = true;',
    'using TMPro;',
    'PlayerPrefs.Save();',
    'File.WriteAllText(path, json);',
    'var t = go.AddComponent<Text>();',
  ].join('\n');
  assert.deepEqual(findViolations(src, 'UI/Screens/ChatScreen.cs').map(v => v.line), [1, 2, 3, 4, 5]);
});

test('accepts disabled rich text, allowlisted saves and comments', () => {
  const src = [
    'var t = go.AddComponent<Text>();',
    't.supportRichText = false;',
    '// PlayerPrefs.Save(); in a comment is fine',
    'PlayerPrefs.SetInt("volume", 3);',
  ].join('\n');
  assert.deepEqual(findViolations(src, 'UI/Screens/ChatScreen.cs'), []);
  assert.deepEqual(findViolations('PlayerPrefs.Save();', 'UI/Navigation/SettingsStore.cs'), []);
  assert.deepEqual(findViolations('File.WriteAllBytes(p, b);', 'UI/Media/PortraitService.cs'), []);
});
