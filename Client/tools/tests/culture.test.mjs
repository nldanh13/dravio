import assert from 'node:assert/strict';
import test from 'node:test';
import {findViolations} from '../check-culture.mjs';

test('flags culture-sensitive parsing, casing and decimal formatting', () => {
  const src = [
    'var a = float.Parse(text);',
    'var b = "island".ToUpper();',
    'string c = v.ToString("0.##");',
    'string d = n.ToString("N0");',
    'DateTime.TryParse(s, out var t);',
    'double e = Convert.ToDouble(s);',
  ].join('\n');
  assert.deepEqual(findViolations(src).map(v => v.line), [1, 2, 3, 4, 5, 6]);
});

test('accepts explicit providers, invariant casing, integer padding and comments', () => {
  const src = [
    'var a = float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);',
    'var b = key.ToUpperInvariant();',
    'string c = v.ToString("0.##", CultureInfo.InvariantCulture);',
    'string d = value.ToString("#,0", nfi);',
    'string e = minutes.ToString("00");',
    'string f = Guid.NewGuid().ToString("N");',
    '// float.Parse("1.5") in a comment is fine',
    'DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t);',
  ].join('\n');
  assert.deepEqual(findViolations(src), []);
});
