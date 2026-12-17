// Explicit operator tool for an existing disposable local fixture. It never
// starts/resets a stack, creates accounts or clears pending.
import {spawn} from 'node:child_process';
import {lstat,readFile,realpath} from 'node:fs/promises';
import {basename,isAbsolute,join,resolve} from 'node:path';
import {pathToFileURL} from 'node:url';
import {hatcheryInstalled} from '../lib/hatchery-inspection.mjs';
import {metadataSql,stateSql,careStateSql,careTables,compatibleBase,inspectFixture,guardedMigration,guardedCareMigration,guardedBuildSettlement,guardedQuestProgress} from '../lib/fixture-inspection.mjs';

const fail=code=>Object.assign(new Error('Local fixture diagnostic failed'),{safeCode:code});
const absent=async path=>{try{await lstat(path);return false;}catch(e){if(e.code==='ENOENT')return true;throw e;}};
export function parseArguments(args){
 const options={apply:false};
 for(let i=0;i<args.length;i++){
  const key=args[i];
  if(!options.renew&&!options.apply&&!options.applyCare&&!options.applyBuild&&!options.applyQuests){
   if(key==='--apply-quest-progress'){options.applyQuests=true;continue;}
   if(key==='--renew-expired'){options.renew=true;continue;}
   if(key==='--apply-founder-catchup'){options.apply=true;continue;}
   if(key==='--apply-manual-care'){options.applyCare=true;continue;}
   if(key==='--apply-build-settlement'){options.applyBuild=true;continue;}
  }
  if((key==='--project'||key==='--container')&&typeof args[i+1]==='string'&&!args[i+1].startsWith('--')&&!options[key.slice(2)]){
   options[key.slice(2)]=args[++i];continue;
  }
  throw fail('ARGUMENTS_INVALID');
 }
 if(!isAbsolute(options.project??'')||!/^supabase_db_[A-Za-z0-9._-]+$|^[0-9a-f]{64}$/.test(options.container??''))throw fail('ARGUMENTS_INVALID');
 return options;
}
export async function inspectProject(path){
 const root=await realpath(path);
 const info=await lstat(root);
 if(root!==resolve(path)||!/^dravio-vs1\.[A-Za-z0-9]+$/.test(basename(root))||!info.isDirectory()||
  (info.mode&0o077)!==0||(process.getuid&&info.uid!==process.getuid()))throw fail('PROJECT_NOT_DISPOSABLE');
 const directory=await lstat(join(root,'supabase'));
 if(!directory.isDirectory()||directory.isSymbolicLink())throw fail('PROJECT_NOT_DISPOSABLE');
 for(const local of ['.dravio-vs1-disposable','supabase/config.toml']){
  const file=await lstat(join(root,local));
  if(!file.isFile()||file.isSymbolicLink())throw fail('PROJECT_NOT_DISPOSABLE');
 }
 if(!await absent(join(root,'supabase','.temp','project-ref')))throw fail('HOSTED_PROJECT_DENIED');
 const config=await readFile(join(root,'supabase','config.toml'),'utf8');
 const ids=[...config.matchAll(/^project_id = "([A-Za-z0-9._-]+)"$/gm)];
 if(ids.length!==1)throw fail('PROJECT_CONFIG_INVALID');
 return {root,project:ids[0][1]};
}
export function localDockerHost(host){
 if(typeof host!=='string'||(!/^unix:\/\/\/[^\r\n\0]+$/.test(host)&&!/^npipe:\/\/\/\/\.\/pipe\/[A-Za-z0-9_.-]+$/.test(host)))throw fail('DOCKER_CONTEXT_NOT_LOCAL');
 return host;
}
export function checkedContainer(value,project,requested){
 if(!value||!/^([0-9a-f]{64})$/.test(value.id??'')||value.name!=='/supabase_db_'+project||
  (requested!==value.id&&requested!==value.name.slice(1)))throw fail('CONTAINER_PROJECT_MISMATCH');
 if(value.running!==true)throw fail('CONTAINER_STOPPED');
 if(!value.networks||typeof value.networks!=='object'||Array.isArray(value.networks)||
  !Object.hasOwn(value.networks,'supabase_network_'+project))throw fail('CONTAINER_PROJECT_MISMATCH');
 return value.id;
}

// No shell interpolation; stderr/arguments are never returned to the operator.
async function command(executable,args,input){
 const env={...process.env};
 for(const key of Object.keys(env))if(key.startsWith('PG')||key.startsWith('DOCKER_'))delete env[key];
 return new Promise((resolve,reject)=>{
  const child=spawn(executable,args,{env,stdio:['pipe','pipe','pipe']});
  let output='',finished=false;
  const done=(error,value)=>{if(finished)return;finished=true;clearTimeout(timer);error?reject(error):resolve(value);};
  const timer=setTimeout(()=>{child.kill();done(fail('LOCAL_TOOL_TIMEOUT'));},25000);
  child.stdin.on('error',()=>{});
  child.stdout.setEncoding('utf8');child.stderr.resume();
  child.stdout.on('data',text=>{output+=text;if(Buffer.byteLength(output)>131072){child.kill();done(fail('LOCAL_TOOL_OUTPUT_INVALID'));}});
  child.on('error',()=>done(fail('LOCAL_TOOL_UNAVAILABLE')));
  child.on('close',code=>done(code===0?null:fail('LOCAL_TOOL_FAILED'),output.trim()));
  child.stdin.end(input??'');
 });
}

