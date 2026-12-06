// Design-time projections for two pinned catalogs. Print one pack to stdout.
import { createHash } from 'node:crypto';
import { loadCatalog } from './resolve-implementation.mjs';

const tables = {
  dragons: {
    server: 'family_id primary_element role size base_stats base_rarity rarity_is_individual genome_baseline innate_skill_id hatch_seconds_common growth_seconds work_stars source feature founder_genome_loci first_tutorial_hatch_seconds founder_primary_affinity founder_secondary_elements founder_biology basic_attack_id optional_future_skill_id role_template_stats species_stat_delta',
    appearance: 'adult_length_m colors marking horn_shape egg_pattern asset_id profile_id',
    vi: 'name_vi species_combat_niche_vi',
  },
  skills: {
    server: 'kind effect target max_targets values_by_level cooldown_seconds_by_level cast_seconds duration_seconds slow_percent trigger_chance_percent element_requirement max_level learn_scroll_id feature source_policy range_tiles area_radius_tiles cone_angle_deg target_tie_break windup_seconds commit_seconds recovery_seconds interruptible friendly_fire effect_application secondary_effect no_target_policy duration_rule cooldown_start element_component internal_cooldown_seconds activation_guard',
    vi: 'name_vi description_vi',
    editorial: 'notes',
  },
};
const pack = process.argv[2];
if (!['server', 'appearance', 'vi'].includes(pack) || process.argv.length !== 3) {
  throw Error('Use node GameData/project-species-skills.mjs server|appearance|vi');
}
const data = {};
for (const [name, groups] of Object.entries(tables)) {
  const fields = (groups[pack] ?? '').split(' ').filter(Boolean);
  const classified = new Set(['id', ...Object.values(groups).flatMap(value => value.split(' '))]);
  const rows = loadCatalog(name).data;
  for (const row of rows) {
    for (const key of Object.keys(row)) {
      if (!classified.has(key)) throw Error('Classify field ' + name + '.' + key);
    }
  }
  if (fields.length) {
    data[name] = rows.map(row => Object.fromEntries(['id', ...fields]
      .filter(key => Object.hasOwn(row, key)).map(key => [key, row[key]])));
  }
}
const schema = 1;
const bytes = JSON.stringify({ schema, pack, data });
const version = createHash('sha256').update(bytes).digest('hex');
console.log(JSON.stringify({ schema, pack, version, data }));
