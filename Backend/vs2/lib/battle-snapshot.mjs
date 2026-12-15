// ENGINE_V1 snapshot assembler for the private Stage 2 fixture (transaction A).
// Builds the immutable BattleInput from server state only: species catalog,
// the settled dragon row and the preflight selection. The result is frozen into
// the job snapshot, so snapshot_hash covers it and retries reuse it unchanged.
// Scope: un-evolved Common dragons with catalog genome, no gear and no mastery
// (the local founder). Anything else blocks instead of guessing.
import { dragonBaseStats } from './combat-stat-components.mjs';
import { ENGINE_VERSION } from './battle-engine.mjs';

const need = (ok, label) => { if (!ok) throw new TypeError('ENGINE_V1 snapshot: ' + label); };
// ENGINE_V1 §5 order: species/level → rarity → genes → age → gear (none in P1 fixture).
// Age factor applies to hp/atk/def; speed is a movement stat and keeps 100 %.
const AGE_MILLI = { juvenile: 750, adult: 1000 };

export function assembleBattleInput(engineRules, statRules, speciesRows, candidate, dragons, configVersion) {
  need(candidate?.status === 'eligible_for_snapshot' && engineRules.stages[candidate.stage_id], 'candidate');
  const team = candidate.selection.map((s) => {
    const d = dragons.find((x) => x.dragon_id === s.dragon_id);
    const species = speciesRows.find((x) => x.id === s.species_id);
    need(d && species && d.species_id === species.id && AGE_MILLI[s.age], 'dragon ' + s.dragon_id);
    need(species.founder_secondary_elements?.length === 0 && Number.isSafeInteger(species.founder_primary_affinity), 'supported elements');
    const potential = Object.fromEntries(species.founder_genome_loci.map((k, i) => [k, species.genome_baseline[i]]));
    const base = dragonBaseStats(statRules, { species_id: species.id, rarity: species.base_rarity, level: d.level, evolutions: 0, potential_mutation_extra: 0, potential });
    const age = AGE_MILLI[s.age];
    const scale = (v) => Math.floor((v * age) / 1000);
    return {
      dragon_id: s.dragon_id, position: s.position,
      stats_milli: { hp: scale(base.hp), atk: scale(base.atk), def: scale(base.def), speed: base.speed },
      basic_attack_id: species.basic_attack_id,
      elements: [{ id: species.primary_element, affinity: species.founder_primary_affinity, mastery_level: 0 }],
      skills: s.equipped_skill_ids.map((id) => ({ id, level: 1 })),
      tactics: { target_priority: s.target_priority, skill_order: [...s.skill_order] },
    };
  });
  return { engine_version: ENGINE_VERSION, config_version: String(configVersion), stage_id: candidate.stage_id, team };
}
