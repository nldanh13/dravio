// Real HTTP requests exercise all gameplay invariants. Only fixture timestamps
// are moved by the separate local postgres helper; no balance or result injected.
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';

export async function lifecycle({rpc,open,wave,clock,token,generation,initial}) {
  const g=generation,t=token;
  const request=(op,params)=>rpc(op,t,{p_generation:g,...params});
  const starter=initial.starter_egg;
  assert.equal(starter.status,'incubating');assert.ok(starter.wait_ms>0);
  clock.starterReady();
  const ready=await open(t,g);assert.equal(ready.starter_egg.wait_ms,0);
  const claim={p_egg:starter.id,p_request:randomUUID(),p_habitat:'origin_meadow'};
  const hatched=await wave([request('starter_egg_claim',claim),request('starter_egg_claim',claim)]);
  assert.ok(hatched.every(x=>x.status==='hatched'));
  let w=await open(t,g);assert.equal(w.starter_egg.status,'hatched');assert.equal(w.dragons.length,2);assert.equal(w.gold_micro,50000000);
  const a=w.dragons.find(d=>d.species_id==='emberling'),b=w.dragons.find(d=>d.id===starter.id);
  assert.equal(b.species_id,'sprout');assert.equal(b.producing,false);assert.equal(b.habitat_id,'origin_meadow');
  const place={p_dragon:b.id,p_expected:b.revision,p_request:randomUUID(),p_habitat:'origin_meadow',p_producing:true};
  assert.equal((await request('dragon_place',place)).status,'placed');
  w=await open(t,g);assert.equal(w.origin.producing,2);assert.equal(w.habitats[0].rate,52000);
  const juvenile=await request('breed_start',{p_a:a.id,p_b:b.id,p_expected:w.revision,p_request:randomUUID()});
  assert.equal(juvenile.status,'not_adult');
  clock.adultsAndProduction();
  w=await open(t,g);
  assert.ok(w.dragons.every(d=>d.xp_sec===d.growth_sec));
  assert.ok(w.habitats[0].available>=280800000);
  const collect={p_expected:w.revision,p_request:randomUUID()};
  const receipts=await wave([request('online_collect',collect),request('online_collect',collect)]);
  assert.equal(receipts[0].status,'collected');assert.deepEqual(receipts[0],receipts[1]);
  assert.ok(receipts[0].collected_micro>=280800000);
  const funded=await open(t,g);
  assert.equal(funded.gold_micro,50000000+receipts[0].collected_micro);
  assert.equal(funded.revision,w.revision+1);
  const breed={p_a:a.id,p_b:b.id,p_expected:funded.revision,p_request:randomUUID()};
  const starts=await wave([request('breed_start',breed),request('breed_start',breed)]);
  assert.ok(starts.every(x=>x.status==='started'));
  const incubating=await open(t,g);
  assert.equal(incubating.gold_micro,funded.gold_micro-80000000);
  assert.equal(incubating.revision,funded.revision+1);
  const egg=incubating.breed_egg;assert.ok(egg.wait_ms>0);
  assert.ok(['emberling','sprout','magma'].includes(egg.species_id));
  const breedClaim={p_egg:egg.id,p_request:randomUUID(),p_habitat:null};
  assert.equal((await request('breed_claim',breedClaim)).status,'early');
  clock.breedReady();
  const matureEgg=await open(t,g);assert.equal(matureEgg.breed_egg.wait_ms,0);
  const children=await wave([request('breed_claim',breedClaim),request('breed_claim',breedClaim)]);
  assert.ok(children.every(x=>x.status==='hatched'));
  const final=await open(t,g);
  assert.equal(final.dragons.length,3);assert.equal(final.breed_egg,null);
  assert.equal(final.gold_micro,incubating.gold_micro);
  const child=final.dragons.find(d=>d.id===egg.id);
  assert.equal(child.species_id,egg.species_id);assert.equal(child.lineage_generation,2);
  assert.deepEqual([...child.parent_ids].sort(),[a.id,b.id].sort());
  assert.deepEqual(child.grandparent_ids,[]);
  assert.equal(child.habitat_id,null);assert.equal(child.producing,false);
  for(const k of ['pigment','pattern','eye']){
    const [x,y]=child.genotype[k];
    assert.ok((a.genotype[k].includes(x)&&b.genotype[k].includes(y))||(a.genotype[k].includes(y)&&b.genotype[k].includes(x)),'Inherited allele mismatch');
  }
  assert.equal((await request('breed_claim',{...breedClaim,p_habitat:'origin_meadow'})).status,'used');
  assert.equal((await request('breed_start',{...breed,p_expected:final.revision,p_request:randomUUID()})).status,'cooldown');
  console.log('Lifecycle HTTP passed: starter hatch replay, production 52k, projected passive gold and collect replay, adult guard, breed fee and replay, early hatch, inherited alleles and lineage, cooldown.');
}
