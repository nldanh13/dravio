// Private local diagnostics. No user identifiers, requests or credentials leave
// the inspector; this does not change the HTTP/wire contract or enrollment.
import {readFileSync} from 'node:fs';
import {createHash} from 'node:crypto';
import {isDeepStrictEqual} from 'node:util';
import {founderRules} from './founder-rules.mjs';
import {catchupRules,migration} from './founder-catchup-migration.mjs';
import {manualCareRules} from './manual-care-rules.mjs';
import {hatcheryPresentSql} from './hatchery-inspection.mjs';
import {careMigration} from './manual-care-migration.mjs';

const files=['001_foundation','002_sessions','003_sync_commands','004_wallet','005_read_projection',
 '006_early_tutorial','007_tutorial_egg','008_tutorial_hatch','009_tutorial_farm','010_local_read_adapter',
 '011_local_build','012_local_inventory'];
const source=name=>readFileSync(new URL('../schema/'+name+'.sql',import.meta.url),'utf8');
const quote=value=>"'"+String(value).replaceAll("'","''")+"'";
export const tables=['accounts','sessions','request_registry','balances','ledger_entries','reward_claims',
 'revision_log','wallet_reservations','read_projections','local_tutorial','local_approved_names',
 'local_founder_rules','local_starter_dragons','local_farm_rules','local_tutorial_farms','local_build_jobs',
 'local_producers','local_items','local_skills','local_gear','local_previews','local_reward_rights',
 'local_build_events','local_reward_eggs'];
export const careTables=['local_care_rules','local_manual_feeds'];

