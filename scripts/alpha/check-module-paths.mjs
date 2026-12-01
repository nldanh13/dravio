// TypeScript resolves extensionless imports case-insensitively on Windows.
import { execFileSync } from 'node:child_process';
const paths=execFileSync('git',['ls-files','-z'],{encoding:'utf8'}).split('\0').filter(Boolean);
const seen=new Map(),collisions=[];
for(const path of paths){
  if(!/^(src|tests)\//.test(path)||! /\.(ts|tsx|js|jsx)$/i.test(path))continue;
  const key=path.replace(/\.(ts|tsx|js|jsx)$/i,'').toLowerCase();
  if(seen.has(key))collisions.push([seen.get(key),path]);
  else seen.set(key,path);
}
if(collisions.length){
  for(const pair of collisions)console.error('Case-insensitive module collision: '+pair.join(' vs '));
  process.exitCode=1;
}else console.log('No case-insensitive TypeScript/JavaScript module collisions.');
