// Check the demo subset and disposable local placement geometry. Never write a catalog.
import {readFileSync} from 'node:fs';
import {dirname, resolve} from 'node:path';
import {fileURLToPath, pathToFileURL} from 'node:url';
import {isDeepStrictEqual} from 'node:util';
import {loadCatalog, manifest} from '../../GameData/resolve-implementation.mjs';
import {farmRules} from '../../Backend/vs1/lib/tutorial-farm-rules.mjs';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '../..');
export const clientPath = 'Client/Assets/_Project/Domain/State/BuildingCatalog.cs';
export const placementPath = 'Client/Assets/_Project/Domain/Presenters/LocalBuildPlacement.cs';
const subset = ['BLD_001', 'BLD_003', 'BLD_004', 'BLD_005', 'BLD_006', 'BLD_007', 'BLD_008', 'BLD_010', 'BLD_011'];
const levelCount = 12;
const sourcePaths = {
  buildings: 'GameData/GCD-1.0/buildings.json',
  building_levels: 'GameData/GCD-1.0/building_levels_release.json',
  hq_levels: 'GameData/GCD-1.0/hq_levels_release.json',
};

function requireValue(condition, message) {
  if (!condition) throw Error(message);
}

// This is a deliberately small reader for Fill's literal C# data, not an evaluator.
// Every token in the method must be consumed; new syntax cannot silently escape the check.
function readClient(source) {
  const tokens = source.match(/\/\/[^\r\n]*|\/\*[\s\S]*?\*\/|"(?:\\.|[^"\\])*"|\d+(?:\.\d+)?[dDfFlL]?|[A-Za-z_]\w*|\s+|./g)
    .filter(token => !/^\s+$|^\/\/|^\/\*/.test(token));
  const starts = tokens.flatMap((token, i) =>
    token === 'void' && tokens.slice(i, i + 5).join(' ') === 'void Fill ( ) {' ? [i + 5] : []);
  requireValue(starts.length === 1, 'Expected one literal BuildingCatalog.Fill method');
  let i = starts[0];
  const take = expected => {
    requireValue(tokens[i] === expected, `Unsupported BuildingCatalog syntax at token ${i}: expected ${expected}, got ${tokens[i]}`);
    i++;
  };
  const string = () => {
    requireValue(/^"/.test(tokens[i] ?? ''), `Expected a string literal at token ${i}`);
    return JSON.parse(tokens[i++]);
  };
  const number = () => {
    requireValue(/^\d+(?:\.\d+)?[dDfFlL]?$/.test(tokens[i] ?? ''), `Expected a number literal at token ${i}`);
    const value = Number(tokens[i++].replace(/[dDfFlL]$/, ''));
    requireValue(Number.isFinite(value) && Math.abs(value) <= Number.MAX_SAFE_INTEGER, 'Unsafe numeric literal');
    return value;
  };
  const boolean = () => {
    requireValue(['true', 'false'].includes(tokens[i]), `Expected a boolean literal at token ${i}`);
    return tokens[i++] === 'true';
  };
  const cost = () => {
    take('C'); take('(');
    const values = {};
    while (tokens[i] !== ')') {
      take('(');
      const resource = string(); take(',');
      const amount = number(); take(')');
      requireValue(!Object.hasOwn(values, resource), `Duplicate cost resource ${resource}`);
      values[resource] = amount;
      if (tokens[i] !== ')') take(',');
    }
    take(')');
    return values;
  };
  const propertyReaders = {
    Category: string, UnlockHq: number, MaxInstances: number,
    Prebuilt: boolean, FirstBuildFree: boolean,
    SecondInstanceHq: number, SecondInstanceCost: cost,
  };
  const definitions = [];
  while (tokens[i] !== '}') {
    take('Add'); take('('); take('new'); take('BuildingDef'); take('(');
    const TypeId = string(); take(',');
    take('new'); take('Text2'); take('(');
    const NameVi = string(); take(','); const NameEn = string(); take(')'); take(',');
    const Produces = tokens[i] === 'null' ? (i++, null) : string(); take(',');
    const MaxLevel = number(); take(','); const Footprint = number(); take(',');
    take('new'); take('['); take(']'); take('{');
    const levels = [];
    while (tokens[i] !== '}') {
      take('L'); take('(');
      const Level = number(); take(','); const MinHq = number(); take(',');
      const Steps = number(); take(','); const CostEachStep = cost(); take(',');
      const SecondsEachStep = number(); take(','); const RatePerHour = number(); take(',');
      const Capacity = number(); take(','); const Protection = number(); take(')');
      levels.push({Level, MinHq, Steps, CostEachStep, SecondsEachStep, RatePerHour, Capacity, Protection});
      if (tokens[i] !== '}') take(',');
    }
    take('}'); take(')'); take('{');
    const properties = {};
    while (tokens[i] !== '}') {
      const property = tokens[i++];
      requireValue(Object.hasOwn(propertyReaders, property), `Unknown BuildingDef property ${property}`);
      requireValue(!Object.hasOwn(properties, property), `Duplicate BuildingDef property ${property}`);
      take('='); properties[property] = propertyReaders[property]();
      if (tokens[i] !== '}') take(',');
    }
    requireValue(Object.keys(properties).length === Object.keys(propertyReaders).length, `Missing BuildingDef properties for ${TypeId}`);
    take('}'); take(')'); take(';');
    definitions.push({TypeId, NameVi, NameEn, Produces, MaxLevel, Footprint, ...properties, levels});
  }
  take('}');
  const constant = (type, name) => {
    const matches = tokens.flatMap((token, index) =>
      token === 'public' && tokens.slice(index, index + 5).join(' ') === `public const ${type} ${name} =` ? [index + 5] : []);
    requireValue(matches.length === 1, `Expected one ${name} constant`);
    i = matches[0];
    const value = type === 'string' ? string() : number();
    take(';');
    return value;
  };
  return {definitions, constants: {
    Hq: constant('string', 'Hq'), Warehouse: constant('string', 'Warehouse'),
    IslandSize: constant('int', 'IslandSize'), UnlockedGrid: constant('int', 'UnlockedGrid'),
  }};
}

