// Chơi thử trên máy: node <thư mục client>/tools/play-local.mjs [--new] [tham số cho Godot]
// Đảo thử nằm ở .godot/local-island (không vào git). --new xóa đảo thử cũ.
import { rmSync } from 'node:fs';
import { join } from 'node:path';
import { clientRoot, runGodot, startServer } from './local-server.mjs';

const args = process.argv.slice(2);
const saves = join(clientRoot, '.godot/local-island');
if (args.includes('--new')) rmSync(saves, { recursive: true, force: true });
const server = await startServer(saves);
try {
  process.exitCode = await runGodot(args.filter(arg => arg !== '--new'), server.env);
} finally {
  await server.stop();
}
