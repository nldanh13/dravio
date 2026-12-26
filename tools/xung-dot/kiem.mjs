// Tìm xung đột giữa các PR đang mở: PR với main và PR với PR.
// Chỉ thử gộp trong bộ nhớ của git, không chạy mã của PR và không sửa nhánh nào.
//   node tools/xung-dot/kiem.mjs            in báo cáo, không ghi gì lên GitHub
//   node tools/xung-dot/kiem.mjs --comment  thêm nhắc nhở vào PR (dùng trong GitHub Actions)
// Chỉ --comment mới cần GITHUB_TOKEN.
import { spawnSync } from 'node:child_process';
import { appendFileSync } from 'node:fs';
import { pathToFileURL } from 'node:url';

const MARK = '<!-- kiem-xung-dot ';
const BOT = 'github-actions[bot]';

function git(repo, args, allowed = [0]) {
  const r = spawnSync('git', ['-C', repo, ...args], { encoding: 'utf8', maxBuffer: 64 << 20 });
  if (!allowed.includes(r.status)) throw new Error(`git ${args.join(' ')}: ${r.stderr}`);
  return { status: r.status, out: r.stdout.trim() };
}

function tryMerge(repo, a, b) {
  const r = git(repo, ['merge-tree', '--write-tree', '--name-only', '--no-messages', '-z', a, b], [0, 1]);
  const [tree, ...files] = r.out.split('\0').filter(Boolean);
  return { tree, conflicts: r.status ? [...new Set(files)].sort() : [] };
}

/** prs: [{ number, sha }]. Trả về các tệp xung đột theo từng PR và từng cặp PR. */
export function analyse(repo, main, prs) {
  const items = prs.map(({ number, sha }) => {
    const { tree, conflicts } = tryMerge(repo, main, sha);
    const files = git(repo, ['diff', '--name-only', '-z', `${main}...${sha}`]).out.split('\0').filter(Boolean);
    // Đứng trên main mới nhất để lệch với main không bị tính nhầm là xung đột giữa hai PR.
    const head = conflicts.length ? sha : git(repo, ['-c', 'user.name=kiem', '-c', 'user.email=kiem@localhost',
      'commit-tree', tree, '-p', main, '-p', sha, '-m', 'thu gop']).out;
    return { number, conflicts, files: new Set(files), head };
  });
  const pairs = [];
  for (let i = 0; i < items.length; i++) {
    for (let j = i + 1; j < items.length; j++) {
      const [a, b] = [items[i], items[j]];
      const shared = [...a.files].filter((f) => b.files.has(f)).sort();
      if (!shared.length) continue;
      const known = new Set([...a.conflicts, ...b.conflicts]);
      const conflicts = tryMerge(repo, a.head, b.head).conflicts.filter((f) => !known.has(f));
      pairs.push({ a: a.number, b: b.number, shared, conflicts });
    }
  }
  return { withMain: items.map(({ number, conflicts }) => ({ number, conflicts })), pairs };
}

