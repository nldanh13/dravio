// Offline candidate checks; no runtime rating, matchmaking or PvP permission.
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {manifest} from '../resolve-implementation.mjs';
const c=JSON.parse(readFileSync(new URL('../design/dravio-league-v1.json',import.meta.url),'utf8'));
let n=0;const t=(x,m)=>{assert.ok(x,m);n++;};
const tier=h=>c.divisions.find(d=>h>=d.hq_min&&h<=d.hq_max)?.id;
const eligible=h=>h>=c.eligibility.hq_min&&!!tier(h);
const reset=r=>Math.max(0,Math.round(c.season.soft_reset.anchor+(r-c.season.soft_reset.anchor)*c.season.soft_reset.retain_fraction));
t(c.enabled===false&&c.production_allowed===false&&c.feature==='P3','locked');
t(manifest.business_social_policy.cross_uid_interaction_through_p2===false,'solo P0–P2');
t(c.divisions.length===5,'division count');
for(let h=1;h<=25;h++){t(c.divisions.filter(d=>h>=d.hq_min&&h<=d.hq_max).length===1,'exact division '+h);t(eligible(h)===(h>=5),'eligibility '+h);if(h<25)t(tier(h+1)>=tier(h),'no descent '+h);}
t(!tier(0)&&!tier(26),'invalid HQ');
for(const [old,next] of [[5,6],[10,11],[15,16],[20,21]])t(tier(old)!==tier(next),'promotion boundary');
for(const [r,v] of [[0,500],[800,900],[1000,1000],[1800,1400],[2400,1700]])t(reset(r)===v,'reset '+r);
const ch=c.rating.tiers.at(-1);
const slots=pool=>pool<ch.min_eligible_pool?0:Math.floor(pool*ch.percentile_max);
t(slots(99)===0&&slots(100)===1&&slots(199)===1&&slots(200)===2,'small population');
t(ch.min===1800&&ch.min_ranked_matches===20,'qualification');
const end=c.season.days*86400000;
const admitted=x=>x>=0&&x<end;
t(admitted(0)&&admitted(end-1)&&!admitted(end)&&!admitted(-1),'season cutoff');
const claims=new Set();
const claim=(season,uid)=>{const k=JSON.stringify([season,uid]);if(claims.has(k))return false;claims.add(k);return true;};
t(claim('s1','a')&&!claim('s1','a')&&claim('s2','a')&&claim('s1','b'),'unique cosmetic entitlement');
t(c.rewards.allowed.every(x=>['title','badge','island_decoration','cosmetic'].includes(x))&&c.rewards.one_season_cosmetic_entitlement_per_account,'cosmetic only');
t(c.season.missed_season_penalty===false&&c.pool.no_physical_merge_required===true,'persistent world');
console.log(JSON.stringify({checks:n,divisions:5,status:'design_only',runtime_enabled:false}));
