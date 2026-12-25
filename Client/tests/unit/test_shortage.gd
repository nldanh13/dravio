extends TestCase
## Thẻ thiếu tài nguyên: số thiếu, thời gian chờ và nguồn kiếm.


func test_gap_counts_what_waits_in_buildings() -> void:
	var state: IslandState = _island()
	equal(ShortageRules.gaps({"food": 100}, state, 0).size(), 0, "enough")
	var gap: ShortageRules.Gap = ShortageRules.gaps({"food": 500, "gold": 0}, state, 3600)[0]
	equal(gap.amount, 400)
	equal(gap.ready, 60)
	equal(gap.seconds(), 340 * 60, "the rest at 60 an hour")
	equal(ShortageRules.gaps({"food": 150}, state, 3600)[0].seconds(), 0, "collecting is enough")
	equal(ShortageRules.gaps({"stone": 5}, state, 0)[0].seconds(), -1, "nothing makes stone here")


func test_sources_are_open_ones() -> void:
	var state: IslandState = _island()
	check(ShortageRules.to_build("food", state) == null, "the farm is there")
	check(ShortageRules.stage("gold", state, 0) == null, "no PvE before level 3")
	state.account.hq_level = 3
	equal(ShortageRules.to_build("stone", state).produces, "stone")
	equal(ShortageRules.stage("gold", state, 0).number, 1, "the first stage pays gold")
	equal(ShortageRules.quest_tab("gold", IslandState.new()), "")


static func _island() -> IslandState:
	var state: IslandState = IslandState.new()
	state.account.hq_level = 1
	state.balances = {"food": 100}
	var farm: BuildingState = BuildingState.new()
	for def: Catalog.Building in Catalog.p1().buildings:
		if def.produces == "food":
			farm.type_id = def.id
	farm.id = "farm"
	farm.level = 1
	farm.rate_per_hour_milli = 60000
	farm.buffer_cap = 1000
	state.buildings.append(farm)
	return state
