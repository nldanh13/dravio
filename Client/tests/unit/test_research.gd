extends TestCase


func test_every_node_has_text_and_a_reachable_place() -> void:
	var catalog: ResearchCatalog = ResearchCatalog.p2()
	equal(catalog.techs.size(), 52)
	var shown: int = 0
	for branch: String in ResearchCatalog.BRANCHES:
		check(I18n.has_key("ui.research.branch." + branch), branch)
		for era: int in range(1, ResearchCatalog.ERAS + 1):
			check(not catalog.of(branch, era).is_empty(), "%s era %d" % [branch, era])
			shown += catalog.of(branch, era).size()
	equal(shown, 52, "every node sits in one branch and era")
	for tech: ResearchCatalog.Tech in catalog.techs:
		check(I18n.has_key("ui.research.name." + tech.id), tech.id)
		for id: String in tech.prerequisites:
			equal(catalog.tech(id).branch, tech.branch, tech.id + " points into another tab")
			check(not tech.playable or catalog.tech(id).playable, tech.id + " can never be reached")
		for effect: ResearchCatalog.Effect in tech.effects:
			check(I18n.has_key("ui.research.stat." + effect.stat), effect.stat)


func test_plan_explains_what_is_missing() -> void:
	var state: IslandState = _state(3)
	var farming: ResearchCatalog.Tech = ResearchCatalog.p2().tech("TEC_001")
	var gold: ResearchCatalog.Tech = ResearchCatalog.p2().tech("TEC_002")
	equal(ResearchRules.plan_for(farming, state).block, "")
	equal(ResearchRules.next_giving("hatch_slots", state).id, "TEC_016", "the second nest")
	check(ResearchRules.next_giving("nothing", state) == null, "no such effect")
	equal(ResearchRules.status(gold, state), ResearchRules.Status.LOCKED)
	check(ResearchRules.plan_for(gold, state).block.contains(ResearchRules.name_of("TEC_001")), "names the missing node")
	equal(ResearchRules.status(ResearchCatalog.p2().tech("TEC_006"), state), ResearchRules.Status.LATER)
	var cargo: ResearchCatalog.Tech = ResearchCatalog.p2().tech("TEC_012")
	equal(ResearchRules.plan_for(cargo, state).block, I18n.t("ui.research.needs_map"), "useless without the map")
	state.research.levels["TEC_012"] = cargo.levels.size()
	equal(ResearchRules.plan_for(cargo, state).level, 0, "finished before the server took the map away: nothing is next")
	state.research.levels.erase("TEC_012")
	state.world.enabled = true
	equal(ResearchRules.plan_for(cargo, state).block, "")
	equal(ResearchRules.hatch_seconds(7200, state), 7200)
	state.research.levels["TEC_028"] = 2
	equal(ResearchRules.hatch_seconds(7200, state), 6546, "same rounding as the server")
	equal(ResearchRules.effect_text("hunger_decay", 10), "−10%")
	state.research.levels["TEC_001"] = 3
	equal(ResearchRules.status(farming, state), ResearchRules.Status.DONE)
	equal(ResearchRules.status(gold, state), ResearchRules.Status.READY)
	equal(ResearchRules.payload(gold, ResearchRules.plan_for(gold, state)), "slot=0&tech=TEC_002&level=1")
	state.buildings.pop_back()
	equal(ResearchRules.plan_for(gold, state).block, I18n.t("ui.research.needs_academy"))


