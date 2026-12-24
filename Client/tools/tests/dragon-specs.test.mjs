import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';

const root = new URL('../../../', import.meta.url);
const specs = readFileSync(new URL('Client/tools/models/dragon_specs.gd', root), 'utf8');
const profiles = JSON.parse(readFileSync(new URL('GameData/GCD-1.0/dragon_profiles.json', root), 'utf8')).data;
const rows = [...specs.matchAll(/"(DRG_\d+)":\s+spec = Spec\.new\(Rig\.(\w+), "([^"]+)", (Horn\.\w+), (Tail\.\w+), (Back\.\w+), (Ear\.\w+), [^[]+\[([^\]]*)\]/g)];

test('every species wears the colours of dragon_profiles.json', () => {
  assert.equal(rows.length, 30);
  for (const [, id, , colors] of rows) {
    const { base, accent } = profiles.find(p => p.id === id).palette;
    const used = colors.split(' ').map(c => '#' + c.toUpperCase());
    assert.equal(used[0], base, id + ' skin');
    assert.ok(used.includes(accent), id + ' accent ' + accent);
  }
});

test('no two species share a head or a tail within a family', () => {
  for (const rig of new Set(rows.map(r => r[2]))) {
    const family = rows.filter(r => r[2] === rig);
    assert.equal(family.length, 5, rig);
    assert.equal(new Set(family.map(r => r[4] + r[8])).size, 5, rig + ' heads');
    assert.equal(new Set(family.map(r => r[5])).size, 5, rig + ' tails');
  }
});
