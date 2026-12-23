// Hai quy ước cho mã Unity chạy trên máy người chơi (không gồm Tests/ và Editor/):
//
// 1. Chữ người chơi nhập không được thành thẻ định dạng. uGUI Text mặc định bật rich text:
//    một tên hay tin nhắn chứa "<size=9999>" có thể làm vỡ cả khung chat. Mọi Text tạo bằng mã
//    phải tắt supportRichText (Ui.Text đã làm), không chỗ nào được bật lại, và chưa dùng
//    TextMeshPro cho tới khi có lớp thoát mã (<noparse>) cho chuỗi người chơi.
//    Máy chủ realm cũng chặn "<", ">" trong tên và chat (alliance.mjs cleanText).
// 2. Không ghi đĩa đồng bộ giữa lúc chơi. PlayerPrefs.Save() và File.Write*/Append* chạy trên
//    luồng chính; trên máy Android eMMC chậm có thể treo 100–300 ms và cộng vào ANR.
//    PlayerPrefs chỉ cho cờ cài đặt nhỏ, lưu khi người chơi bấm hoặc khi tạm dừng/thoát; bộ đệm
//    cục bộ ghi qua Core/Media/BackgroundWriter. Chỗ được phép nằm trong danh sách dưới đây,
//    kèm lý do; thêm chỗ mới phải thêm lý do ở đây để người duyệt thấy.
// Chạy: node Client/tools/check-player-io.mjs   (thoát mã 1 nếu có vi phạm)
import {readFileSync, readdirSync, statSync} from 'node:fs';
import {join, relative, resolve, dirname} from 'node:path';
import {fileURLToPath} from 'node:url';
import {stripComments} from './check-culture.mjs';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '../Assets/_Project');

export const prefsSaveAllowed = {
  'UI/Navigation/SettingsStore.cs': 'người chơi bấm đổi cài đặt',
  'UI/Navigation/LegalConsentStore.cs': 'một lần, khi người chơi bấm Bắt đầu ở màn điều khoản',
  'UI/Theme/Skin.cs': 'người chơi chọn giao diện',
  'UI/World/IslandBattleAudio.cs': 'người chơi bật/tắt âm trận',
  'UI/Dev/DevOverlay.cs': 'công cụ dev, không có trong bản phát hành',
  'App/AuthoritativeIslandView.cs': 'người chơi bật/tắt cảnh quan',
  'App/AuthoritativeIslandRest.cs': 'người chơi lưu chỗ nghỉ của rồng',
  'App/Invites/DeferredInviteIntake.cs': 'một lần khi mở app lần đầu, nhận hoặc dùng xong mã mời; mất mã thì không lấy lại được',
  'UI/Navigation/UiRoot.cs': 'chỉ khi tạm dừng/thoát',
  'UI/Navigation/AuthoritativeStartup.cs': 'chỉ khi tạm dừng/thoát/hết phiên (force)',
};
export const fileWriteAllowed = {
  'UI/Media/PortraitService.cs': 'ghi trong BackgroundWriter.Enqueue',
  'UI/Navigation/AlphaPlaytestTelemetry.cs': 'only Alpha; Atomic called on BackgroundWriter.Enqueue, numeric report only',
  'App/Patching/PatchDownloader.cs': 'vài chục byte mỗi gói tải xong, trước khi vào chơi; nguồn CDN đang tắt',
  'App/QaBugReporter.cs': 'chỉ bản QA, khi người kiểm thử bấm gửi lỗi',
};

const rules = [
  {re: /\b(supportRichText|richText)\s*=\s*true\b/g, why: () => 'không bật rich text cho Text; chữ người chơi có thể chứa thẻ định dạng'},
  {re: /\busing\s+TMPro\s*;/g, why: () => 'TextMeshPro cần lớp thoát mã chuỗi người chơi trước khi dùng (xem đầu tệp này)'},
  {re: /\bPlayerPrefs\.Save\s*\(\s*\)/g, allow: prefsSaveAllowed,
    why: () => 'PlayerPrefs.Save() ghi đĩa trên luồng chính; chỉ lưu khi người chơi bấm hoặc khi tạm dừng/thoát'},
  {re: /\bFile\.(WriteAll(?:Text|Bytes|Lines)|Append(?:AllText|AllLines|Text))\s*\(/g, allow: fileWriteAllowed,
    why: m => `File.${m[1]} trên luồng chính; dùng Core/Media/BackgroundWriter`},
];

export function findViolations(source, path = '') {
  const code = stripComments(source);
  const out = [];
  const line = i => code.slice(0, i).split('\n').length;
  for (const rule of rules) {
    if (rule.allow && Object.hasOwn(rule.allow, path)) continue;
    for (const m of code.matchAll(rule.re)) out.push({line: line(m.index), message: rule.why(m)});
  }
  // Text tạo bằng mã phải tắt rich text trong cùng tệp.
  const created = code.search(/AddComponent<(?:UnityEngine\.UI\.)?Text>\s*\(/);
  if (created >= 0 && !/\bsupportRichText\s*=\s*false\b/.test(code))
    out.push({line: line(created), message: 'Text tạo bằng mã phải đặt supportRichText = false'});
  return out.sort((a, b) => a.line - b.line);
}

function* sources(dir) {
  for (const name of readdirSync(dir)) {
    const path = join(dir, name);
    if (statSync(path).isDirectory()) { if (name !== 'Tests' && name !== 'Editor') yield* sources(path); }
    else if (name.endsWith('.cs')) yield path;
  }
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const errors = [];
  let files = 0;
  for (const file of sources(root)) {
    files++;
    const path = relative(root, file).replaceAll('\\', '/');
    for (const v of findViolations(readFileSync(file, 'utf8'), path)) errors.push(`${path}:${v.line}: ${v.message}`);
  }
  if (errors.length) {
    console.error(errors.join('\n'));
    console.error(`check-player-io: ${errors.length} vi phạm`);
    process.exit(1);
  }
  console.log(`check-player-io: ${files} tệp C#, rich text tắt, không ghi đĩa đồng bộ ngoài danh sách`);
}