function readSources() {
  const catalogs = {};
  const provenance = [];
  for (const [key, path] of Object.entries(sourcePaths)) {
    requireValue(manifest.lookup[key] === path, `Release alias changed: ${key}`);
    catalogs[key] = loadCatalog(key).data;
    const row = manifest.catalogs.find(entry => entry.path === path);
    provenance.push({key, path, role: row.role, git_blob_sha: row.git_blob_sha});
  }
  return {catalogs, provenance};
}

const nonzeroCost = cost => Object.fromEntries(Object.entries(cost).filter(([, amount]) => amount !== 0));

// These are the island_grid and build_defs inputs used by 011_local_build.sql.
// Square geometry is necessary for the client's rotation-independent overlap test.
function checkPlacement(source, definitions, compare) {
  const code = source.replace(/\/\/[^\r\n]*|\/\*[\s\S]*?\*\//g, '').replace(/\s+/g, ' ');
  const grid = code.match(/public const int GridSize = (\d+);/);
  const extra = code.match(/if \(definition == "(BLD_\d+)"\) size = (\d+); else size = BuildingCatalog\.P1\.Get\(definition\)\?\.Footprint \?\? 0;/);
  requireValue(grid && extra, 'Expected a literal LocalBuildPlacement grid and server-only footprint');
  const fixture = farmRules();
  const expansions = loadCatalog('island_expansions').data.filter(row => row.id === 'EXP_001');
  requireValue(expansions.length === 1, 'Expected exactly one EXP_001 expansion');
  const path = manifest.lookup.island_expansions;
  compare('EXP_001', 'GridSize', [Number(grid[1]), Number(grid[1])], expansions[0].grid, path, 'EXP_001');
  compare('EXP_001', 'island_grid', fixture.island_grid, expansions[0].grid, path, 'EXP_001');

  const footprints = definitions.map(row => [row.TypeId, row.Footprint]);
  footprints.push([extra[1], Number(extra[2])]);
  compare('placement', 'definitions', footprints.map(([id]) => id).sort(), Object.keys(fixture.build_defs).sort(),
    'Backend/vs1/lib/tutorial-farm-rules.mjs', 'build_defs');
  for (const [id, size] of footprints) {
    const building = fixture.build_defs[id];
    if (building) compare(id, 'placement.footprint', [size, size], building.footprint, 'buildings', id);
  }
  return {client_path: placementPath, expansion: 'EXP_001', grid: fixture.island_grid,
    definitions: footprints.length, source: {path, git_blob_sha: manifest.catalogs.find(row => row.path === path).git_blob_sha}};
}

export function auditBuildingCatalog(source = readFileSync(resolve(root, clientPath), 'utf8'),
  placementSource = readFileSync(resolve(root, placementPath), 'utf8')) {
  const {catalogs, provenance} = readSources();
  const {definitions, constants} = readClient(source);
  const conflicts = [];
  const compare = (id, field, actual, expected, catalog, sourceId) => {
    if (!isDeepStrictEqual(actual, expected)) conflicts.push({
      id, field, client_value: actual, source_value: expected,
      source: {path: sourcePaths[catalog] ?? catalog, id: sourceId},
    });
  };
  const uniqueRow = (catalog, predicate, id) => {
    const rows = catalogs[catalog].filter(predicate);
    requireValue(rows.length === 1, `Expected exactly one ${catalog} row for ${id}`);
    return rows[0];
  };
  const hq = level => uniqueRow('hq_levels', row => row.id === level, level);
  compare('subset', 'TypeId', definitions.map(row => row.TypeId).sort(), [...subset].sort(), clientPath, 'existing 9-building demo subset');
  for (const id of subset) {
    const matches = definitions.filter(row => row.TypeId === id);
    if (matches.length !== 1) continue; // The subset conflict above records missing/duplicate definitions.
    const actual = matches[0];
    const building = uniqueRow('buildings', row => row.id === id, id);
    requireValue(building.feature === 'P1', `Non-P1 source for ${id}`);
    requireValue(building.footprint.length === 2 && building.footprint[0] === building.footprint[1], `Unsupported non-square footprint for ${id}`);
    const expected = {
      NameVi: building.name_vi, Produces: building.produces, MaxLevel: building.max_level,
      Footprint: building.footprint[0], UnlockHq: building.unlock_hq, MaxInstances: building.max_instances,
      Prebuilt: building.prebuilt, FirstBuildFree: building.first_build_free,
      SecondInstanceHq: building.second_instance?.hq ?? 0,
      SecondInstanceCost: building.second_instance?.cost ?? {},
    };
    for (const [field, value] of Object.entries(expected)) compare(id, field, actual[field], value, 'buildings', id);
    compare(id, 'levels.length', actual.levels.length, levelCount, clientPath, 'existing levels 1-12');
    for (let level = 1; level <= Math.min(levelCount, actual.levels.length); level++) {
      let fields, catalog, sourceId;
      if (id === 'BLD_001') {
        // HQ rows describe the NEXT upgrade. Level 1 is the prebuilt buildings row.
        // Its one-step rule is CURRENT §3 DIR09; non-producer display values are zero.
        const previous = level === 1 ? null : hq(level - 1);
        fields = {
          Level: level, MinHq: previous?.id ?? building.unlock_hq, Steps: 1,
          CostEachStep: nonzeroCost(previous?.next_upgrade.cost ?? building.base_cost),
          SecondsEachStep: previous?.next_upgrade.seconds ?? building.base_seconds,
          RatePerHour: building.rate_per_hour_lv1, Capacity: 0, Protection: 0,
        };
        catalog = previous ? 'hq_levels' : 'buildings';
        sourceId = previous ? `${previous.id}.next_upgrade -> level ${level}` : id;
      } else {
        const row = uniqueRow('building_levels', entry => entry.building_id === id && entry.level === level, `${id}/${level}`);
        fields = {
          Level: row.level, MinHq: row.min_hq, Steps: row.steps,
          CostEachStep: nonzeroCost(row.cost_each_step), SecondsEachStep: row.seconds_each_step,
          RatePerHour: row.rate_per_hour, Capacity: row.capacity, Protection: row.protection_each_resource,
        };
        catalog = 'building_levels'; sourceId = row.id;
      }
      for (const [field, value] of Object.entries(fields)) {
        const rule = id === 'BLD_001' && field === 'Steps';
        compare(id, `levels[${level}].${field}`, actual.levels[level - 1][field], value,
          rule ? 'Docs/CURRENT.md' : catalog, rule ? '§3 DIR09: one step' : sourceId);
      }
    }
  }
  compare('constants', 'Hq', constants.Hq, 'BLD_001', 'buildings', 'BLD_001');
  compare('constants', 'Warehouse', constants.Warehouse, 'BLD_008', 'buildings', 'BLD_008');
  compare('constants', 'IslandSize', constants.IslandSize, Math.max(...catalogs.hq_levels.map(row => row.max_unlock_grid)), 'hq_levels', 'max(max_unlock_grid)');
  compare('constants', 'UnlockedGrid', constants.UnlockedGrid, hq(1).max_unlock_grid, 'hq_levels', '1.max_unlock_grid (demo cap, not completed expansion)');
  const placement = checkPlacement(placementSource, definitions, compare);
  return {
    status: conflicts.length ? 'FAIL' : 'PASS', scope: 'existing_client_building_catalog_subset',
    client_path: clientPath, buildings: definitions.length,
    levels: definitions.reduce((sum, row) => sum + row.levels.length, 0),
    source_catalogs: provenance, placement, conflicts,
    limits: [
      'Levels and costs cover only the existing 9-building demo subset. Local geometry covers EXP_001 and all build_defs.',
      'English names and UI categories have no field in these source catalogs and remain Client-owned.',
      'Checks literal data and demo grid caps; C# execution, completed expansions and config_version are outside this check.',
    ],
  };
}

if (process.argv[1] && import.meta.url === pathToFileURL(resolve(process.argv[1])).href) {
  try {
    requireValue(process.argv.length === 2, 'Use node Client/tools/check-building-catalog.mjs (read-only; no options)');
    const report = auditBuildingCatalog();
    console.log(JSON.stringify(report, null, 2));
    if (report.status !== 'PASS') process.exitCode = 1;
  } catch (error) {
    console.error(JSON.stringify({status: 'FAIL', client_path: clientPath, error: error.message}));
    process.exitCode = 1;
  }
}
