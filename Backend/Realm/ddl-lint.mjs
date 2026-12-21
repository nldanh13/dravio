// Static checks over the boot DDL embedded in this directory's modules.
//
// 1. Every foreign key has an index whose leading columns are exactly the
//    key's columns (any order). PostgreSQL indexes the referenced side only;
//    without one, deleting or re-keying a parent row scans the whole child
//    table while holding locks, and every realm shares one database.
// 2. No 32-bit generated keys (serial, int identity). Rolled-back and retried
//    inserts still burn sequence values. Use uuid, or bigint identity.
//
// Partial indexes (WHERE ...) do not count: the FK check looks up every row.
// Dynamic SQL built with ${...} (partition DDL) is skipped.
import { readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { statements } from './schema.mjs';

function splitTop(body) {
  const out = [];
  let depth = 0, current = '';
  for (const c of body) {
    if (c === '(') depth++;
    if (c === ')') depth--;
    if (c === ',' && depth === 0) { out.push(current.trim()); current = ''; } else current += c;
  }
  if (current.trim()) out.push(current.trim());
  return out;
}

const columns = list => splitTop(list).map(c => c.split(/\s+/)[0].toLowerCase());
const narrow = (type, rest) => /^(small)?serial$|^serial[24]$/i.test(type) ||
  (/^(int|integer|int[24]|smallint)$/i.test(type) && /\bIDENTITY\b/i.test(rest));

export function scan(sources) {
  const tables = new Map(), keys = [], problems = [];
  const table = name => {
    name = name.toLowerCase();
    if (!tables.has(name)) tables.set(name, []);
    return tables.get(name);
  };
  for (const [file, source] of sources) {
    const scripts = [...source.matchAll(/`([^`]*)`/g)].map(m => m[1]);
    for (const m of source.matchAll(/createIndexConcurrently\(\s*\w+\s*,\s*'(\w+)'\s*,\s*['`]((?:UNIQUE\s+)?ON[^'`]*)['`]/g))
      scripts.push(`CREATE INDEX ${m[1]} ${m[2].replace(/^UNIQUE\s+/i, '')}`);
    for (const script of scripts) {
      if (script.includes('${') || !/CREATE\s+(UNIQUE\s+)?(TABLE|INDEX)|ALTER\s+TABLE/i.test(script)) continue;
      for (const statement of statements(script)) {
        const sql = statement.replace(/\s+/g, ' ').trim();
        let m;
        if ((m = sql.match(/^CREATE TABLE (?:IF NOT EXISTS )?(\w+) \((.*)\)(?: PARTITION BY .*)?$/i))) {
          const indexes = table(m[1]);
          for (let element of splitTop(m[2])) {
            element = element.replace(/^CONSTRAINT \w+ /i, '');
            let k;
            if ((k = element.match(/^(?:PRIMARY KEY|UNIQUE) ?\(([^)]*)\)/i))) indexes.push(columns(k[1]));
            else if ((k = element.match(/^FOREIGN KEY ?\(([^)]*)\) ?REFERENCES (\w+)/i)))
              keys.push({ file, table: m[1], columns: columns(k[1]), parent: k[2] });
            else if (!/^(CHECK|EXCLUDE)\b/i.test(element)) {
              const [name, type = ''] = element.split(' ');
              if (/\bPRIMARY KEY\b|\bUNIQUE\b/i.test(element)) indexes.push([name.toLowerCase()]);
              if ((k = element.match(/\bREFERENCES (\w+)/i)))
                keys.push({ file, table: m[1], columns: [name.toLowerCase()], parent: k[1] });
              if (narrow(type, element)) problems.push(`${file}: ${m[1]}.${name} là ${type} 32-bit; dùng uuid hoặc bigint`);
            }
          }
        } else if ((m = sql.match(/^CREATE (?:UNIQUE )?INDEX (?:CONCURRENTLY )?(?:IF NOT EXISTS )?\w+ ON (?:ONLY )?(\w+)(?: USING \w+)? ?\(((?:[^()]|\([^()]*\))*)\)(.*)$/i))) {
          if (!/\bWHERE\b/i.test(m[3])) table(m[1]).push(columns(m[2]));
        } else if ((m = sql.match(/^ALTER TABLE (?:IF EXISTS )?(?:ONLY )?(\w+) ADD COLUMN (?:IF NOT EXISTS )?(\w+) (\w+)(.*)$/i))) {
          const k = m[4].match(/\bREFERENCES (\w+)/i);
          if (k) keys.push({ file, table: m[1], columns: [m[2].toLowerCase()], parent: k[1] });
          if (narrow(m[3], m[4])) problems.push(`${file}: ${m[1]}.${m[2]} là ${m[3]} 32-bit; dùng uuid hoặc bigint`);
        } else if ((m = sql.match(/^ALTER TABLE (?:IF EXISTS )?(?:ONLY )?(\w+) ADD (?:CONSTRAINT \w+ )?FOREIGN KEY ?\(([^)]*)\) REFERENCES (\w+)/i))) {
          keys.push({ file, table: m[1], columns: columns(m[2]), parent: m[3] });
        }
      }
    }
  }
  for (const key of keys) {
    const covered = table(key.table).some(index => index.length >= key.columns.length &&
      key.columns.every(c => index.slice(0, key.columns.length).includes(c)));
    if (!covered) problems.push(`${key.file}: khóa ngoại ${key.table}(${key.columns.join(',')}) → ${key.parent} chưa có index`);
  }
  return { tables: tables.size, foreignKeys: keys.length, problems };
}

export function scanDirectory(dir) {
  const files = readdirSync(dir).filter(f => f.endsWith('.mjs') && f !== 'ddl-lint.mjs').sort();
  return scan(files.map(f => [f, readFileSync(join(dir, f), 'utf8')]));
}

if (import.meta.url === `file://${process.argv[1]}`) {
  const result = scanDirectory(new URL('.', import.meta.url).pathname);
  for (const p of result.problems) console.error(p);
  console.log(`${result.tables} bảng, ${result.foreignKeys} khóa ngoại, ${result.problems.length} lỗi`);
  process.exit(result.problems.length ? 1 : 0);
}