export async function diagnose(options,io={command,inspectProject}){
 const project=await io.inspectProject(options.project);
 const host=localDockerHost(JSON.parse(await io.command('docker',['context','inspect','--format','{{json .Endpoints.docker.Host}}'])));
 const base=['--host',host];
 const template='{"id":{{json .Id}},"name":{{json .Name}},"running":{{json .State.Running}},"networks":{{json .NetworkSettings.Networks}}}';
 const container=checkedContainer(JSON.parse(await io.command('docker',[...base,'inspect','--type','container','--format',template,options.container])),project.project,options.container);
 const sql=statement=>io.command('docker',[...base,'exec','-i',container,'psql','-X','-qAt','-v','ON_ERROR_STOP=1','-v','VERBOSITY=terse','-U','postgres','-d','postgres'],statement);
 const read=async()=>{
  const meta=JSON.parse(await sql(metadataSql));
  const state=compatibleBase(meta)?JSON.parse(await sql(stateSql)):null;
  const care=state&&careTables.every(name=>meta.care_tables?.[name]===true)?JSON.parse(await sql(careStateSql)):null;
  if(meta.hatchery_present)meta.hatchery_installed=await hatcheryInstalled(sql);
  return inspectFixture(meta,state,care);
 };
 const report=await read();
 report.mode=options.apply||options.applyCare||options.applyBuild||options.applyQuests?'apply':'inspect';
 if(options.applyQuests){
  if(options.apply||options.applyCare||options.applyBuild||options.renew||!['current_014','current_015'].includes(report.schema))throw fail('MIGRATION_NOT_ADMITTED');
  if(report.quest_progress==='visible')return report;
  if(report.quest_progress!=='earned_only'||report.pending_requests!==0)throw fail('MIGRATION_NOT_ADMITTED');
  await sql(guardedQuestProgress(report.build_settlement));
  const after=await read();
  if(after.quest_progress!=='visible')throw fail('MIGRATION_VERIFICATION_FAILED');
  return {...after,mode:'apply',quest_progress_applied:true};
 }
 if(options.applyBuild){
  if(options.apply||options.applyCare||options.renew||!['current_014','current_015'].includes(report.schema))throw fail('MIGRATION_NOT_ADMITTED');
  if(report.build_settlement==='ordered')return report;
  if(report.build_settlement!=='legacy'||report.pending_requests!==0)throw fail('MIGRATION_NOT_ADMITTED');
  await sql(guardedBuildSettlement());
  const after=await read();
  if(after.build_settlement!=='ordered')throw fail('MIGRATION_VERIFICATION_FAILED');
  return {...after,mode:'apply',build_settlement_applied:true};
 }
 if(options.renew){
  if(options.apply||options.applyCare||!['current_014','current_015'].includes(report.schema)||report.enrollment_counts?.total!==1||
     report.enrollment!=='expired'||report.pending_requests!==0||report.founders_beyond_proven_window!==0)
   throw fail('RENEWAL_NOT_ADMITTED');
  const body=await readFile(new URL('./renew.sql',import.meta.url),'utf8');
  await sql("begin; set local lock_timeout='3s'; set local statement_timeout='8s';\n"+body+"\ncommit;");
  const after=await read();
  if(after.enrollment!=='active')throw fail('RENEWAL_VERIFY_STATE');
  return {...after,mode:'renew',renewed:true};
 }
 if(options.applyCare){
  if(report.manual_care_migration==='already_applied')return report;
  if(report.schema!=='current_013'||report.manual_care_migration!=='available')throw fail('MIGRATION_NOT_ADMITTED');
  await sql(guardedCareMigration());
  const after=await read();
  if(after.schema!=='current_014')throw fail('MIGRATION_VERIFICATION_FAILED');
  return {...after,mode:'apply',manual_care_migration:'applied'};
 }
 if(!options.apply||report.migration==='already_applied')return report;
 if(report.migration!=='available')throw fail('MIGRATION_NOT_ADMITTED');
 // The original 013 guard and a fresh source fingerprint check run atomically.
 await sql(guardedMigration());
 const after=await read();
 if(after.schema!=='current_013')throw fail('MIGRATION_VERIFICATION_FAILED');
 return {...after,mode:'apply',migration:'applied'};
}

export async function main(args){
 if(args.length===1&&args[0]==='--help'){
  console.log('Usage: node Backend/vs1/dev/fixture-doctor.mjs --project /absolute/dravio-vs1.ID --container supabase_db_PROJECT [--apply-founder-catchup|--apply-manual-care|--apply-build-settlement|--apply-quest-progress|--renew-expired]');
  console.log('Default: read-only inspection. --renew-expired renews one expired completed tutorial for up to 2h. Explicit migrations upgrade one exact disposable version (012 to 013, 013 to 014, 014 feed ordering or 014 quest visibility) without renewing enrollment or resetting progress.');
  return;
 }
 try{console.log(JSON.stringify(await diagnose(parseArguments(args))));}
 catch(error){console.error(JSON.stringify({scope:'disposable_local_only',status:'blocked',reason:error.safeCode??'INSPECTION_FAILED'}));process.exitCode=1;}
}
if(process.argv[1]&&import.meta.url===pathToFileURL(resolve(process.argv[1])).href)await main(process.argv.slice(2));