func test_a_busy_slot_takes_one_reservation() -> void:
	var state: IslandState = _state(3)
	var farming: ResearchCatalog.Tech = ResearchCatalog.p2().tech("TEC_001")
	var gold: ResearchCatalog.Tech = ResearchCatalog.p2().tech("TEC_002")
	var slot: ResearchState.Slot = ResearchState.Slot.new()
	slot.tech_id = "TEC_001"
	slot.level = 1
	state.research.used_slots.append(slot)
	var next: ResearchRules.Plan = ResearchRules.plan_for(farming, state)
	check(next.queue and next.level == 2 and next.block.is_empty(), "the next level of the running node")
	check(ResearchRules.plan_for(gold, state).block.is_empty(), "the running level counts as finished for what follows it")
	check(not ResearchRules.is_waiting(state), "a busy Academy is not idle")
	slot.queued_id = "TEC_002"
	slot.queued_level = 1
	equal(ResearchRules.status(gold, state), ResearchRules.Status.QUEUED)
	equal(ResearchRules.plan_for(ResearchCatalog.p2().tech("TEC_008"), state).block, I18n.t("ui.research.slot_full"))
	# Một ô chờ tài nguyên vẫn là ô bận.
	slot.tech_id = ""
	slot.level = 0
	equal(ResearchRules.plan_for(ResearchCatalog.p2().tech("TEC_008"), state).block, I18n.t("ui.research.slot_full"))


func test_time_and_bonus_follow_the_server_formula() -> void:
	var state: IslandState = _state(3)
	var gold: ResearchCatalog.Tech = ResearchCatalog.p2().tech("TEC_002")
	equal(ResearchRules.seconds(gold, 2, state, 0), 120, "96 s rounds up to two minutes")
	state.building_of_type(ResearchCatalog.ACADEMY).level = 25
	equal(ResearchRules.time_cut(gold, state, 0), 30, "the Academy gives at most 30%")
	state.account.hq_level = 5
	equal(ResearchRules.time_cut(gold, state, 0), 70, "older eras are faster, at most 70% together")
	equal(ResearchRules.build_seconds(600, state), 600)
	state.research.levels["TEC_003"] = 2
	equal(ResearchRules.build_seconds(600, state), 546, "10% faster")



func test_research_weekend_follows_the_server_schedule() -> void:
	# Cùng các mốc với ResearchTests.Weekend của máy chủ.
	var start: int = _utc("2027-01-02")
	var end: int = _utc("2027-01-04")
	for now: int in [_utc("2026-12-24"), start - 1, start, end - 1] as Array[int]:
		equal(EventRules.weekend_start(now), start)
	equal(EventRules.weekend_start(end), _utc("2027-02-06"))
	equal(EventRules.weekend_start(_utc("2027-10-20")), _utc("2027-11-06"))
	equal(EventRules.weekend_start(_utc("2028-01-01")), _utc("2028-01-01"), "the month may begin with it")
	var state: IslandState = _state(5)
	var wood: ResearchCatalog.Tech = ResearchCatalog.p2().tech("TEC_013")
	equal(ResearchRules.seconds(wood, 3, state, start), 77 * 60, "this server has no events")
	state.events_enabled = true
	equal(ResearchRules.seconds(wood, 3, state, start - 1), 77 * 60)
	equal(ResearchRules.seconds(wood, 3, state, start), 62 * 60, "a fifth less")
	equal(ResearchRules.seconds(wood, 3, state, end), 77 * 60)
	state.building_of_type(ResearchCatalog.ACADEMY).level = 25
	state.account.hq_level = 10
	equal(ResearchRules.time_cut(wood, state, start), 70, "the limit still holds")
	# Đặt trước thì tính giờ theo lúc việc trong ô xong.
	var slot: ResearchState.Slot = ResearchState.Slot.new()
	slot.tech_id = "TEC_002"
	slot.level = 1
	slot.end_at = start + 5
	state.research.used_slots.append(slot)
	var plan: ResearchRules.Plan = ResearchRules.Plan.new()
	equal(ResearchRules.starts_at(plan, state, start - 60), start - 60)
	plan.queue = true
	equal(ResearchRules.starts_at(plan, state, start - 60), start + 5)


