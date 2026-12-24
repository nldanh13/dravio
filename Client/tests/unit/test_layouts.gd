extends TestCase

const NOW: int = 1_800_000_000


func test_slots_open_with_the_main_house() -> void:
	var state: IslandState = _state(9)
	equal(LayoutRules.count(), 5)
	check(LayoutRules.is_unlocked(2, state) and not LayoutRules.is_unlocked(3, state), "two from the start")
	state.account.hq_level = 25
	check(LayoutRules.is_unlocked(5, state), "all of them in the end")


func test_one_switch_a_day() -> void:
	var state: IslandState = _state(5)
	equal(LayoutRules.ready_at(state, NOW), 0, "the first one is not delayed")
	state.layout_switched_at = NOW
	equal(LayoutRules.ready_at(state, NOW), NOW + 86400)
	equal(LayoutRules.ready_at(state, NOW + 86400), 0)


func test_the_layout_in_use_is_the_island_itself() -> void:
	var state: IslandState = _state(5)
	equal(LayoutRules.plan(1, state).buildings["a"], Vector2i(20, 21))
	check(LayoutRules.plan(2, state) == null, "nothing saved there yet")
	var plan: LayoutRules.Plan = LayoutRules.Plan.new()
	plan.buildings["a"] = Vector2i(30, 30)
	state.layout_plans[2] = plan
	equal(LayoutRules.newer(2, state), 0)
	state.buildings.append(_building("b", Vector2i(26, 26)))
	equal(LayoutRules.newer(2, state), 1, "built after the drawing")
	equal(LayoutRules.plan(1, state).buildings.size(), 2)


static func _state(hq: int) -> IslandState:
	var state: IslandState = IslandState.new()
	state.account.hq_level = hq
	state.buildings.append(_building("a", Vector2i(20, 21)))
	return state


static func _building(id: String, cell: Vector2i) -> BuildingState:
	var out: BuildingState = BuildingState.new()
	out.id = id
	out.type_id = "BLD_004"
	out.x = cell.x
	out.y = cell.y
	return out
