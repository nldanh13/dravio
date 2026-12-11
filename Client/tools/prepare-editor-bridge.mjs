// Build the local-only managed adapter outside Assets. No descriptor is read.
import { spawnSync } from 'node:child_process';
import { mkdirSync, readdirSync, copyFileSync, existsSync, rmSync } from 'node:fs';
import { dirname, resolve, join } from 'node:path';
import { fileURLToPath } from 'node:url';
const tools = dirname(fileURLToPath(import.meta.url));
const project = join(tools, 'EditorBridge', 'Dravio.EditorBridge.csproj');
const result = spawnSync('dotnet', ['build', project, '-c', 'Release'], { stdio: 'inherit' });
if (result.status !== 0) process.exit(result.status || 1);
const built = join(tools, 'EditorBridge', 'bin', 'Release', 'netstandard2.1');
const target = resolve(tools, '..', 'Library', 'DravioEditorBridge');
const staged = target + '.staged';
if (!existsSync(join(built, 'Dravio.LocalEditorBridge.dll'))) throw Error('Bridge assembly missing');
rmSync(staged, { recursive: true, force: true });
mkdirSync(staged, { recursive: true });
for (const f of readdirSync(built).filter(f => f.endsWith('.dll')))
    copyFileSync(join(built, f), join(staged, f));
mkdirSync(target, { recursive: true });
for (const f of readdirSync(target).filter(f => f.endsWith('.dll'))) rmSync(join(target, f));
for (const f of readdirSync(staged)) copyFileSync(join(staged, f), join(target, f));
rmSync(staged, { recursive: true, force: true });
console.log('Local Editor adapter prepared under Client/Library; restart Unity before use. No secrets copied.');
