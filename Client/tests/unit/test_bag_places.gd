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


func test_clearing_bag_search_drops_hidden_scroll_selection() -> void:
	var previous := Session.state
	var cues := AudioManager._wanted.duplicate()
	var path := SeenItems._path
	SeenItems._path = "user://bag_selection_test.cfg"
	Session.state = _island(3)
	Session.state.account.uid = "selection"
	Session.state.inventory["ITM_002"] = 1
	for item: Catalog.Item in Catalog.p1().items:
		if item.category == "skill_scroll":
			Session.state.inventory[item.id] = 1
	var bag := BagScreen.new()
	Session.add_child(bag)
	var scroll := I18n.name_of(Catalog.p1().item("ITM_070").name)
	_search_in_dialog(bag, scroll)
	equal(bag._picked, "ITM_070", "the scroll is visible in search results")
	_search_in_dialog(bag, "")
	equal(bag._picked, "ITM_002", "the closed group hides the scroll")
	bag._set_tab("skill")
	_search_in_dialog(bag, scroll)
	_search_in_dialog(bag, "  ")
	equal(bag._picked, "", "a group by itself has no selected item")
	bag._show_scrolls(true)
	bag._pick("ITM_070")
	bag.render()
	equal(bag._picked, "ITM_070", "an open group keeps the visible selection")
	bag.free()
	AudioManager._wanted.assign(cues)
	Session.state = previous
	DirAccess.remove_absolute(SeenItems._path)
	SeenItems._path = path


static func _search_in_dialog(bag: BagScreen, query: String) -> void:
	bag.open_dialog(bag._draw_search)
	var field: LineEdit = bag._dialog.find_children("*", "LineEdit", true, false).front()
	field.text = query
	field.text_changed.emit(query)
	field.text_submitted.emit(query)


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


## Cấp nghiên cứu đang chạy dùng chung vật phẩm tăng tốc với việc xây (D12.40).
func test_running_research_can_be_sped_up() -> void:
	var state: IslandState = _island(3)
	var slot: ResearchState.Slot = ResearchState.Slot.new()
	slot.tech_id = "TEC_002"
	slot.level = 2
	slot.end_at = 500
	state.research.used_slots = [slot, ResearchState.Slot.new()]
	equal(BagRules.speedup_targets(state, 0).size(), 0, "no academy on this server")
	state.research.enabled = true
	var targets: Array[JobState] = BagRules.speedup_targets(state, 0)
	equal(targets.size(), 1, "an idle slot is not a target")
	equal(targets[0].id, "research.TEC_002")
	equal(targets[0].building_name.for_locale("vi"), ResearchRules.name_of("TEC_002"))
	equal(BagRules.speedup_targets(state, 500).size(), 0, "already done")


func test_new_buildings_are_marked_once() -> void:
	SeenItems._path = "user://seen_items_test.cfg"
	DirAccess.remove_absolute(SeenItems._path)
	var state: IslandState = _island(3)
	state.account.uid = "u1"
	equal(SeenItems.first_look("buildings", state, ["BLD_004", "BLD_005"]).size(), 0, "the first visit marks nothing")
	equal(",".join(SeenItems.first_look("buildings", state, ["BLD_004", "BLD_005", "BLD_006"]).keys()), "BLD_006")
	equal(SeenItems.first_look("buildings", state, ["BLD_004", "BLD_005", "BLD_006"]).size(), 0, "seen")
	check(BuildRules.unlocked(state).size() > 0, "something is open at Main Hall 3")
	DirAccess.remove_absolute(SeenItems._path)
	SeenItems._path = SeenItems.PATH


static func _place(item_id: String, state: IslandState) -> String:
	var item: Catalog.Item = Catalog.p1().item(item_id)
	var place: BagRules.Place = BagRules.place(BagRules.sources(item, state)[0], item, state)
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
