// Static guard for ADR 0012: Realm business code reaches external vendors only
// through Backend/Realm/providers. Checks bare imports, outbound network calls
// and declared npm dependencies. Test files and disposable harnesses are out of scope.
import { readFileSync, readdirSync, existsSync } from 'node:fs';
import { join, relative, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

// Static import/export ... from, side-effect import and dynamic import().
// Anchored to statement starts so prose such as "must come from 'X'" is ignored.
const specifier = /(?:^\s*(?:import|export)\b[^;'"]*?\bfrom\s*|^\s*import\s+|\bimport\s*\(\s*)['"]([^'"]+)['"]/gm;
const packageName = s => s.startsWith('@') ? s.split('/').slice(0, 2).join('/') : s.split('/')[0];

function sources(dir, out = []) {
  if (!existsSync(dir)) return out;
  for (const f of readdirSync(dir, { withFileTypes: true })) {
    if (['node_modules', 'test', 'runtime'].includes(f.name)) continue;
    const path = join(dir, f.name);
    if (f.isDirectory()) sources(path, out);
    else if (/\.(?:mjs|js|cjs)$/.test(f.name) && !/\.test\./.test(f.name)) out.push(path);
  }
  return out;
}

export function checkVendorBoundary(root, policy) {
  const errors = [];
  const infra = new Set(policy.infrastructure), vendors = new Set(policy.provider_packages);
  const forbidden = policy.forbidden_outside_providers.map(p => new RegExp(p));
  const providers = resolve(root, policy.providers_dir);
  for (const server of policy.servers) {
    const manifest = join(root, server, 'package.json');
    if (existsSync(manifest)) {
      const doc = JSON.parse(readFileSync(manifest, 'utf8'));
      for (const name of Object.keys({ ...doc.dependencies, ...doc.devDependencies, ...doc.optionalDependencies }))
        if (!infra.has(name) && !vendors.has(name)) errors.push(`${server}/package.json: ${name} is neither infrastructure nor a registered provider package`);
    }
    for (const file of sources(join(root, server))) {
      const rel = relative(root, file).split('\\').join('/');
      const inside = resolve(file).startsWith(providers + '/') || resolve(file).startsWith(providers + '\\');
      const text = readFileSync(file, 'utf8');
      for (const [, spec] of text.matchAll(specifier)) {
        if (spec.startsWith('.') || spec.startsWith('node:')) continue;
        const name = packageName(spec);
        if (infra.has(name)) continue;
        if (vendors.has(name) && inside) continue;
        errors.push(`${rel}: imports ${name}${vendors.has(name) ? ' outside providers/' : ' (not registered)'}`);
      }
      // Operator CLIs may poll their own loopback health endpoint only.
      const loopback = rel in (policy.loopback_tools ?? {});
      if (loopback && /\bfetch\s*\(\s*['"](?!http:\/\/127\.0\.0\.1[:/])/.test(text)) errors.push(`${rel}: loopback tool fetches a non-loopback address`);
      // Registered outbound modules predate providers/: each names its vendor
      // and must bound every call with a timeout.
      const outbound = policy.outbound_modules?.[rel];
      if (outbound && (!outbound.vendors?.length || !outbound.resilience))
        errors.push(`${rel}: outbound module needs vendors and resilience in vendor-boundary.json`);
      if (outbound && !/AbortSignal\.timeout\s*\(/.test(text)) errors.push(`${rel}: outbound module without AbortSignal.timeout`);
      if (!inside && !loopback && !outbound) for (const pattern of forbidden)
        if (pattern.test(text)) errors.push(`${rel}: outbound call ${pattern.source} outside providers/`);
    }
  }
  for (const rel of Object.keys(policy.outbound_modules ?? {}))
    if (!existsSync(join(root, rel))) errors.push(`${rel}: registered outbound module is missing`);
  return [...new Set(errors)].sort();
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const root = resolve(fileURLToPath(new URL('../..', import.meta.url)));
  const policy = JSON.parse(readFileSync(join(root, 'Backend/QA/vendor-boundary.json'), 'utf8'));
  const errors = checkVendorBoundary(root, policy);
  console.log(JSON.stringify({ status: errors.length ? 'FAIL' : 'PASS', scope: 'static imports and outbound calls in Realm/Realtime servers', errors }));
  if (errors.length) process.exitCode = 1;
}
