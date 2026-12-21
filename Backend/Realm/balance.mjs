// Offline audit of the actual simplified friendly-duel engine. No accounts,
// payments, live matchmaking, skill/gear effects, or catalog modifications.
import assert from 'node:assert/strict';
import {resolve} from 'node:path';
import {pathToFileURL} from 'node:url';
import {loadCatalog} from '../../GameData/resolve-implementation.mjs';
import {simulate} from './battle.mjs';

function rng(seed) {
  let state = seed >>> 0;
  return n => {
    state = (Math.imul(state,1664525) + 1013904223) >>> 0;
    return Math.floor(state / 4294967296 * n);
  };
}
function shuffled(items, next) {
  const a = [...items];
  for (let i = a.length-1; i>0; i--) {
    const j = next(i+1);
    [a[i],a[j]] = [a[j],a[i]];
  }
  return a;
}
export function balance(seed = 20261221) {
  assert(Number.isInteger(seed) && seed >= 0 && seed <= 0xffffffff);
  const next = rng(seed);
  const elements = new Map(loadCatalog('elements').data.map(e => [e.id,e.matchups]));
  const roster = loadCatalog('dragons').data.filter(d => d.feature === 'P1').map(d => ({
    species:d.id,element:d.primary_element,
    hp:d.base_stats.hp,atk:d.base_stats.atk,def:d.base_stats.def,
    factors:Object.fromEntries(Object.entries(elements.get(d.primary_element)).map(([k,v])=>[k,Math.round(v*100)])),
  }));
  assert(roster.length >= 10);
  // Ten synthetic lineups. Cover every pinned P1 species at least once,
  // then fill remaining slots with a seeded sample without duplicate species.
  const order = shuffled(roster,next);
  const teams = Array.from({length:10},(_,i)=>{
    const team = order.slice(i*5,i*5+5);
    return [...team,...shuffled(roster.filter(d=>!team.includes(d)),next).slice(0,5-team.length)];
  });
  assert.equal(new Set(teams.flat().map(d=>d.species)).size,roster.length);
  const matches = teams.map((a,i)=>teams.map((b,j)=>{
    let wins=0, rounds=0;
    for (let n=0;n<100;n++) {
      const left=shuffled(a,next), right=shuffled(b,next);
      const id=String(n%2);
      const result=simulate(id,left,right);
      // The evaluator must be symmetric when the sides AND initiative swap.
      if (n===0) {
        const reverse=simulate('1',right,left);
        assert.equal(result.leftWins,!reverse.leftWins);
        assert.deepEqual(result.rounds,reverse.rounds.map(r=>({left:r.right,right:r.left})));
      }
      wins += Number(result.leftWins);
      rounds += result.rounds.length-1;
    }
    return {left:i,right:j,wins,games:100,meanRounds:rounds/100,
      review:i!==j&&(wins>=90||wins<=10)};
  })).flat();
  const games=matches.reduce((sum,m)=>sum+m.games,0);
  assert.equal(games,10000);
  return {engine:'simplified friendly duel; base stats only',seed,games,
    teams:teams.map(t=>t.map(d=>d.species)),matches};
}
if (process.argv[1]&&import.meta.url===pathToFileURL(resolve(process.argv[1])).href) {
  assert(process.argv.length<=3);
  console.log(JSON.stringify(balance(Number(process.argv[2]??20261221)),null,2));
}
