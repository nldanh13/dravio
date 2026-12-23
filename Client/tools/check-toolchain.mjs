// toolchain.json là nguồn duy nhất cho phiên bản Godot, Node và .NET.
// Đồng thời giữ client là Godot Standard thuần GDScript: không C#, không tệp Unity.
import { execFileSync } from 'node:child_process';
import { readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const UNITY_FILE = /\.(?:meta|unity|prefab|asmdef|asmref|unitypackage)$/i;
const UNITY_WORKFLOW = /game-ci\/|UNITY_(?:LICENSE|EMAIL|PASSWORD|SERIAL)/;

export function checkToolchain(root, tracked) {
  const errors = [];
  const read = path => readFileSync(join(root, path), 'utf8');
  const lock = JSON.parse(read('toolchain.json'));

  const minor = lock.godot.split('-')[0].split('.').slice(0, 2).join('.');
  const features = /^config\/features=PackedStringArray\((.*)\)$/m.exec(read('Client/project.godot'))?.[1] ?? '';
  if (!features.includes(`"${minor}"`)) errors.push(`Client/project.godot: config/features không có "${minor}"`);
  if (lock.godotEdition !== 'standard' || features.includes('"C#"')) errors.push('Client phải dùng Godot Standard, không dùng bản .NET');

  const sdk = JSON.parse(read('global.json')).sdk;
  if (sdk.version !== lock.dotnetSdkFloor) errors.push(`global.json: SDK ${sdk.version}, toolchain.json ghi ${lock.dotnetSdkFloor}`);

  let godotSeen = false;
  for (const name of readdirSync(join(root, '.github/workflows')).filter(file => /\.ya?ml$/.test(file)).sort()) {
    const text = read('.github/workflows/' + name);
    const expect = (pattern, wanted) => {
      for (const [, found] of text.matchAll(pattern)) if (found !== wanted) errors.push(`${name}: ${found}, toolchain.json ghi ${wanted}`);
    };
    expect(/node-version:\s*['"]?([\w.]+)/g, lock.node);
    expect(/dotnet-version:\s*['"]?([\w.]+)/g, lock.dotnet);
    expect(/GODOT_VERSION:\s*['"]?([\w.-]+)/g, lock.godot);
    godotSeen ||= /GODOT_VERSION:/.test(text);
    if (UNITY_WORKFLOW.test(text)) errors.push(`${name}: còn bước cần Unity hoặc giấy phép Unity`);
  }
  if (!godotSeen) errors.push('Không workflow nào chạy Godot');

  for (const file of tracked) {
    if (UNITY_FILE.test(file)) errors.push(file + ': tệp Unity');
    else if (/^Client\/.*\.(?:cs|csproj|sln)$/i.test(file)) errors.push(file + ': client chỉ dùng GDScript');
  }
  return errors;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const root = fileURLToPath(new URL('../../', import.meta.url));
  const tracked = execFileSync('git', ['ls-files', '-z'], { cwd: root, encoding: 'utf8', maxBuffer: 1 << 26 }).split('\0').filter(Boolean);
  const errors = checkToolchain(root, tracked);
  console.log(errors.join('\n') || 'Toolchain: OK');
  process.exitCode = errors.length ? 1 : 0;
}
