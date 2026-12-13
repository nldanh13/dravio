// Guarded local 013 -> 014 upgrade. No hosted target, TTL extension, progress
// reset or receipt rewrite. The operator-facing doctor also checks identity.
import {readFileSync} from 'node:fs';
import {createHash} from 'node:crypto';
import {pathToFileURL} from 'node:url';
import {resolve} from 'node:path';
import {catchupRules} from './founder-catchup-migration.mjs';
import {manualCareRules} from './manual-care-rules.mjs';

const source=name=>readFileSync(new URL('../schema/'+name+'.sql',import.meta.url),'utf8');
const quote=value=>"'"+String(value).replaceAll("'","''")+"'";
export function careMigration(){
 const expected={};
 for(const name of ['004_wallet','012_local_inventory','013_founder_catchup']){
  for(const match of source(name).matchAll(/create(?: or replace)? function game\.([a-z0-9_]+)\([\s\S]*?\bas \$\$([\s\S]*?)\$\$;/g))
   expected[match[1]]=createHash('sha256').update(match[2]).digest('hex');
 }
 const relevant=['settle_local_founder_idle','local_founder_transition','founder_snapshot','settle_local_farm_idle',
  'admit_sync','finish_sync','p1_collection_rights','p1_lifetime_rights','deny_asset_history_edit'];
 const hashes=Object.fromEntries(relevant.map(name=>[name,expected[name]]));
 if(Object.values(hashes).some(value=>!value))throw Error('Reviewed care migration dependencies changed');
 const hashSql=quote(JSON.stringify(hashes))+'::jsonb';
 const rulesSql=quote(JSON.stringify(catchupRules()))+'::jsonb';
 return `begin;
set local lock_timeout='3s';
set local statement_timeout='15s';
lock table game.accounts,game.local_founder_rules,game.local_starter_dragons in share row exclusive mode;
do $$ begin
 if current_database()<>'postgres' or current_user<>'postgres'
  or (select rules from game.local_founder_rules where singleton) is distinct from ${rulesSql}
  or to_regclass('game.local_care_rules') is not null or to_regclass('game.local_manual_feeds') is not null
  or to_regclass('game.local_founder_events') is not null
  or not exists(select 1 from pg_constraint where conrelid='game.local_starter_dragons'::regclass
     and conname='local_first_feed_state' and convalidated)
  or (select count(*) from pg_proc p join pg_namespace n on n.oid=p.pronamespace
      where n.nspname='game' and p.proname in (${relevant.map(quote).join(',')}))<>${relevant.length}
  or exists(select 1 from pg_proc p join pg_namespace n on n.oid=p.pronamespace
      where n.nspname='game' and p.proname in (${relevant.map(quote).join(',')})
       and (p.prosecdef or (${hashSql}->>p.proname) is distinct from encode(sha256(convert_to(p.prosrc,'UTF8')),'hex')))
  or exists(select 1 from game.local_starter_dragons where
      (fed_at is null and (level<>1 or xp_total<>0)) or
      (fed_at is not null and (level<>(game.farm_rules()->>'feed_level')::int
       or xp_total<>(game.farm_rules()->>'feed_total_xp')::bigint))) then
   raise exception 'Not the expected disposable 013 care source; no changes applied';
 end if;
end $$;
${source('014_manual_care')}
insert into game.local_care_rules values(true,${quote(JSON.stringify(manualCareRules()))}::jsonb);
commit;
`;
}
if(process.argv[1]&&import.meta.url===pathToFileURL(resolve(process.argv[1])).href)process.stdout.write(careMigration());
