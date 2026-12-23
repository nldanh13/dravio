// Local Alpha reports only. Never print input names, raw JSON, messages or identifiers.
import {createHash} from 'node:crypto';
import {lstatSync, readdirSync, readFileSync} from 'node:fs';
import {join, resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
import {summarize} from './summarize-alpha-playtest.mjs';

const MaxFiles=200, MaxBytes=4*1024*1024;
const numeric=n=>typeof n==='number'&&Number.isFinite(n)&&n>=0&&n<=Number.MAX_SAFE_INTEGER;
const count=n=>numeric(n)&&Number.isSafeInteger(n);
const fields=['activeSeconds','frameSeconds','minFps','peakUnityReservedBytes','peakProcessWorkingSetBytes',
 'frames','harvests','builds','upgrades','feeds','gcCollections','missingLocalizationLookups','ioFailures','resolutionChanges'];
const vectors={tutorialSeconds:11,pveWins:20,pveLosses:20,pveUnconfirmed:20,replaySkipped:20,exceptions:6,resolutionSeconds:4};
export function validReport(report){
 if(report?.schema!==1||!Array.isArray(report.sessions)||report.sessions.length>256)return false;
 return report.sessions.every(s=>s?.schema===1&&[1,2,3].includes(s.platformCode)&&typeof s.closed==='boolean'&&
  count(s.tutorialAtStart)&&s.tutorialAtStart<=2047&&count(s.tutorialCompleted)&&s.tutorialCompleted<=2047&&
  (s.tutorialAtStart&s.tutorialCompleted)===s.tutorialAtStart&&
  count(s.pendingStage)&&s.pendingStage<=20&&fields.every(k=>numeric(s[k]))&&
  Object.entries(vectors).every(([k,n])=>Array.isArray(s[k])&&s[k].length===n&&
   s[k].every(k==='tutorialSeconds'||k==='resolutionSeconds'?numeric:count)));
}

export function readReports(directory){
 if(!lstatSync(directory).isDirectory())throw Error('Cần thư mục báo cáo thật (không dùng liên kết).');
 const files=readdirSync(directory,{withFileTypes:true}).filter(x=>/\.json$/i.test(x.name));
 if(files.length>MaxFiles)throw Error('Quá 200 tệp JSON.');
 const reports=[], seen=new Set();
 let duplicates=0, rejected=0;
 for(const file of files){
  try{
   const p=join(directory,file.name), stat=lstatSync(p);
   if(!file.isFile()||!stat.isFile()||stat.size===0||stat.size>MaxBytes)throw Error();
   const bytes=readFileSync(p);
   if(bytes.length>MaxBytes)throw Error();
   const report=JSON.parse(bytes.toString('utf8'));
   if(!validReport(report))throw Error();
   // Ignore whitespace and JSON property ordering by hashing only known
   // anonymous fields, in fixed order. One final report per tester is required.
   const normalized=report.sessions.map(s=>[s.schema,s.platformCode,s.closed,s.tutorialAtStart,
    s.tutorialCompleted,s.pendingStage,...fields.map(k=>s[k]),...Object.keys(vectors).map(k=>s[k])]);
   const hash=createHash('sha256').update(JSON.stringify(normalized)).digest('hex');
   if(seen.has(hash)){duplicates++;continue;}
   seen.add(hash);reports.push(report);
  }catch{rejected++;}
 }
 return {reports,duplicates,rejected};
}
const fmt=n=>n===null||!Number.isFinite(n)?'—':n.toLocaleString('vi-VN',{maximumFractionDigits:2});
const pct=(n,d)=>d?fmt(100*n/d)+'%':'—';
const mib=n=>n>0?fmt(n/1048576)+' MiB':'Không đo';
const labels=['NullReferenceException','ArgumentException (nhóm)','InvalidOperationException','OutOfMemoryException','Ngoại lệ khác','Error/Assert'];

export function formatReport(t,{days=7,duplicates=0,rejected=0,inputReports=t.reports}={}){
 const lines=['# Tổng hợp Playtest Alpha P1 — '+days+' ngày',
  '', 'Báo cáo người chơi hợp lệ: '+t.reports+'; phiên: '+t.sessions+
  ' (Windows '+t.platformSessions.windows+', Android '+t.platformSessions.android+'); phiên chưa đóng: '+t.unfinishedSessions+'.',
  'Bỏ qua: '+duplicates+' bản trùng nội dung, '+rejected+' tệp không hợp lệ, '+(inputReports-t.reports)+' báo cáo không có phiên player.',
  'Giả định mỗi người gửi một báo cáo cuối của cùng đợt; không có ID/ngày giờ nên không xác định người trùng với báo cáo khác nội dung, DAU hay D1/D7.',
  ...(t.possiblyCappedReports?['Cảnh báo: '+t.possiblyCappedReports+' báo cáo chạm 256 phiên, có thể thiếu dữ liệu cũ.']:[]),
  '', '## Tutorial 1–11', '| Bước | Hoàn tất / báo cáo | Đã xong trước đo | Mới xong / chưa xong trước đo | Chưa xác nhận sau bước trước | Trung vị giây (mẫu) |',
  '|---|---:|---:|---:|---:|---:|'];
 for(const r of t.tutorial){
  const eligible=t.reports-r.alreadyCompletedReports;
  lines.push('| '+r.step+' | '+r.completedReports+'/'+t.reports+' ('+pct(r.completedReports,t.reports)+') | '+r.alreadyCompletedReports+' | '+
   r.newlyCompletedReports+'/'+eligible+' ('+pct(r.newlyCompletedReports,eligible)+') | '+r.notConfirmedAfterPrevious+' | '+fmt(r.medianObservedSeconds)+' ('+r.timedReports+') |');
 }
 const stalled=Math.max(...t.tutorial.map(r=>r.notConfirmedAfterPrevious));
 const slow=t.tutorial.filter(r=>r.medianObservedSeconds!==null);
 const longest=slow.length?Math.max(...slow.map(r=>r.medianObservedSeconds)):null;
 lines.push('',stalled?'Nhiều người chưa hoàn tất sau bước trước nhất: bước '+t.tutorial.filter(r=>r.notConfirmedAfterPrevious===stalled).map(r=>r.step).join(', ')+' ('+stalled+' báo cáo).':'Không có bước nghẽn được xác nhận từ dữ liệu hiện có.',
  longest===null?'Chưa đủ mẫu thời gian hoàn tất mới.':'Trung vị lâu nhất: bước '+slow.filter(r=>r.medianObservedSeconds===longest).map(r=>r.step).join(', ')+' ('+fmt(longest)+' giây).',
  'Chưa hoàn tất không đồng nghĩa bỏ game. Chỉ tính thời gian foreground đo được; TUT_001 thường đã xong lúc bind.',
  '', '## Phiên và hành động', '| Chỉ số | Giá trị |','|---|---:|',
  '| Thời lượng foreground trung bình / phiên | '+(t.sessions?fmt(t.activeSeconds/60/t.sessions)+' phút':'—')+' |',
  '| Phiên / ngày (cả nhóm, trung bình '+days+' ngày) | '+fmt(t.sessions/days)+' |',
  '| Phiên / người / ngày (ước tính theo báo cáo) | '+(t.reports?fmt(t.sessions/days/t.reports):'—')+' |',
  '| Thu hoạch / xây / nâng cấp / cho ăn | '+[t.harvests,t.builds,t.upgrades,t.feeds].join(' / ')+' |',
  '', '## PvE (theo receipt / checkpoint)', '| Màn | Mẫu | Thắng | Thua | Chưa xác nhận | Bỏ replay |',
  '|---|---:|---:|---:|---:|---:|');
 for(const s of t.stages){
  const n=s.wins+s.losses+s.unconfirmed;
  lines.push('| '+String(s.stage).padStart(3,'0')+' | '+n+' | '+s.wins+' ('+pct(s.wins,n)+') | '+s.losses+' ('+pct(s.losses,n)+') | '+s.unconfirmed+' ('+pct(s.unconfirmed,n)+') | '+s.replaySkipped+' |');
 }
 lines.push('','P1 không có thao tác hủy trận mới. Chưa xác nhận (đóng app/mất receipt) là chỉ số gián đoạn, không phải thua hay hủy trận server. Bỏ replay đếm riêng.',
  '', '## Hiệu năng và lỗi', '| Chỉ số | Giá trị |','|---|---:|',
  '| FPS trung bình có trọng số frame/time | '+(t.frameSeconds?fmt(t.averageFps):'—')+' |',
  '| FPS thấp nhất quan sát (frame lâu nhất) | '+fmt(t.lowestObservedFps)+' |',
  '| Đỉnh RAM Unity reserved | '+mib(t.peakUnityReservedBytes)+' |',
  '| Đỉnh working set process (Windows) | '+mib(t.peakProcessWorkingSetBytes)+' |',
  '| GC gen0 / thiếu khóa Loc / lỗi ghi | '+[t.gcCollections,t.missingLocalizationLookups,t.ioFailures].join(' / ')+' |',
  '', '| Nhóm lỗi (không lưu nội dung ngoại lệ) | Số lần |', '|---|---:|');
 for(const row of labels.map((label,i)=>({label,n:t.exceptionCounts[i]})).sort((a,b)=>b.n-a.n))lines.push('| '+row.label+' | '+row.n+' |');
 return lines.join('\n');
}

if(process.argv[1]&&resolve(process.argv[1])===fileURLToPath(import.meta.url)){
 try{
  const args=process.argv.slice(2),days=args.length===3&&args[1]==='--days'?Number(args[2]):7;
  if(!args[0]||!(args.length===1||args.length===3&&args[1]==='--days')||!Number.isInteger(days)||days<1||days>31)
   throw Error();
  const result=readReports(args[0]), totals=summarize(result.reports);
  console.log(formatReport(totals,{days,duplicates:result.duplicates,rejected:result.rejected,inputReports:result.reports.length}));
  // Incomplete/corrupt input must not quietly become a passing playtest batch.
  if(result.rejected||!totals.reports)process.exitCode=1;
 }catch{
  console.error('Không đọc được thư mục báo cáo. Cách dùng: node Client/tools/summarize-playtest.mjs <thư-mục> [--days 7]');
  process.exitCode=1;
 }
}