func test_the_event_is_told_once_and_only_to_who_can_use_it() -> void:
	var start: int = _utc("2027-01-02")
	var state: IslandState = _state(3)
	state.events_enabled = true
	var visit: VisitLog = VisitLog.new()
	visit.at = start - 60
	check(WelcomeRules.is_new_event(state, visit, start), "first visit of the weekend")
	check(not WelcomeRules.is_new_event(state, visit, start - 1), "not before it starts")
	visit.at = start + 60
	check(not WelcomeRules.is_new_event(state, visit, start + 120), "only once")
	check(EventRules.is_running(state, start + 120), "the button stays")
	state.account.hq_level = 2
	check(not EventRules.is_running(state, start), "no Academy yet")
	check(Art.event("weekend") != null, "picture")


static func _utc(day: String) -> int:
	return Time.get_unix_time_from_datetime_string(day)


func test_the_academy_is_offered_only_when_the_server_opens_it() -> void:
	var def: Catalog.Building = Catalog.p1().building(ResearchCatalog.ACADEMY)
	var state: IslandState = _state(3)
	state.buildings.pop_back()
	state.account.builders_owned = 1
	for id: String in def.build_cost(0):
		state.balances[id] = def.build_cost(0)[id]
	equal(BuildRules.build_error(def, state), "")
	state.research.enabled = false
	equal(BuildRules.build_error(def, state), "FEATURE_LOCKED")


## Ba dòng "nhanh hơn nhờ đâu" đứng cạnh nút từng đẩy cả màn Học viện thu còn 82% khi chữ 130%.
func test_the_time_breakdown_scrolls_with_the_details() -> void:
	var previous: IslandState = Session.state
	Session.state = _state(20)
	Session.state.building(ResearchCatalog.ACADEMY).level = 11
	Session.state.research.levels["TEC_001"] = 2 # cấp đầu quá ngắn nên không ngắn hơn được
	var screen: ResearchScreen = ResearchScreen.new()
	Session.add_child(screen)
	screen._pick("TEC_001")
	var found: int = 0
	for node: Node in screen.find_children("*", "Label", true, false):
		if not node.is_queued_for_deletion() and (node as Label).text.contains(I18n.t("ui.research.cut.academy")):
			found += 1
			check(LayoutAudit.scroll_of(node) != screen._fit, "the breakdown belongs to the scrolling part")
	check(found > 0, "the breakdown is shown")
	screen.free()
	Session.state = previous


static func _state(hq: int) -> IslandState:
	var state: IslandState = IslandState.new()
	state.account.hq_level = hq
	state.account.tutorial_done = true
	state.research.enabled = true
	for type_id: String in [IslandState.HQ, ResearchCatalog.ACADEMY] as Array[String]:
		var building: BuildingState = BuildingState.new()
		building.id = type_id
		building.type_id = type_id
		building.level = 1
		state.buildings.append(building)
	return state


func test_cancellation_separates_paid_work_from_dependent_reservations() -> void:
	var state: IslandState = _state(5)
	var job: JobState = JobState.new()
	job.kind = JobState.Kind.UPGRADE
	job.target_id = "farm"
	job.cost["wood"] = 11
	job.cost["stone"] = 1
	for id: String in ["farm", "mine", "farm"]:
		var order: BuildOrder = BuildOrder.new()
		order.building_id = id
		order.cost["wood"] = 7 if id == "farm" else 100
		state.build_orders.append(order)
	state.build_orders[2].cost["stone"] = 3
	equal(BuildRules.refund(job), {"wood": 5} as Dictionary[String, int])
	equal(BuildRules.released_orders(job, state), {"wood": 14, "stone": 3} as Dictionary[String, int])
	equal(state.build_orders[0].cost["wood"], 7, "preview does not edit a reservation")
	state.build_orders.clear()
	check(BuildRules.released_orders(job, state).is_empty(), "no extra refund after sync")


