// Analytical risk diagnostic, not a full breeding simulation.
import {readFileSync} from 'node:fs';
const rules=JSON.parse(readFileSync(new URL('genetics_rules.json',import.meta.url),'utf8')).data;
function rarityDrift(rules,generations=10){
 let d=[1,0,0,0,0],rows=[{generation:0,distribution:d.slice()}];
 for(let gen=1;gen<=generations;gen++){const next=[0,0,0,0,0];for(let a=0;a<5;a++)for(let b=0;b<5;b++){const t=Math.floor((a+b)/2);for(const x of rules.rarity_delta_weights)next[Math.max(0,Math.min(4,t+x.delta))]+=d[a]*d[b]*x.p;}d=next;rows.push({generation:gen,distribution:d.map(v=>+v.toFixed(8)),legendary_percent:+(d[4]*100).toFixed(3)});}
 return {model:"analytic random mating within nonrelated hypothetical infinite population, one new generation replaces all parents; no selection, time, costs, genealogy, mutation or finite roster",rows};
}
console.log(JSON.stringify(rarityDrift(rules),null,2));
