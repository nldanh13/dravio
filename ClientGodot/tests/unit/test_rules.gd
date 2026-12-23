extends TestCase

const FIXTURE: String = "res://tests/fixtures/battle_reply.bin"


func test_catalog_matches_the_p1_scope() -> void:
	var catalog: Catalog = Catalog.p1()
	equal(catalog.buildings.size(), 9, "buildings")
	equal(catalog.stages.size(), 20, "stages")
	for def: Catalog.Building in catalog.buildings:
		check(not def.levels.is_empty() and not def.name.vi.is_empty(), def.id)
		check(Art.building(def.id) != null, "art of " + def.id)
	for quest: Catalog.Quest in catalog.quests:
		check(not quest.name.vi.is_empty() or I18n.has_key("ui.quest.trig." + quest.event), "text of " + quest.id)


func test_tutorial_steps_form_one_chain() -> void:
	var state: IslandState = IslandState.new()
	state.account.tutorial_flags["region_ok"] = true
	for step: TutorialFlow.Step in TutorialFlow.steps():
		equal(TutorialFlow.current(state), step, step.id)
		check(I18n.has_key(step.text_key), step.text_key)
		check(Session.ENDPOINTS.has(step.endpoint), step.endpoint)
		state.account.tutorial_flags[step.event] = true
	equal(TutorialFlow.current(state), null, "finished")


func test_leader_names() -> void:
	for good: String in ["Mộc Lan", "An1", "Đại Vương 16 chữ"]:
		equal(TutorialFlow.leader_name_error(good), "", good)
	for bad: String in ["ab", " Lan", "Mộc  Lan", "a&b=c", "tên này dài quá mười sáu"]:
		check(not TutorialFlow.leader_name_error(bad).is_empty(), bad)


func test_buildings_do_not_overlap_or_leave_the_open_land() -> void:
	var state: IslandState = _state()
	var def: Catalog.Building = Catalog.p1().building("BLD_005")
	var hq: BuildingState = state.building_of_type(IslandState.HQ)
	check(not BuildRules.can_place(def, Vector2i(hq.x, hq.y), state), "on the main hall")
	check(not BuildRules.can_place(def, Vector2i(15, 20), state), "outside, left")
	check(not BuildRules.can_place(def, Vector2i(46, 20), state), "outside, right")
	check(BuildRules.can_place(def, BuildRules.nearest_free(def, Vector2i(hq.x, hq.y), state), state), "nearest free spot")


func test_quest_state_follows_progress_and_claims() -> void:
	var state: IslandState = IslandState.new()
	state.account.tutorial_done = true
	var quest: Catalog.Quest = null
	for candidate: Catalog.Quest in Catalog.p1().quests:
		if candidate.tab == "daily" and candidate.event != "daily_claimed":
			quest = candidate
			break
	state.quests.day_id = 77
	equal(QuestRules.status(quest, state), QuestRules.Status.ACTIVE)
	state.quests.daily[quest.event] = quest.threshold
	equal(QuestRules.status(quest, state), QuestRules.Status.CLAIMABLE)
	equal(QuestRules.payload(quest, state.quests), "period_id=d77")
	state.quests.claimed[quest.id + "@77"] = 1
	equal(QuestRules.status(quest, state), QuestRules.Status.CLAIMED)
	state.quests.claimed.clear()
	state.quests.claimed[quest.id + "@76"] = 1
	equal(QuestRules.status(quest, state), QuestRules.Status.CLAIMABLE, "yesterday's claim does not count")


func test_production_buffer() -> void:
	var farm: BuildingState = BuildingState.new()
	farm.rate_per_hour_milli = 600000
	farm.buffer_cap = 100
	farm.last_settled_at = 1000
	equal(farm.buffer_at(1000), 0)
	equal(farm.buffer_at(1060), 10)
	equal(farm.buffer_at(99999), 100, "capped")
	equal(farm.buffer_at(farm.reaches_at(50, 1000)), 50, "wakes on time")
	equal(farm.reaches_at(101, 1000), -1, "never above the cap")


func _state() -> IslandState:
	return IslandCodec.decode_reply(FileAccess.get_file_as_bytes(FIXTURE), 0).state