function declarations(text,functions={}){
 // These are explicit reviewed SQL sources, not arbitrary SQL or directory discovery.
 const syntax=/create(?: or replace)? function game\.([a-z0-9_]+)\([\s\S]*?\bas \$\$([\s\S]*?)\$\$;|alter function game\.([a-z0-9_]+)\([^;]*?\) rename to ([a-z0-9_]+);/g;
 for(const m of text.matchAll(syntax)){
  if(m[1])functions[m[1]]=createHash('sha256').update(m[2]).digest('hex');
  else {if(!functions[m[3]])throw Error('Reviewed migration source mismatch');functions[m[4]]=functions[m[3]];delete functions[m[3]];}
 }
 return functions;
}
const legacyAll=files.reduce((known,file)=>declarations(source(file),known),{});
const founderAll=declarations(source('013_founder_catchup'),{...legacyAll});
const careAll=declarations(source('014_manual_care'),{...founderAll});
const revised=new Set(['deny_asset_history_edit',...Object.keys(declarations(source('013_founder_catchup'))),
 ...Object.keys(declarations(source('014_manual_care'),{settle_local_founder_idle:founderAll.settle_local_founder_idle}))]);
export const functionNames=[...revised].sort();
const select=all=>Object.fromEntries(functionNames.filter(name=>all[name]).map(name=>[name,all[name]]));
const legacyFunctions=select(legacyAll),founderFunctions=select(founderAll),careFunctions=select(careAll);
// Existing 014 fixtures keep the original feed body until upgraded. Only
// this exact pre-fix body is recognized alongside the reviewed current one.
const legacyFeedFunctions={...careFunctions,
 run_local_manual_feed:source('014_manual_care').includes('\r\n')
  ?'83e61706fd30a97f6716ab38f79c3a0f6c2da2978d6ae1770778316126fd1e63'
  :'04c2b682ca54c0d2a85c33a698714fd37c24c4c535a504374aa41bfdc3d79237'};
// Original 014 islands used the same paired coordinator before the local
// collect-all route added a sealed stale-rejection rule. Keep their existing
// doctor operations available without rewriting either function in place.
const beforeCollectAll=source('014_manual_care').includes('\r\n') ? {
 admit_sync:'21c9d901b6f5881222d5dac4501608127e4e5b8856bfc0032970a3493c2ceb08',
 finish_sync:'1313df03030f632cdfeac703fa7af44ba5fa69b6129c270e2877b055c8b5cf09'
} : {
 admit_sync:'e757f411f7e0910e8be89e4c6d5fddea9734aace1c7a383ba37245ff48837f28',
 finish_sync:'e36900cb1bc77a68674966cc1ab34a2118aad9ab4412e456e3910da749e9c599'
};
const matchesCare=(rows,expected)=>functionsMatch(rows,expected)||functionsMatch(rows,{...expected,...beforeCollectAll});
const questHash=declarations(source('014_quest_progress')).p1_quests;
export function expectedInspection(){
 return {legacy:{rules:founderRules(),functions:{...legacyFunctions}},
  current:{rules:catchupRules(),functions:{...founderFunctions}},
  care:{earned:careAll.p1_quests,progress:questHash,rules:catchupRules(),care_rules:manualCareRules(),functions:{...careFunctions}}};
}
const names=functionNames.map(quote).join(',');
const tableNames=tables.map(quote).join(',');
const careTableNames=careTables.map(quote).join(',');
export const careTriggerState={manual_feeds_immutable:{enabled:'O',deferrable:false,deferred:false,function:'deny_asset_history_edit',function_schema:'game',relation:'local_manual_feeds',events:27},
 manual_care_checkpoint:{enabled:'O',deferrable:true,deferred:true,function:'check_local_manual_care',function_schema:'game',relation:'local_starter_dragons',events:21},
 manual_care_committed:{enabled:'O',deferrable:true,deferred:true,function:'check_local_manual_care',function_schema:'game',relation:'local_manual_feeds',events:5}};
export const metadataSql=`begin read only;
set local statement_timeout='5s';
select jsonb_build_object('database',current_database(),'user',current_user,
 'hatchery_present',${hatcheryPresentSql},
 'tables',coalesce((select jsonb_object_agg(c.relname,c.relrowsecurity) from pg_class c join pg_namespace n on n.oid=c.relnamespace
  where n.nspname='game' and c.relkind='r' and c.relname in (${tableNames})),'{}'::jsonb),
 'functions',coalesce((select jsonb_agg(jsonb_build_object('name',p.proname,'hash',encode(sha256(convert_to(p.prosrc,'UTF8')),'hex'),'invoker',not p.prosecdef))
  from pg_proc p join pg_namespace n on n.oid=p.pronamespace where n.nspname='game' and p.proname in (${names})),'[]'::jsonb),
 'quest_projection',(select case when count(*)=1 and bool_and(not p.prosecdef and p.provolatile='s'
   and p.oid=to_regprocedure('game.p1_quests(uuid,timestamptz)')) then min(encode(sha256(convert_to(p.prosrc,'UTF8')),'hex')) end
   from pg_proc p where p.pronamespace=to_regnamespace('game') and p.proname='p1_quests'),
 'care_tables',coalesce((select jsonb_object_agg(c.relname,c.relrowsecurity) from pg_class c join pg_namespace n on n.oid=c.relnamespace
  where n.nspname='game' and c.relkind='r' and c.relname in (${careTableNames})),'{}'::jsonb),
 'care_triggers',coalesce((select jsonb_object_agg(t.tgname,jsonb_build_object('enabled',t.tgenabled,'deferrable',t.tgdeferrable,'deferred',t.tginitdeferred,'function',p.proname,
  'function_schema',n.nspname,'relation',c.relname,'events',t.tgtype))
  from pg_trigger t join pg_proc p on p.oid=t.tgfoid join pg_namespace n on n.oid=p.pronamespace join pg_class c on c.oid=t.tgrelid
  where t.tgrelid in (to_regclass('game.local_starter_dragons'),to_regclass('game.local_manual_feeds'))
   and t.tgname in ('manual_feeds_immutable','manual_care_checkpoint','manual_care_committed')),'{}'::jsonb),
 'stage_columns',coalesce((select jsonb_object_agg(attname,atttypid=1184 and not attnotnull) from pg_attribute
  where attrelid=to_regclass('game.local_starter_dragons') and not attisdropped and attname in ('juvenile_at','adult_at')),'{}'::jsonb),
 'stage_constraint',exists(select 1 from pg_constraint where conrelid=to_regclass('game.local_starter_dragons') and conname='local_founder_stage_history' and convalidated));
rollback;`;

export function compatibleBase(meta){
 return meta?.database==='postgres'&&meta?.user==='postgres'&&tables.every(name=>meta.tables?.[name]===true);
}
export const stateSql=`begin read only;
set local statement_timeout='5s';
select jsonb_build_object('rules',(select rules from game.local_founder_rules where singleton),
 'enrollment',jsonb_build_object('total',(select count(*) from game.local_tutorial),
  'active',(select count(*) from game.local_tutorial where fixture_region_until>statement_timestamp()),
  'expired',(select count(*) from game.local_tutorial where fixture_region_until<=statement_timestamp())),
 'legacy_history_exceeded',(select count(*) from game.local_starter_dragons where extract(epoch from evaluated_at-born_at)>900),
 'founders_beyond_proven_window',(select count(*) from game.local_starter_dragons where extract(epoch from statement_timestamp()-born_at)>${catchupRules().local_idle_limit_seconds}),
 'pending_requests',(select count(*) from game.request_registry where state='pending'));
rollback;`;

export const careStateSql=`begin read only;
set local statement_timeout='5s';
select jsonb_build_object('rules',(select rules from game.local_care_rules where singleton),
 'feeds',(select count(*) from game.local_manual_feeds));
rollback;`;

function functionsMatch(rows,expected){
 if(!Array.isArray(rows)||rows.length!==Object.keys(expected).length)return false;
 const seen=new Set();
 return rows.every(row=>row?.invoker===true&&expected[row.name]===row.hash&&!seen.has(row.name)&&seen.add(row.name));
}
const count=n=>Number.isSafeInteger(n)&&n>=0;
export function inspectFixture(meta,state,care){
 const out={scope:'disposable_local_only',schema:'incompatible',migration:'blocked',manual_care_migration:'blocked',enrollment:'unknown',
  enrollment_counts:null,pending_requests:null,founders_beyond_proven_window:null};
 if(!compatibleBase(meta)||!state||(meta.hatchery_present&&meta.hatchery_installed!==true))return out;
 const enrollment=state.enrollment;
 if(!enrollment||!['total','active','expired'].every(k=>count(enrollment[k]))||
  enrollment.total!==enrollment.active+enrollment.expired||!count(state.legacy_history_exceeded)||
  !count(state.founders_beyond_proven_window)||!count(state.pending_requests))return out;
 out.enrollment_counts={total:enrollment.total,active:enrollment.active,expired:enrollment.expired};
 out.enrollment=enrollment.total===0?'empty':enrollment.expired===0?'active':enrollment.active===0?'expired':'mixed';
 out.pending_requests=state.pending_requests;
 out.founders_beyond_proven_window=state.founders_beyond_proven_window;
 const legacy=isDeepStrictEqual(state.rules,founderRules())&&isDeepStrictEqual(meta.stage_columns,{})&&
  meta.stage_constraint===false&&functionsMatch(meta.functions,legacyFunctions)&&
  isDeepStrictEqual(meta.care_tables,{})&&isDeepStrictEqual(meta.care_triggers,{});
 const current=isDeepStrictEqual(state.rules,catchupRules())&&
  isDeepStrictEqual(meta.stage_columns,{juvenile_at:true,adult_at:true})&&meta.stage_constraint===true&&
  functionsMatch(meta.functions,founderFunctions)&&isDeepStrictEqual(meta.care_tables,{})&&isDeepStrictEqual(meta.care_triggers,{});
 const orderedBuilds=matchesCare(meta.functions,careFunctions);
 const currentCare=isDeepStrictEqual(state.rules,catchupRules())&&
  isDeepStrictEqual(meta.stage_columns,{juvenile_at:true,adult_at:true})&&meta.stage_constraint===true&&
  (orderedBuilds||matchesCare(meta.functions,legacyFeedFunctions))&&careTables.every(name=>meta.care_tables?.[name]===true)&&
  isDeepStrictEqual(meta.care_triggers,careTriggerState)&&isDeepStrictEqual(care?.rules,manualCareRules())&&count(care?.feeds);
 if(meta.hatchery_present&&(!currentCare||!orderedBuilds||meta.quest_projection!==questHash))return out;
 if(currentCare){
  out.schema=meta.hatchery_present?'current_015':'current_014';out.migration='already_applied';out.manual_care_migration='already_applied';out.manual_feeds=care.feeds;
  out.build_settlement=orderedBuilds?'ordered':'legacy';
  out.quest_progress=meta.quest_projection===questHash?'visible':meta.quest_projection===careAll.p1_quests?'earned_only':'unknown';
 }
 else if(current){out.schema='current_013';out.migration='already_applied';out.manual_care_migration='available';}
 else if(legacy){out.schema='legacy_012';out.migration=state.legacy_history_exceeded===0?'available':'history_unsupported';}
 return out;
}

export function guardedMigration(){
 const original=migration();
 if(!original.startsWith('begin;\n'))throw Error('Reviewed migration transaction changed');
 const expected=quote(JSON.stringify(legacyFunctions))+'::jsonb';
 // Recheck the inspected legacy functions inside the same DDL transaction.
 // An enrollment expiry is reported separately and is never renewed here.
 const guard=`set local lock_timeout='3s';
set local statement_timeout='15s';
lock table game.local_founder_rules,game.local_starter_dragons in share row exclusive mode;
do $$ begin
 if current_user<>'postgres' or
  (select count(*) from pg_class c join pg_namespace n on n.oid=c.relnamespace where n.nspname='game' and c.relkind='r' and c.relrowsecurity and c.relname in (${tableNames}))<>${tables.length}
  or (select count(*) from pg_proc p join pg_namespace n on n.oid=p.pronamespace where n.nspname='game' and p.proname in (${names}))<>${Object.keys(legacyFunctions).length}
  or exists(select 1 from pg_proc p join pg_namespace n on n.oid=p.pronamespace where n.nspname='game' and p.proname in (${names})
   and (p.prosecdef or (${expected}->>p.proname) is distinct from encode(sha256(convert_to(p.prosrc,'UTF8')),'hex')))
  or exists(select 1 from pg_attribute where attrelid='game.local_starter_dragons'::regclass and not attisdropped and attname in ('juvenile_at','adult_at')) then
  raise exception 'Disposable fixture inspection changed; no changes applied';
 end if;
end $$;
`;
 return 'begin;\n'+guard+original.slice('begin;\n'.length);
}

export function guardedCareMigration(){
 const original=careMigration();
 if(!original.startsWith('begin;\n'))throw Error('Reviewed care migration transaction changed');
 const expected=quote(JSON.stringify(founderFunctions))+'::jsonb';
 const guard=`set local lock_timeout='3s';
set local statement_timeout='15s';
lock table game.accounts,game.local_founder_rules,game.local_starter_dragons in share row exclusive mode;
do $$ begin
 if (select count(*) from pg_class c join pg_namespace n on n.oid=c.relnamespace where n.nspname='game' and c.relkind='r' and c.relrowsecurity and c.relname in (${tableNames}))<>${tables.length}
  or (select count(*) from pg_proc p join pg_namespace n on n.oid=p.pronamespace where n.nspname='game' and p.proname in (${names}))<>${Object.keys(founderFunctions).length}
  or exists(select 1 from pg_proc p join pg_namespace n on n.oid=p.pronamespace where n.nspname='game' and p.proname in (${names})
   and (p.prosecdef or (${expected}->>p.proname) is distinct from encode(sha256(convert_to(p.prosrc,'UTF8')),'hex'))) then
  raise exception 'Disposable care inspection changed; no changes applied';
 end if;
end $$;
`;
 return 'begin;\n'+guard+original.slice('begin;\n'.length);
}

// Replace only the original 014 manual feed, preserving its OID, grants and
// all player rows. Both the source and result are verified inside the lock.
export function guardedBuildSettlement(){
 const definitions=source('014_manual_care').match(/^create function game\.run_local_manual_feed\([\s\S]*?^\$\$;/gm);
 if(definitions?.length!==1)throw Error('Reviewed feed declaration changed');
 const definition=definitions[0].replace(/^create function /,'create or replace function ');
 const signature='game.run_local_manual_feed(uuid,uuid,bigint,uuid,text,text,bigint,bigint,jsonb)';
 const expected={...legacyFeedFunctions,settle_builds:careAll.settle_builds,settle_producer:careAll.settle_producer};
 return guardedReplacement(expected,signature,definition,careFunctions.run_local_manual_feed);
}

// Updating this read function is independent of the optional feed settlement fix.
export function guardedQuestProgress(settlement){
 if(!['ordered','legacy'].includes(settlement))throw Error('Unknown feed history');
 const expected={...(settlement==='ordered'?careFunctions:legacyFeedFunctions),p1_quests:careAll.p1_quests,
  local_farm_journal:careAll.local_farm_journal,farm_rules:careAll.farm_rules};
 return guardedReplacement(expected,'game.p1_quests(uuid,timestamptz)',source('014_quest_progress'),questHash);
}

function guardedReplacement(expected,signature,definition,resultHash){
 const functions=Object.keys(expected).map(quote).join(',');
 const original={...expected,...beforeCollectAll};
 // The previous feed repair also verifies the exact original production loop.
 if(expected.settle_builds)original.settle_builds=source('011_local_build').includes('\r\n')
  ?'aa16749052fa8c3df05905ba813122be3c8bbb43583757c2b09744cf0ef85e03'
  :'551bb6b211289dae75a877155bf0a60c3cc482dd28554f82a7874d93a47d7717';
 return `begin;
set local lock_timeout='3s';
set local statement_timeout='15s';
lock table game.accounts,game.request_registry,game.local_care_rules,game.local_founder_rules in share row exclusive mode;
do $$ begin
 if current_user<>'postgres' or current_database()<>'postgres'
  or to_regclass('game.local_founder_events') is not null
  or to_regprocedure(${quote(signature)}) is null
  or exists(select 1 from game.request_registry where state='pending')
  or (select rules from game.local_founder_rules where singleton) is distinct from ${quote(JSON.stringify(catchupRules()))}::jsonb
  or (select rules from game.local_care_rules where singleton) is distinct from ${quote(JSON.stringify(manualCareRules()))}::jsonb
  or (select count(*) from pg_proc p where p.pronamespace='game'::regnamespace and p.proname in (${functions}))<>${Object.keys(expected).length}
  or coalesce((select jsonb_object_agg(p.proname,encode(sha256(convert_to(p.prosrc,'UTF8')),'hex')) from pg_proc p
      where p.pronamespace='game'::regnamespace and p.proname in (${functions}) and not p.prosecdef)
     ,'{}'::jsonb) not in (${quote(JSON.stringify(expected))}::jsonb,${quote(JSON.stringify(original))}::jsonb) then
  raise exception 'Unexpected or busy disposable 014 source';
 end if;
end $$;
${definition}
do $$ begin
 if (select encode(sha256(convert_to(prosrc,'UTF8')),'hex') from pg_proc
     where oid=to_regprocedure(${quote(signature)}) and not prosecdef)
     is distinct from ${quote(resultHash)} then
  raise exception 'Local function verification failed';
 end if;
end $$;
commit;
`;
}
