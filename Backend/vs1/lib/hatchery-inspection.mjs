// Disposable installs only. An old bridge must keep its founder-only planner
// even when its account already has stored quest or battle eggs.
import {createHash} from 'node:crypto';
import {readFileSync} from 'node:fs';
import {hatcheryRules} from './hatchery-rules.mjs';

export const hatcheryTables=['local_hatchery_rules','local_hatch_jobs','local_hatched_dragons','local_hatched_feeds'];
const names=hatcheryTables.map(name=>"'"+name+"'").join(',');
export const hatcheryPresentSql=`exists(select 1 from pg_class where relnamespace=to_regnamespace('game') and relname in (${names}))`;

export async function hatcheryInstalled(sql){
 if(!sql||await sql('select '+hatcheryPresentSql)!=='t')return false;
 const source=readFileSync(new URL('../schema/015_reward_hatchery.sql',import.meta.url),'utf8');
 const body=source.match(/create(?: or replace)? function game\.p1_action\([\s\S]*?\bas \$\$([\s\S]*?)\$\$;/)?.[1];
 if(!body)throw Error('Reviewed hatchery dispatcher missing');
 const hash=createHash('sha256').update(body).digest('hex');
 const safe=await sql(`select count(*)=${hatcheryTables.length} and bool_and(relkind='r' and relrowsecurity)
  and exists(select 1 from pg_proc where oid=to_regprocedure('game.p1_action(uuid,uuid,bigint,uuid,text,text,bigint,bigint,jsonb)')
    and not prosecdef and encode(sha256(convert_to(prosrc,'UTF8')),'hex')='${hash}')
  from pg_class where relnamespace=to_regnamespace('game') and relname in (${names})`);
 if(safe!=='t')return false;
 const rules=JSON.stringify(hatcheryRules()).replaceAll("'","''");
 return await sql("select rules='"+rules+"'::jsonb from game.local_hatchery_rules where singleton")==='t';
}
