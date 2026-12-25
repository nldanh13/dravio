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


func test_moving_a_building_keeps_the_selected_turn() -> void:
	var cell := Vector2i(20, 31)
	equal(BuildRules.move_payload(cell), "x=20&y=31&rot=0", "default orientation")
	for turn: int in [0, 90, 180, 270]:
		equal(BuildRules.move_payload(cell, turn), "x=20&y=31&rot=%d" % turn, "position and turn travel together")


func test_editing_a_drawing() -> void:
	var state: IslandState = _state(5)
	state.buildings.append(_building("b", Vector2i(30, 30)))
	var plan: LayoutRules.Plan = LayoutRules.plan(1, state)
	plan.roads[Vector2i(26, 26)] = 1
	var farm: BuildingState = state.buildings[0]
	var size: int = LayoutRules.area(farm, Vector2i.ZERO).size.x
	check(LayoutRules.can_put(plan, farm, Vector2i(26, 26), state), "a road gives way")
	check(LayoutRules.can_put(plan, farm, Vector2i(21, 21), state), "it is not in its own way")
	check(not LayoutRules.can_put(plan, farm, Vector2i(30 - size + 1, 30), state), "another building is")
	check(LayoutRules.can_put(plan, farm, Vector2i(30 - size, 30), state), "side by side")
	check(not LayoutRules.can_put(plan, farm, LandRules.area(state).position - Vector2i.ONE, state), "outside the land")
	plan.buildings.erase("b")
	check(LayoutRules.can_put(plan, farm, Vector2i(30, 30), state), "a building without a place blocks nothing")
	equal(LayoutRules.building_at(plan, Vector2i(20, 21), state), farm)
	equal(LayoutRules.building_at(plan, Vector2i(19, 21), state), farm, "one cell off still counts")
	check(LayoutRules.building_at(plan, Vector2i(10, 10), state) == null, "empty ground")


func test_drawing_roads_and_decorations() -> void:
	var state: IslandState = _state(5)
	state.roads_kept = 2
	state.decor_kept["DEC_004"] = 1
	var plan: LayoutRules.Plan = LayoutRules.plan(1, state)
	var stroke: Array[Vector2i] = [Vector2i(30, 30), Vector2i(31, 30), Vector2i(32, 30)]
	equal(LayoutRules.road_cells(plan, stroke, state).size(), 2, "no more than the player owns")
	plan.roads[Vector2i(31, 30)] = 1
	equal(LayoutRules.road_cells(plan, [Vector2i(31, 30), Vector2i(32, 30)], state), [Vector2i(31, 30)] as Array[Vector2i], "starting on a road erases")
	equal(LayoutRules.road_cells(plan, [Vector2i(20, 21)], state).size(), 0, "a building is in the way")
	check(LayoutRules.can_decorate(plan, "DEC_004", Vector2i(33, 33), state), "free ground")
	check(not LayoutRules.can_decorate(plan, "DEC_004", Vector2i(31, 30), state), "on the road")
	plan.decor[Vector2i(33, 33)] = "DEC_004"
	equal(LayoutRules.decor_at(plan, Vector2i(33, 33)), Vector2i(33, 33))
	check(not LayoutRules.can_decorate(plan, "DEC_004", Vector2i(26, 33), state), "the only one is used")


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
