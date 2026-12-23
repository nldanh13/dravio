// Lazy migration for JSON blobs stored in PostgreSQL (jsonb columns).
//
// Rule: every stored blob carries "schema_ver" inside the value itself. A blob
// written before this rule (Realm 1.0) has no field and is treated as v1. When
// a later release renames or adds a field, it appends one upgrader for that
// kind; readers run the chain on load and write the upgraded value back with a
// compare-and-set, so a player returning after months still decodes. Upgraders
// are pure, total and never delete player data they do not understand.
//
// A blob from a NEWER schema than this host knows is refused (fail closed):
// a rolled-back host must not truncate data written by the release after it.
//
// The island snapshot (dravio_profiles.snapshot) is not JSON. It is the binary
// IslandSnapshotCodec with its own version byte per record (v1–v4) and a reader
// for every older version; it follows the same rule without this module.

export class SchemaError extends Error {}

// kind -> ordered upgraders; upgraders[i] turns v(i+1) into v(i+2).
export const UPGRADERS = Object.freeze({
  // dravio_last_duel.replay: { id, enemy, win, rounds:[{left,right}], at }
  duel_replay: Object.freeze([]),
  // dravio_mail.body: { template, params }
  mail_body: Object.freeze([]),
});

export function createMigrator(registry = UPGRADERS) {
  const current = kind => {
    const chain = registry[kind];
    if (!Array.isArray(chain)) throw new SchemaError('Unknown blob kind');
    return chain.length + 1;
  };
  return {
    current,
    // Stamp a value that is about to be written.
    stamp(kind, value) {
      if (!value || typeof value !== 'object' || Array.isArray(value)) throw new SchemaError('Blob must be an object');
      return { ...value, schema_ver: current(kind) };
    },
    // Upgrade a loaded value. Returns { value, from, changed }.
    upgrade(kind, value) {
      if (!value || typeof value !== 'object' || Array.isArray(value)) throw new SchemaError('Blob must be an object');
      const target = current(kind);
      const from = Object.hasOwn(value, 'schema_ver') ? value.schema_ver : 1;
      if (!Number.isInteger(from) || from < 1) throw new SchemaError('Invalid schema_ver');
      if (from > target) throw new SchemaError('Blob was written by a newer release');
      let next = structuredClone(value);
      for (let v = from; v < target; v++) {
        next = registry[kind][v - 1](next);
        if (!next || typeof next !== 'object' || Array.isArray(next)) throw new SchemaError('Upgrader returned no object');
      }
      next.schema_ver = target;
      return { value: next, from, changed: from !== target || !Object.hasOwn(value, 'schema_ver') };
    },
  };
}

export const migrator = createMigrator();
