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


func test_a_switch_shows_every_stat_and_no_level_cap() -> void:
	var ways: Array[Catalog.Evolution] = EvolutionRules.branches("DRG_001")
	var before: DragonState = _dragon(ways[0].id)
	var after: DragonState = _dragon(ways[1].id)
	before.stats = _stats(120)
	after.stats = _stats(110)
	var lines: Array[PackedStringArray] = EvolveReveal.changes(before, after)
	equal([lines.size(), lines[0][1]], [3, "120 → 110"], "a stat may drop, the cap stays")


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


## Đủ quà, lên cấp và cả ba chỉ số thì hai nút vẫn nằm trong màn 720 px, ở mọi cỡ chữ và cả hai tiếng.
func test_the_fullest_card_fits_the_screen() -> void:
	var scale: float = Settings.text_scale
	var locale: String = I18n.locale
	var state: IslandState = IslandState.new()
	state.form_gifts_enabled = true
	var before: DragonState = _dragon("EVO_002")
	var after: DragonState = _dragon("EVO_003")
	before.nickname = "Lá Non"
	after.nickname = "Lá Non"
	before.level = 44
	after.level = 45
	before.stats = _stats(1000)
	after.stats = _stats(1200)
	for factor: float in Settings.TEXT_SCALES:
		Settings.set_text_scale(factor)
		for language: String in ["vi", "en"]:
			I18n.locale = language
			var reveal: EvolveReveal = EvolveReveal.new()
			reveal.args = {"before": before, "after": after, "gifts": EvolutionRules.gifts(Catalog.p1().evolution("EVO_003"), state)}
			Session.add_child(reveal)
			var need: Vector2 = reveal._info.get_combined_minimum_size()
			check(need.y <= 720.0 and need.x <= 1280.0 - EvolveReveal.STAGE - 30.0, "%s at %s needs %s" % [language, factor, need])
			reveal.free()
	I18n.locale = locale
	Settings.set_text_scale(scale)