const list = (files) => files.slice(0, 10).map((f) => `\`${f.replaceAll('`', '')}\``).join(', ')
  + (files.length > 10 ? ` và ${files.length - 10} tệp khác` : '');

/** Các xung đột của một PR. Khóa gồm cả tên tệp để biết khi nào có xung đột mới. */
export function problemsOf(number, result) {
  const out = [];
  const main = result.withMain.find((p) => p.number === number)?.conflicts ?? [];
  if (main.length) {
    out.push({ keys: main.map((f) => `main:${f}`), line: `- Với \`main\`: ${list(main)}. Gộp \`origin/main\` mới nhất vào nhánh này rồi giữ phần của cả hai bên.` });
  }
  for (const p of result.pairs) {
    if (!p.conflicts.length || (p.a !== number && p.b !== number)) continue;
    const other = p.a === number ? p.b : p.a;
    out.push({ keys: p.conflicts.map((f) => `${other}:${f}`), line: `- Với #${other}: ${list(p.conflicts)}. PR nào gộp sau thì gộp lại \`main\` và giữ phần của cả hai bên.` });
  }
  return out;
}

const encode = (keys) => Buffer.from(JSON.stringify(keys)).toString('base64');
export function readKeys(body) {
  const m = body.match(/^<!-- kiem-xung-dot ([A-Za-z0-9+/=]*) -->/);
  if (!m) return [];
  try { return JSON.parse(Buffer.from(m[1], 'base64').toString()); } catch { return []; }
}

/** Quyết định việc cần làm với nhắc nhở cũ. Chỉ viết nhắc nhở mới (có thông báo) khi có xung đột mới. */
export function plan(old, problems) {
  const keys = problems.flatMap((p) => p.keys).sort();
  const before = old ? readKeys(old.body) : [];
  if (JSON.stringify(keys) === JSON.stringify(before)) return { action: 'none' };
  const body = `${MARK}${encode(keys)} -->\n` + (keys.length
    ? `**Có xung đột cần xử lý trước khi gộp**\n\n${problems.map((p) => p.line).join('\n')}\n\nCách làm chung ở [PHOI-HOP.md](../blob/main/PHOI-HOP.md). Nhắc nhở này tự cập nhật.`
    : 'Các xung đột đã nhắc ở đây không còn nữa.');
  const isNew = keys.some((k) => !before.includes(k));
  return { action: isNew ? 'create' : 'update', body };
}

function report(result, prs) {
  const title = (n) => `#${n} (${prs.find((p) => p.number === n).ref})`;
  const lines = [];
  for (const p of result.withMain) if (p.conflicts.length) lines.push(`- XUNG ĐỘT ${title(p.number)} với main: ${list(p.conflicts)}`);
  for (const p of result.pairs) if (p.conflicts.length) lines.push(`- XUNG ĐỘT ${title(p.a)} với ${title(p.b)}: ${list(p.conflicts)}`);
  for (const p of result.pairs) if (!p.conflicts.length) lines.push(`- Cùng sửa, vẫn gộp được: ${title(p.a)} và ${title(p.b)}: ${list(p.shared)}`);
  return `Đã xem ${prs.length} PR.\n\n${lines.join('\n') || 'Không có xung đột.'}\n`;
}

/** Gọi lại khi mạng đứt hoặc máy chủ lỗi 5xx. Không gọi lại POST vì có thể đăng nhắc nhở hai lần. */
export async function fetchAgain(url, init, wait = 2000) {
  for (let left = init.method === 'POST' ? 0 : 3; ; left--) {
    try {
      const r = await fetch(url, init);
      if (r.status < 500 || !left) return r;
    } catch (error) {
      if (!left) throw error;
    }
    await new Promise((done) => setTimeout(done, wait));
  }
}

async function main() {
  const repo = process.env.GITHUB_REPOSITORY || 'nldanh13/wingstolight';
  const token = process.env.GITHUB_TOKEN;
  const api = async (method, path, body) => {
    const r = await fetchAgain(`https://api.github.com/repos/${repo}/${path}`, {
      method,
      headers: { accept: 'application/vnd.github+json', ...(token && { authorization: `Bearer ${token}` }) },
      body: body && JSON.stringify(body),
    });
    if (method === 'DELETE' && r.status === 404) return null;
    if (!r.ok) throw new Error(`${method} ${path}: ${r.status} ${await r.text()}`);
    return r.status === 204 ? null : r.json();
  };
  const pages = async (path) => {
    const all = [];
    for (let page = 1; ; page++) {
      const part = await api('GET', `${path}${path.includes('?') ? '&' : '?'}per_page=100&page=${page}`);
      all.push(...part);
      if (part.length < 100) return all;
    }
  };
  // Bỏ PR của dependabot (theo PHOI-HOP.md) và PR từ fork.
  const prs = (await pages('pulls?state=open&base=main'))
    .filter((p) => p.user.login !== 'dependabot[bot]' && p.head.repo?.full_name === repo)
    .map((p) => ({ number: p.number, ref: p.head.ref, sha: p.head.sha }));
  git('.', ['fetch', '-q', 'origin', '+refs/heads/main:refs/remotes/origin/main',
    ...prs.map((p) => `+refs/pull/${p.number}/head:refs/kiem/${p.number}`)]);
  for (const p of prs) p.sha = git('.', ['rev-parse', `refs/kiem/${p.number}`]).out;
  const result = analyse('.', git('.', ['rev-parse', 'origin/main']).out, prs);
  const text = report(result, prs);
  console.log(text);
  if (process.env.GITHUB_STEP_SUMMARY) appendFileSync(process.env.GITHUB_STEP_SUMMARY, text);
  if (!process.argv.includes('--comment')) return;
  // Nhánh đã có workflow thì mỗi lần đẩy sinh cả push lẫn pull_request; chỉ để lượt push nhắc.
  const sync = process.env.PR_SYNC_SHA;
  if (sync && git('.', ['cat-file', '-e', `${sync}:.github/workflows/xung-dot.yml`], [0, 1, 128]).status === 0) return;
  for (const { number } of prs) {
    const mine = (await pages(`issues/${number}/comments`))
      .filter((c) => c.user.login === BOT && c.body.startsWith(MARK));
    const old = mine.at(-1);
    const next = plan(old, problemsOf(number, result));
    if (next.action === 'update') await api('PATCH', `issues/comments/${old.id}`, { body: next.body });
    if (next.action === 'create') await api('POST', `issues/${number}/comments`, { body: next.body });
    // Hai lượt chạy cùng lúc có thể để lại nhắc nhở trùng: chỉ giữ cái mới nhất.
    for (const c of next.action === 'create' ? mine : mine.slice(0, -1)) await api('DELETE', `issues/comments/${c.id}`);
  }
}

if (import.meta.url === pathToFileURL(process.argv[1]).href) await main();