func test_the_build_queue_follows_what_is_already_ordered() -> void:
	var state: IslandState = _state(3)
	var farm: BuildingState = BuildingState.new()
	farm.id = "farm"
	farm.type_id = "BLD_004"
	farm.level = 1
	state.buildings.append(farm)
	state.account.builders_owned = 1
	for id: String in ["gold", "wood", "stone", "food"] as Array[String]:
		state.balances[id] = 100000
	equal(BuildRules.queue_level(farm, state), 2)
	equal(BuildRules.queue_error(farm, state), "")
	var job: JobState = JobState.new()
	job.kind = JobState.Kind.UPGRADE
	job.target_id = farm.id
	state.jobs.append(job)
	equal(BuildRules.queue_level(farm, state), 3)
	var order: BuildOrder = BuildOrder.new()
	order.building_id = farm.id
	order.level = 3
	state.build_orders.append(order)
	equal(BuildRules.queue_error(farm, state), "HQ_LOCKED", "level 4 needs a bigger main hall")
	equal(BuildRules.queue_error(state.building_of_type(IslandState.HQ), state), "")
	state.build_orders.append(order)
	equal(BuildRules.queue_error(state.building_of_type(IslandState.HQ), state), "QUEUE_FULL")
	state.research.levels["TEC_015"] = 1
	equal(BuildRules.queue_capacity(state), 3)
	var shed: Catalog.Building = Catalog.p1().building("BLD_005")
	check(BuildRules.can_queue_new(shed, state), "a new building waits for a builder too")
	var fresh: BuildingState = BuildingState.new()
	fresh.id = "fresh"
	fresh.type_id = shed.id
	check(not BuildRules.is_waiting_new(fresh, state), "nothing is ordered for it")
	order.building_id = fresh.id
	check(BuildRules.is_waiting_new(fresh, state), "holds its ground")
	order.building_id = farm.id
	state.jobs.clear()
	check(not BuildRules.can_queue_new(shed, state), "a free builder starts at once")
	equal(BuildRules.upgrade_error(farm, state), "BUSY", "its next level already waits")


func test_queue_tells_when_each_step_starts() -> void:
	var state: IslandState = _state(5)
	state.research.enabled = true
	state.account.builders_owned = 2
	for id: String in ["farm", "mine", "shed"]:
		var building: BuildingState = BuildingState.new()
		building.id = id
		building.type_id = {"farm": "BLD_004", "mine": "BLD_005", "shed": "BLD_006"}[id]
		building.level = 1
		state.buildings.append(building)
	_works(state, "farm", 100)
	_works(state, "mine", 40)
	_waits(state, "farm", 3)
	_waits(state, "shed", 2)
	_waits(state, "shed", 3)
	var shed_time: int = ResearchRules.build_seconds(Catalog.p1().building("BLD_006").level(2).seconds, state)
	equal(BuildRules.queue_starts(state, 1000), [1100, 1040, 1040 + shed_time] as Array[int], "the shed goes first: the farm is still busy")
	state.work_crews["mine"] = 2
	state.account.builders_owned = 3
	equal(BuildRules.queue_starts(state, 1000)[1], 1040, "a crew comes free together")
	state.work_crews.clear()
	equal(BuildRules.queue_starts(state, 1000)[1], 1000, "a third builder is free now")
	state.jobs[0].end_at = JobState.PAUSED
	equal(BuildRules.queue_starts(state, 1000)[0], 0, "nobody knows when paused work ends")
	# Nhà chính chờ chăm sóc Lõi Đảo xong dù còn thợ rảnh.
	state.jobs.clear()
	state.build_orders.clear()
	_waits(state, state.building_of_type(IslandState.HQ).id, 6)
	state.core.tend_ends_at = 1015
	equal(BuildRules.queue_starts(state, 1000), [1015] as Array[int])


func _works(state: IslandState, id: String, seconds: int) -> void:
	var job: JobState = JobState.new()
	job.kind = JobState.Kind.UPGRADE
	job.target_id = id
	job.end_at = 1000 + seconds
	state.jobs.append(job)


