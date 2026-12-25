extends TestCase
## Thẻ trước và sau chỉ nêu những con số đã thật sự đổi.


func test_changes_list_only_what_moved() -> void:
	var node: Catalog.Evolution = EvolutionRules.branches("DRG_001")[0]
	var before: DragonState = _dragon("")
	var after: DragonState = _dragon(node.id)
	equal(EvolveReveal.changes(before, after).size(), 1, "without stats only the level cap is known")
	before.stats = _stats(100)
	after.stats = _stats(100)
	equal(EvolveReveal.changes(before, after).size(), 1, "a stat that did not move is not listed")
	after.stats = _stats(120)
	var lines: Array[PackedStringArray] = EvolveReveal.changes(before, after)
	equal(lines.size(), node.gains.size() + 1, "every raised stat and the level cap")
	equal(lines[0][1], "100 → 120")


func test_level_cap_line_matches_the_rules() -> void:
	var node: Catalog.Evolution = EvolutionRules.branches("DRG_001")[0]
	var before: DragonState = _dragon("")
	var last: PackedStringArray = EvolveReveal.changes(before, _dragon(node.id))[-1]
	var cap: int = EvolutionRules.level_cap(before)
	equal(last[1], "%d → %d" % [cap, cap + EvolutionRules.cap_bonus()])


static func _dragon(form: String) -> DragonState:
	var dragon: DragonState = DragonState.new()
	dragon.id = "D1"
	dragon.species_id = "DRG_001"
	dragon.rarity = "Common"
	dragon.form = form
	return dragon


static func _stats(value: int) -> DragonState.Stats:
	var stats: DragonState.Stats = DragonState.Stats.new()
	stats.hp = value
	stats.atk = value
	stats.def = value
	return stats
