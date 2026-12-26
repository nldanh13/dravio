// Research stats the server already turns into a real change. A node must never take resources for an
// effect nobody applies, so the server refuses the others and the client marks them as coming later.
export const APPLIED = [
  'food_production', 'gold_production', 'wood_production', 'stone_production', 'crystal_production',
  'build_speed', 'production_buffer', 'dragon_attack', 'dragon_defense', 'research_slots',
  'hunger_decay', 'energy_recovery', 'hatch_slots', 'hatch_speed', 'growth_speed', 'element_resistance', 'expedition_cargo', 'build_queue_slots',
  'building_specialization', 'gather_speed', 'gene_analysis_level',
  'resource_scan_range_tiles', 'expedition_travel_speed', 'formation_practice',
  'ruins_tier_2', 'ruins_tier_3', 'ruins_tier_4', 'potential_analysis', 'evolution_queue_slots',
  // Shown by the client alone, from genes the server already told it.
  'advanced_gene_prediction', 'complete_genome_analysis',
];

// Same rule for specializations. Nobody can take resources from an island yet, so storage protection
// (chosen_resource_protection_pct, all_basic_protection_pct) would do nothing and is left out.
export const APPLIED_SPECIALIZATIONS = [
  'production_pct', 'buffer_hours', 'hatch_speed_pct', 'egg_storage_add',
  'research_duration_reduction_pct', 'research_free_finish_minutes',
];

// Same rule as ResearchCatalog.Ready: every effect of the node and of all nodes before it is applied.
export function playable(techs) {
  const byId = new Map(techs.map(t => [t.canonical_id, t]));
  const ready = t => (t.effects ?? []).length > 0 && t.effects.every(e => APPLIED.includes(e.stat_key)) &&
    t.canonical_prerequisites.every(p => ready(byId.get(p.id)));
  return new Set(techs.filter(ready).map(t => t.canonical_id));
}
