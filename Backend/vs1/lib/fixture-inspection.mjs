// Private local diagnostics. No user identifiers, requests or credentials leave
// the inspector; this does not change the HTTP/wire contract or enrollment.
import {readFileSync} from 'node:fs';
import {createHash} from 'node:crypto';
import {isDeepStrictEqual} from 'node:util';
import {founderRules} from './founder-rules.mjs';
import {catchupRules,migration} from './founder-catchup-migration.mjs';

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

function declarations(text,functions={}){
 // These are explicit reviewed SQL sources, not arbitrary SQL or directory discovery.
 const syntax=/create(?: or replace)? function game\.([a-z0-9_]+)\([\s\S]*?\bas \$\$([\s\S]*?)\$\$;|alter function game\.([a-z0-9_]+)\([^;]*?\) rename to ([a-z0-9_]+);/g;
 for(const m of text.matchAll(syntax)){
  if(m[1])functions[m[1]]=createHash('sha256').update(m[2]).digest('hex');
  else {if(!functions[m[3]])throw Error('Reviewed migration source mismatch');functions[m[4]]=functions[m[3]];delete functions[m[3]];}
 }
 return functions;
}
const currentFunctions=declarations(source('013_founder_catchup'));
const legacyAll=files.reduce((known,file)=>declarations(source(file),known),{});
export const functionNames=Object.keys(currentFunctions).sort();
const legacyFunctions=Object.fromEntries(functionNames.filter(name=>legacyAll[name]).map(name=>[name,legacyAll[name]]));
if(functionNames.length!==10||Object.keys(legacyFunctions).length!==8)throw Error('Reviewed founder function set changed');
export function expectedInspection(){
 return {legacy:{rules:founderRules(),functions:{...legacyFunctions}},
  current:{rules:catchupRules(),functions:{...currentFunctions}}};
}
const names=functionNames.map(quote).join(',');
const tableNames=tables.map(quote).join(',');
export const metadataSql=`begin read only;
set local statement_timeout='5s';
select jsonb_build_object('database',current_database(),'user',current_user,
 'tables',coalesce((select jsonb_object_agg(c.relname,c.relrowsecurity) from pg_class c join pg_namespace n on n.oid=c.relnamespace
  where n.nspname='game' and c.relkind='r' and c.relname in (${tableNames})),'{}'::jsonb),
 'functions',coalesce((select jsonb_agg(jsonb_build_object('name',p.proname,'hash',encode(sha256(convert_to(p.prosrc,'UTF8')),'hex'),'invoker',not p.prosecdef))
  from pg_proc p join pg_namespace n on n.oid=p.pronamespace where n.nspname='game' and p.proname in (${names})),'[]'::jsonb),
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

function functionsMatch(rows,expected){
 if(!Array.isArray(rows)||rows.length!==Object.keys(expected).length)return false;
 const seen=new Set();
 return rows.every(row=>row?.invoker===true&&expected[row.name]===row.hash&&!seen.has(row.name)&&seen.add(row.name));
}
const count=n=>Number.isSafeInteger(n)&&n>=0;
export function inspectFixture(meta,state){
 const out={scope:'disposable_local_only',schema:'incompatible',migration:'blocked',enrollment:'unknown',
  enrollment_counts:null,pending_requests:null,founders_beyond_proven_window:null};
 if(!compatibleBase(meta)||!state)return out;
 const enrollment=state.enrollment;
 if(!enrollment||!['total','active','expired'].every(k=>count(enrollment[k]))||
  enrollment.total!==enrollment.active+enrollment.expired||!count(state.legacy_history_exceeded)||
  !count(state.founders_beyond_proven_window)||!count(state.pending_requests))return out;
 out.enrollment_counts={total:enrollment.total,active:enrollment.active,expired:enrollment.expired};
 out.enrollment=enrollment.total===0?'empty':enrollment.expired===0?'active':enrollment.active===0?'expired':'mixed';
 out.pending_requests=state.pending_requests;
 out.founders_beyond_proven_window=state.founders_beyond_proven_window;
 const legacy=isDeepStrictEqual(state.rules,founderRules())&&isDeepStrictEqual(meta.stage_columns,{})&&
  meta.stage_constraint===false&&functionsMatch(meta.functions,legacyFunctions);
 const current=isDeepStrictEqual(state.rules,catchupRules())&&
  isDeepStrictEqual(meta.stage_columns,{juvenile_at:true,adult_at:true})&&meta.stage_constraint===true&&
  functionsMatch(meta.functions,currentFunctions);
 if(current){out.schema='current_013';out.migration='already_applied';}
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