func _waits(state: IslandState, id: String, level: int) -> void:
	var order: BuildOrder = BuildOrder.new()
	order.building_id = id
	order.level = level
	state.build_orders.append(order)


func test_specializations_have_text_and_follow_the_era() -> void:
	var catalog: ResearchCatalog = ResearchCatalog.p2()
	for item: ResearchCatalog.Specialization in catalog.specializations:
		check(I18n.has_key("ui.spec.name." + item.id.get_slice("_", 2)), item.id)
		check(I18n.has_key("ui.spec.effect." + item.effect), item.effect)
		equal(SpecRules.options(item.type_id).size(), 2, item.type_id + " offers a choice of two")
	check(SpecRules.options("BLD_008").is_empty(), "storage protection does nothing yet, so it is not offered")
	var state: IslandState = _state(5)
	var farm: BuildingState = BuildingState.new()
	farm.id = "farm"
	farm.type_id = "BLD_004"
	farm.level = 1
	state.buildings.append(farm)
	check(not SpecRules.is_open(farm, state), "research comes first")
	state.research.levels["TEC_014"] = 1
	state.research.enabled = true
	state.account.tutorial_done = true
	check(SpecRules.is_open(farm, state), "open after research")
	check(SpecRules.price(farm, state).is_empty(), "the first choice is free")
	var spec: BuildingSpec = BuildingSpec.new()
	spec.id = "BLD_004_output"
	state.specs["farm"] = spec
	equal(SpecRules.price(farm, state)["gold"], 53, "a fifth of 264, rounded up")
	equal(SpecRules.value("farm", "production_pct", state), 15)
	equal(SpecRules.value("farm", "buffer_hours", state), 0)
	equal(SpecRules.change_seconds(state), 7200)
	equal(SpecRules.free_seconds(state), 600)
	state.account.hq_level = 18
	equal(SpecRules.value("farm", "production_pct", state), 25)
	equal(SpecRules.change_seconds(state), 21600)
	var academy: BuildingState = state.building_of_type(ResearchCatalog.ACADEMY)
	var early: BuildingSpec = BuildingSpec.new()
	early.id = "BLD_009_free_finish"
	state.specs[academy.id] = early
	equal(SpecRules.free_research_seconds(state), 1200 + 600)
	early.id = "BLD_009_speed"
	equal(ResearchRules.time_cut(ResearchCatalog.p2().tech("TEC_041"), state, 0), 10)


func test_a_moving_building_does_not_block_itself() -> void:
	var state: IslandState = _state(3)
	var farm: BuildingState = BuildingState.new()
	farm.id = "farm"
	farm.type_id = "BLD_004"
	farm.x = 30
	farm.y = 20
	state.buildings.append(farm)
	var def: Catalog.Building = Catalog.p1().building("BLD_004")
	check(not BuildRules.can_place(def, Vector2i(31, 20), state), "another farm would overlap")
	check(BuildRules.can_place(def, Vector2i(31, 20), state, "farm"), "the farm itself may shift by one")
	var job: JobState = JobState.new()
	job.cost = {"gold": 5, "wood": 1}
	equal(BuildRules.refund(job), {"gold": 2} as Dictionary[String, int])


func test_every_time_cut_is_named() -> void:
	var state: IslandState = IslandState.new()
	state.account = AccountState.new()
	state.account.hq_level = 12
	var tech: ResearchCatalog.Tech = ResearchCatalog.p2().techs[0]
	var cuts: Dictionary[String, int] = ResearchRules.cuts(tech, state, 0)
	equal(cuts, {"ui.research.cut.era": 50} as Dictionary[String, int], "only what applies")
	equal(ResearchRules.time_cut(tech, state, 0), 50)
	for key: String in ["academy", "era", "spec", "event"]:
		check(I18n.has_key("ui.research.cut." + key), key)
