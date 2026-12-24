extends TestCase


func test_sources_lead_somewhere() -> void:
	var state: IslandState = _island(3)
	equal(_place("ITM_002", state), "quests/weekly")
	equal(_place("ITM_010", state), "pve/1")
	equal(_place("ITM_007", state).get_slice("/", 0), "craft")
	equal(_place("ITM_009", state), "", "achievements are closed")
	state.achievements_enabled = true
	equal(_place("ITM_009", state), "leader/achievements")
	equal(_place("ITM_086", state), "", "nowhere to go yet")
	state.account.hq_level = 1
	equal(_place("ITM_010", state), "", "no PvE button before level 3")


func test_materials_name_what_they_make() -> void:
	var state: IslandState = _island(3)
	var few: int = BagRules.made_from("ITM_010", state).size()
	check(few > 0, "ore is used")
	state.forge_enabled = true
	check(BagRules.made_from("ITM_010", state).size() > few, "the forge adds recipes")
	check(BagRules.made_from("ITM_002", state).is_empty(), "a speedup is not a material")


func test_best_speedup_wastes_the_least() -> void:
	var state: IslandState = _island(3)
	var job: JobState = JobState.new()
	job.end_at = 1000
	check(BagRules.best_speedup(job, state, 0) == null, "an empty bag")
	state.inventory = {"ITM_004": 1, "ITM_005": 1}
	equal(BagRules.best_speedup(job, state, 0).id, "ITM_004", "15 minutes fit in 1000 seconds")
	equal(BagRules.best_speedup(job, state, 900).id, "ITM_004", "both waste, the smaller one wastes less")
	state.inventory = {"ITM_002": 1, "ITM_003": 1, "ITM_005": 1}
	equal(BagRules.best_speedup(job, state, 0).id, "ITM_003")


static func _place(item_id: String, state: IslandState) -> String:
	var item: Catalog.Item = Catalog.p1().item(item_id)
	var place: BagRules.Place = BagRules.place(item.sources[0], item, state)
	return "%s/%s" % [place.screen, place.args.values()[0]] if place != null else ""


static func _island(hq: int) -> IslandState:
	var state: IslandState = IslandState.new()
	state.account.hq_level = hq
	state.account.tutorial_done = true
	return state


func test_new_items_are_marked_once() -> void:
	SeenItems._path = "user://seen_items_test.cfg"
	DirAccess.remove_absolute(SeenItems._path)
	var state: IslandState = IslandState.new()
	state.account.uid = "one"
	state.inventory["ITM_001"] = 2
	equal(SeenItems.fresh(state).size(), 0, "an old bag starts without marks")
	state.inventory["ITM_003"] = 1
	equal(",".join(SeenItems.fresh(state).keys()), "ITM_003")
	SeenItems.mark(state, "ITM_003")
	equal(SeenItems.fresh(state).size(), 0, "seen")
	state.account.uid = "two"
	state.inventory.clear()
	equal(SeenItems.fresh(state).size(), 0)
	state.inventory["ITM_001"] = 1
	equal(SeenItems.fresh(state).size(), 1, "each account has its own list")
	DirAccess.remove_absolute(SeenItems._path)
	SeenItems._path = SeenItems.PATH
