extends TestCase

const FIXTURE: String = "res://tests/fixtures/battle_reply.bin"


func test_catalog_matches_the_p1_scope() -> void:
	var catalog: Catalog = Catalog.p1()
	equal(catalog.buildings.size(), 10, "nine P1 buildings and the Academy")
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


func test_achievements_count_reached_steps() -> void:
	var state: IslandState = _state()
	equal(Catalog.p1().achievements.size(), 5)
	for series: Catalog.Achievement in Catalog.p1().achievements:
		equal(series.steps.size(), 10, series.event)
		for key: String in ["ui.godot.ach.", "ui.godot.ach.goal."]:
			check(I18n.has_key(key + series.event), key + series.event)
		check(LeaderScreen.ICONS.has(series.event), "icon of " + series.event)
		if series.event == "build_steps":
			state.quests.lifetime["build_steps"] = 14
			equal(AchievementRules.reached(series, state), 2, "5 and 10 of 14")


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
	check(BuildRules.can_place(def, BuildRules.nearest_free(def.footprint, Vector2i(hq.x, hq.y), state), state), "nearest free spot")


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


func test_welcome_tells_only_what_happened() -> void:
	var state: IslandState = _state()
	state.account.tutorial_done = true
	state.account.uid = "TEST_VISIT"
	state.jobs.clear()
	var job: JobState = JobState.new()
	job.kind = JobState.Kind.INCUBATE
	job.end_at = 2000
	state.jobs.append(job)
	var before: PackedByteArray = FileAccess.get_file_as_bytes(VisitLog.PATH) if FileAccess.file_exists(VisitLog.PATH) else PackedByteArray()
	VisitLog.write(state, 1000, Vector3(30, -28, 60))
	var visit: VisitLog = VisitLog.read("TEST_VISIT")
	equal(VisitLog.read("SOMEONE_ELSE"), null, "another island on this device")
	if before.is_empty():
		DirAccess.remove_absolute(ProjectSettings.globalize_path(VisitLog.PATH))
	else:
		FileAccess.open(VisitLog.PATH, FileAccess.WRITE).store_buffer(before)
	equal(visit.at, 1000)
	equal(visit.view, Vector3(30, -28, 60), "the island reopens where it was left")
	equal(visit.work.size(), 1)
	state.jobs.clear()
	equal(WelcomeRules.lines(state, null, 999999).size(), 0, "first time on this device")
	equal(WelcomeRules.lines(state, visit, 1000 + WelcomeRules.AWAY_SECONDS).size(), 0, "four hours is not long enough")
	var texts: PackedStringArray = []
	for line: WelcomeRules.Line in WelcomeRules.lines(state, visit, 1001 + WelcomeRules.AWAY_SECONDS):
		texts.append(line.text)
	check(texts.has(I18n.t("ui.wb.job_done", {"job": I18n.t("ui.wb.job.incubate")})), "the finished job is told")
	check(texts.size() <= 3, "three lines at most")
	visit.work[0].end_at = 99999
	for line: WelcomeRules.Line in WelcomeRules.lines(state, visit, 1001 + WelcomeRules.AWAY_SECONDS):
		check(line.kind != WelcomeRules.Kind.DONE, "a job still running is not told")


func test_welcome_names_an_event_once() -> void:
	var state: IslandState = _state()
	state.account.tutorial_done = true
	state.festival.enabled = true
	state.festival.week = 1
	var monday: int = FestivalRules.start_of(FestivalRules.week_at(1782000000))
	var visit: VisitLog = VisitLog.new()
	visit.at = monday - 3600
	var event: WelcomeRules.Line = WelcomeRules._new_event(state, visit, monday + 86400)
	equal(event.text, I18n.t("ui.wb.event", {"name": FestivalRules.name_of(FestivalRules.week_at(monday))}))
	check(Art.cosmetic(event.topic) != null, "the event has a picture")
	visit.at = monday + 60
	equal(WelcomeRules._new_event(state, visit, monday + 86400), null, "told once")
	state.festival.enabled = false
	visit.at = monday - 3600
	equal(WelcomeRules._new_event(state, visit, monday + 86400), null, "nothing when the server has no events")


func test_finished_and_drained_buildings() -> void:
	var before: IslandState = IslandState.new()
	var farm: BuildingState = BuildingState.new()
	farm.id = "farm"
	farm.type_id = "BLD_004"
	farm.level = 1
	farm.rate_per_hour_milli = 60000
	farm.buffer_cap = 100
	before.buildings.append(farm)
	var job: JobState = JobState.new()
	job.kind = JobState.Kind.BUILD
	job.target_id = "farm"
	job.target_level = 2
	before.jobs.append(job)
	var after: IslandState = IslandState.new()
	var same: BuildingState = BuildingState.new()
	same.id = "farm"
	same.type_id = "BLD_004"
	same.level = 1
	same.rate_per_hour_milli = 60000
	same.buffer_cap = 100
	same.last_settled_at = 3600
	after.buildings.append(same)
	equal(BuildRules.finished(before, after).size(), 0, "a cancelled upgrade is not finished")
	equal(BuildRules.drained(before, after, 3600), PackedStringArray(["farm"]))
	equal(BuildRules.drained(after, after, 7200).size(), 0)
	same.level = 2
	equal(BuildRules.finished(before, after), PackedStringArray(["farm"]))


func test_bag_search_and_order() -> void:
	var state: IslandState = _state()
	var items: Array[Catalog.Item] = BagRules.owned("all", state)
	check(items.size() > 3, "the bag has something to look through")
	var plain: String = HerdRules.fold(I18n.name_of(items[-1].name)).to_upper()
	check(BagRules.view(items, plain, "type", {}, state).has(items[-1]), "found without accents")
	equal(BagRules.view(items, "zzz", "type", {}, state).size(), 0)
	var most: Array[Catalog.Item] = BagRules.view(items, "", "qty", {}, state)
	check(state.item_count(most[0].id) >= state.item_count(most[-1].id), "the largest stack first")
	equal(BagRules.view(items, "", "new", {items[-1].id: true} as Dictionary[String, bool], state)[0], items[-1], "new things first")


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


func test_harvest_estimate_keeps_the_first_ready_second_after_refresh() -> void:
	var farm: BuildingState = BuildingState.new()
	farm.rate_per_hour_milli = 600_000
	farm.buffer_cap = 100
	farm.last_settled_at = 1000
	for carry: int in [0, 500, 501]:
		farm.carry_milli = carry
		for amount: int in [1, 50, 100]:
			var due: int = 1000 + amount * 6 - carry * 6 / 1000
			check(farm.buffer_at(due - 1) < amount, "not ready one second early")
			equal(farm.buffer_at(due), amount, "ready on the boundary")
			for now: int in [999, 1000, 1001, due - 1, due, due + 1]:
				equal(farm.reaches_at(amount, now), maxi(due, now), "refresh at %d, amount %d, carry %d" % [now, amount, carry])
	var state: IslandState = IslandState.new()
	state.buildings.append(farm)
	equal(TodoRules.next_at(state, 1001), 1297, "harvest bubble at half capacity")
	equal(TodoRules.next_at(state, 1297), 0, "no further wake after reaching half capacity")


func test_todo_lists_what_can_be_done_now() -> void:
	var state: IslandState = _state()
	state.account.tutorial_done = true
	state.jobs.clear()
	state.eggs.clear()
	state.mail.clear()
	var now: int = 1_800_000_000
	var farm: BuildingState = state.building_of_type(IslandState.FARM)
	if farm == null:
		farm = BuildingState.new()
		farm.id = "FARM"
		farm.type_id = IslandState.FARM
		farm.level = 1
		state.buildings.append(farm)
	for building: BuildingState in state.buildings:
		building.last_settled_at = now
		building.carry_milli = 0
	farm.rate_per_hour_milli = 100_000
	farm.buffer_cap = 200
	for dragon: DragonState in state.dragons:
		dragon.satiety = 100
	check(_todo(state, now, TodoRules.Kind.HARVEST) == null, "nothing to harvest yet")
	check(_todo(state, now, TodoRules.Kind.FEED) == null, "nobody is hungry")
	equal(farm.reaches_at(100, now), now + 3600)
	check(TodoRules.next_at(state, now) > now, "the next thing has a time")
	state.dragons[0].satiety = TodoRules.HUNGRY - 1
	var later: int = now + 3600
	equal(_todo(state, later, TodoRules.Kind.HARVEST).count, 1)
	equal(_todo(state, later, TodoRules.Kind.FEED).count, 1)
	var items: Array[TodoRules.Item] = TodoRules.items(state, later)
	for i: int in range(1, items.size()):
		check(items[i].kind > items[i - 1].kind, "one row per kind, most useful first")
	for item: TodoRules.Item in items:
		check(not TodoRules.title(item, state).contains("{"), "title of row %d" % item.kind)
	state.account.tutorial_done = false
	equal(TodoRules.items(state, later).size(), 0, "the tutorial leads on its own")


func test_first_journey() -> void:
	var state: IslandState = _state()
	var flags: Dictionary[String, bool] = state.account.tutorial_flags
	state.account.tutorial_done = true
	for step: Catalog.JourneyStep in Catalog.p1().journey:
		flags.erase(step.event)
		check(not JourneyRules.title(step).contains("ui."), "name of " + step.id)
		check(not step.rewards.is_empty() or step.builder == 3 or step.id == "TUT_021", "reward of " + step.id)
	equal(JourneyRules.current(state).event, "farm_second_collect")
	var before: IslandState = _state()
	before.account.tutorial_done = true
	before.account.tutorial_flags.erase("farm_second_collect")
	flags["farm_second_collect"] = true
	equal(JourneyRules.finished(before, state).map(func(step: Catalog.JourneyStep) -> int: return step.number), [1])
	var path: Catalog.JourneyStep = JourneyRules.current(state)
	equal(JourneyRules.starter_action(path, state), JourneyRules.ROAD)
	equal(JourneyRules.tree_cell(state), Vector2i(-1, -1))
	for flag: String in ["TUT_018.road5", "road:30:31", "road:31:31", "OBS_002:32:31"] as Array[String]:
		flags[flag] = true
	equal(JourneyRules.starter_action(path, state), JourneyRules.TREE)
	equal(JourneyRules.road_cells(state), [Vector2i(30, 31), Vector2i(31, 31)])
	state.buildings.clear()
	var farm: Catalog.Building = Catalog.p1().building(IslandState.FARM)
	check(not BuildRules.can_place(farm, Vector2i(32, 31), state), "the tree is in the way")
	flags["fallen_tree_cleared"] = true
	check(BuildRules.can_place(farm, Vector2i(32, 31), state), "the cleared cell is free")
	check(not BuildRules.can_place(farm, Vector2i(29, 30), state), "the road stays")
	state.quests.lifetime["TUT_018.tree_due"] = 1_800_000_000
	equal(JourneyRules.starter_action(path, state), "")
	flags["road_and_obstacle"] = true
	equal(JourneyRules.current(state).event, "woodshop_built")
	for step: Catalog.JourneyStep in Catalog.p1().journey:
		flags[step.event] = true
	check(JourneyRules.current(state) == null, "the journey ends")


func test_obstacles() -> void:
	var state: IslandState = _state()
	state.account.hq_level = 10
	var rock: ObstacleState = ObstacleState.new()
	rock.id = "OB1"
	rock.type_id = "OBS_004"
	rock.cell = Vector2i(20, 20)
	state.wild[rock.id] = rock
	equal([ObstacleRules.gold(Catalog.p1().obstacle(rock.type_id), state), ObstacleRules.reward(rock, state)], [675, 1260])
	check(ObstacleRules.covers(state, Rect2i(21, 21, 3, 3)) and not ObstacleRules.covers(state, Rect2i(22, 20, 3, 3)), "two cells wide")
	var after: IslandState = _state()
	equal(ObstacleRules.collected(state, after).size(), 0, "nobody was clearing it")
	rock.clear_at = 5
	rock.reward = 280
	equal(ObstacleRules.reward(rock, state), 280, "fixed when the clearing starts")
	equal(ObstacleRules.collected(state, after), {"stone": 280})


func test_land() -> void:
	var state: IslandState = _state()
	state.account.tutorial_done = true
	state.account.hq_level = 4
	state.buildings.clear()
	state.jobs.clear()
	state.account.builders_owned = 1
	equal([LandRules.grid(state), LandRules.area(state)], [32, Rect2i(16, 16, 32, 32)])
	check(not LandRules.has_sign(state), "the sign waits for the main hall")
	state.account.hq_level = 5
	for resource: String in LandRules.next(state).cost:
		state.balances[resource] = LandRules.next(state).cost[resource]
	equal([LandRules.has_sign(state), LandRules.error(state)], [true, ""])
	state.balances["gold"] -= 1
	equal(LandRules.error(state), "INSUFFICIENT")
	state.land_ends_at = 5
	equal([LandRules.error(state), state.free_builders()], ["BUSY", 0])
	check(not BuildRules.is_free(Rect2i(12, 12, 1, 1), state), "not open yet")
	state.land_ends_at = 0
	state.land_step = 1
	check(BuildRules.is_free(Rect2i(12, 12, 1, 1), state), "the new land")
	state.land_step = Catalog.p1().land_steps.size() - 1
	check(LandRules.next(state) == null and not LandRules.has_sign(state), "never a fifth time")


func test_genes() -> void:
	var state: IslandState = IslandState.new()
	state.genome_enabled = true
	state.account.hq_level = 1
	var dragon: DragonState = DragonState.new()
	dragon.id = "a"
	dragon.species_id = "DRG_001"
	dragon.age = DragonState.Age.ADULT
	dragon.satiety = 100
	equal(range(11).map(func(points: int) -> int: return GeneRules.stars(points)), [1, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5], "stars")
	var species: Catalog.Species = Catalog.p1().species("DRG_001")
	equal(GeneRules.work_stars(dragon, "production"), species.work, "stars of the species")
	check(not GeneRules.is_guess(dragon, "production", state), "only a bred dragon has a secret")
	dragon.parent_ids = ["x", "y"]
	check(GeneRules.is_guess(dragon, "production", state), "a guess")
	dragon.known_genes = {"production": "10", "horn": "standard", "tail": "variant", "base_color": "palette_a"}
	check(not GeneRules.is_guess(dragon, "production", state), "known")
	equal(WorkRules.bonus(dragon, state), 5000, "works with its own stars")
	var unknown: PackedStringArray = GeneRules.unknown(dragon)
	check(unknown.has("hp") and unknown.has("horn:2"), "to find")
	check(not unknown.has("production") and not unknown.has("tail:2") and not unknown.has("base_color:2"), "nothing to find")
	equal(GeneRules.level_of(unknown[-1]), 2, "hidden genes come last")
	equal(GeneRules.cost("hp", state), {"food": 200} as Dictionary[String, int], "price")
	equal(GeneRules.cost("horn:2", state), {"food": 400} as Dictionary[String, int], "price of a hidden gene")
	equal(GeneRules.error(dragon, "hp", state), "FEATURE_LOCKED", "research first")
	state.research.levels["TEC_006"] = 1
	equal(GeneRules.error(dragon, "hp", state), "INSUFFICIENT", "no food")
	state.balances["food"] = 1000
	equal(GeneRules.error(dragon, "hp", state), "", "ready")
	equal(GeneRules.error(dragon, "horn:2", state), "FEATURE_LOCKED", "second level")
	state.gene_studies["a"] = GeneRules.Study.new()
	equal(GeneRules.error(dragon, "hp", state), "BUSY", "one at a time")


func test_achievements() -> void:
	var state: IslandState = IslandState.new()
	state.account.tutorial_done = true
	state.quests.lifetime["build_steps"] = 17
	var build: Catalog.Achievement = Catalog.p1().achievements[Catalog.p1().achievements.find_custom(func(series: Catalog.Achievement) -> bool: return series.event == "build_steps")]
	equal([AchievementRules.reached(build, state), AchievementRules.waiting_count(state)], [3, 0], "nothing to claim on a server that keeps it closed")
	state.achievements_enabled = true
	equal(AchievementRules.waiting_count(state), 3, "all that was reached before")
	check(TodoRules.items(state, 0).any(func(item: TodoRules.Item) -> bool: return item.kind == TodoRules.Kind.ACHIEVEMENT and item.is_urgent()), "a reminder")
	equal(AchievementRules.total(AchievementRules.waiting(build, state)).map(func(reward: Reward) -> int: return reward.qty), [600, 3], "rewards add up")
	state.account.titles_owned = {"ACH_031": true, "ACH_032": true}
	equal(AchievementRules.waiting(build, state)[-1].id, "ACH_033", "the rest")
	equal(AchievementRules.titles(state), PackedStringArray(["ACH_032", "ACH_031"]), "best first")
	equal(AchievementRules.title_of("ACH_032"), I18n.t("ui.godot.ach.build_steps") + " 2", "a title has a name")
	equal(AchievementRules.shown(state).size(), 4, "evolution is closed")
	state.evolution_enabled = true
	equal(AchievementRules.shown(state).size(), 5, "evolution counts")


func test_offspring_forecast() -> void:
	var pair: Array[DragonState] = []
	for id: String in ["a", "b"]:
		var dragon: DragonState = DragonState.new()
		dragon.id = id
		dragon.species_id = "DRG_001"
		dragon.rarity = "Common"
		for gene: String in GeneRules.potentials():
			dragon.known_genes[gene] = "4"
		pair.append(dragon)
	var a: DragonState = pair[0]
	var b: DragonState = pair[1]
	var ranges: Dictionary[String, PackedInt32Array] = GeneRules.child_ranges(a, b)
	equal(ranges["hp"], PackedInt32Array([2, 6]), "around the average of both")
	equal(GeneRules.child_ranges(a, b), ranges, "the same pair, the same answer")
	a.known_genes["hp"] = "10"
	b.known_genes["hp"] = "10"
	ranges = GeneRules.child_ranges(a, b)
	check(ranges["hp"][0] >= 6 and ranges["hp"][1] <= 10, "strong parents")
	b.known_genes.erase("hp")
	equal(GeneRules.child_ranges(a, b), {} as Dictionary[String, PackedInt32Array], "nothing is made up")
	b.known_genes["hp~"] = "2-6"
	check(GeneRules.child_ranges(a, b)["hp"][1] - GeneRules.child_ranges(a, b)["hp"][0] >= 4, "a range is enough")

	a.known_genes["horn"] = "standard"
	b.known_genes["horn"] = "variant"
	check(GeneRules.look_odds(a, b, "horn").is_empty(), "the hidden allele is a secret")
	a.known_genes["horn:2"] = "variant"
	equal(GeneRules.look_odds(a, b, "horn"), {"standard": 5000, "variant": 5000} as Dictionary[String, int], "a carrier")
	a.known_genes["base_color"] = "palette_a+palette_b"
	b.known_genes["base_color"] = "palette_a+palette_b"
	equal(GeneRules.look_odds(a, b, "base_color"), {"palette_a": 2500, "palette_a+palette_b": 5000, "palette_b": 2500} as Dictionary[String, int], "both colours show")


func test_first_evolution() -> void:
	equal(Catalog.p1().evolutions.size(), 180)
	for i: int in range(1, 31):
		equal(EvolutionRules.branches("DRG_%03d" % i).size(), 2)
	var state: IslandState = IslandState.new()
	state.account.hq_level = 5
	var dragon: DragonState = DragonState.new()
	dragon.id = "a"
	dragon.species_id = "DRG_003"
	dragon.level = 15
	dragon.age = DragonState.Age.JUVENILE
	state.dragons.append(dragon)
	state.balances = {"food": 1500, "gold": 1000}
	var assault: Catalog.Evolution = EvolutionRules.branches("DRG_003")[0]
	var guardian: Catalog.Evolution = EvolutionRules.branches("DRG_003")[1]
	check(not EvolutionRules.is_shown(dragon, state) and not EvolutionRules.can_start(dragon, guardian, state), "the server keeps it closed")
	state.evolution_enabled = true
	check(EvolutionRules.is_shown(dragon, state) and EvolutionRules.can_start(dragon, guardian, state), "ready")
	check(not EvolutionRules.can_start(dragon, assault, state), "this species has too little attack")
	dragon.parent_ids = ["x", "y"]
	equal(EvolutionRules.needs(dragon, assault, state)[-1].met, EvolutionRules.Met.UNKNOWN, "a bred dragon may be better")
	check(EvolutionRules.can_start(dragon, assault, state), "the server decides")
	dragon.known_genes["atk~"] = "4-8"
	equal([EvolutionRules.needs(dragon, assault, state)[-1].met, GeneRules.value_text(dragon, "atk")], [EvolutionRules.Met.YES, "4–8"], "all of the range is enough")
	dragon.known_genes["atk~"] = "1-5"
	equal(EvolutionRules.needs(dragon, assault, state)[-1].met, EvolutionRules.Met.UNKNOWN, "it may be enough")
	check(GeneRules.unknown(dragon).has("atk"), "a range can still be studied")
	dragon.known_genes["atk"] = "3"
	check(not EvolutionRules.can_start(dragon, assault, state), "now it is known")
	dragon.level = 14
	check(not EvolutionRules.can_start(dragon, guardian, state), "level")
	dragon.level = 15
	state.balances["food"] = 1499
	equal(EvolutionRules.reason(dragon, guardian, state), I18n.t("ui.bld.short", {"what": "1 " + I18n.t("res.food").to_lower()}))
	state.balances["food"] = 1500
	equal(EvolutionRules.refund(guardian), {"food": 750, "gold": 500} as Dictionary[String, int])
	var plain: int = EvolutionRules.level_cap(dragon)
	state.evolution = EvolutionRules.Running.new()
	state.evolution.dragon = "a"
	state.evolution.end_at = 100
	check(EvolutionRules.finished(state, 99).is_empty() and EvolutionRules.finished(state, 100).size() == 1, "ready on time")
	equal([TodoRules.next_at(state, 50), EvolutionRules.can_start(dragon, guardian, state)], [100, true], "it can wait in line")
	var order: EvolutionRules.Running = EvolutionRules.Running.new()
	order.dragon = dragon.id
	state.evolution_queue.append(order)
	equal([EvolutionRules.place_of(dragon, state), EvolutionRules.can_start(dragon, guardian, state)], [0, false], "one place in line")
	state.research.levels["TEC_027"] = 1
	equal(EvolutionRules.queue_capacity(state), 2)
	state.evolution_queue.clear()
	state.evolution = null
	dragon.form = guardian.id
	equal([EvolutionRules.level_cap(dragon) - plain, EvolutionRules.attempts_left(dragon)], [2, 2])
	equal(dragon.display_name("en"), guardian.name.en)
	dragon.nickname = "Bông"
	equal(dragon.display_name("en"), "Bông", "a given name stays")
	state.evolution_enabled = false
	check(EvolutionRules.is_shown(dragon, state), "a form stays visible with the flag off")


func test_second_evolution() -> void:
	var state: IslandState = IslandState.new()
	state.account.hq_level = 10
	state.balances = {"food": 12000, "gold": 6000, "crystal": 200}
	var first: Catalog.Evolution = EvolutionRules.branches("DRG_001")[0]
	var second: Catalog.Evolution = EvolutionRules.following(first.id)
	equal([second.id, second.tier, second.branch, EvolutionRules.following(second.id).id], ["EVO_002", 2, first.branch, "EVO_003"], "the branch goes on")
	var dragon: DragonState = DragonState.new()
	dragon.id = "a"
	dragon.species_id = "DRG_001"
	dragon.level = 30
	dragon.age = DragonState.Age.ADULT
	var skill: DragonState.Skill = DragonState.Skill.new()
	skill.id = "SKL_001"
	skill.level = 3
	dragon.skills.append(skill)
	state.dragons.append(dragon)
	state.evolution_enabled = true
	state.second_forms_enabled = true
	equal([EvolutionRules.choices(dragon).size(), EvolutionRules.can_start(dragon, second, state)], [2, false], "the first form comes first")
	dragon.form = first.id
	equal(EvolutionRules.choices(dragon), [second] as Array[Catalog.Evolution])
	check(EvolutionRules.can_start(dragon, second, state), "ready")
	state.second_forms_enabled = false
	check(not EvolutionRules.can_start(dragon, second, state), "its own switch")
	equal(CodexRules.shown_forms(state).size(), 60, "the book waits too")
	state.second_forms_enabled = true
	equal(CodexRules.shown_forms(state).size(), 120)
	skill.level = 2
	equal([EvolutionRules.needs(dragon, second, state)[-1].id, EvolutionRules.can_start(dragon, second, state)], ["skill", false])
	skill.level = 3
	dragon.age = DragonState.Age.JUVENILE
	check(not EvolutionRules.can_start(dragon, second, state), "adults only")
	dragon.age = DragonState.Age.ADULT
	state.balances["crystal"] = 199
	check(not EvolutionRules.can_start(dragon, second, state), "crystal is part of the price")
	equal([EvolutionRules.refund(second)["crystal"], EvolutionRules.seconds(second)], [100, 43200])
	dragon.form = second.id
	equal([EvolutionRules.steps(dragon), EvolutionRules.attempts_left(dragon), EvolutionRules.gained(second.id, "atk"), EvolutionRules.is_open(EvolutionRules.choices(dragon)[0], state)], [2, 1, 32, false], "bonuses add up")


func test_third_evolution() -> void:
	var state: IslandState = IslandState.new()
	state.account.hq_level = 18
	state.balances = {"food": 80000, "gold": 50000, "crystal": 1500}
	state.inventory["ITM_008"] = 1
	state.evolution_enabled = true
	state.second_forms_enabled = true
	var third: Catalog.Evolution = Catalog.p1().evolution("EVO_003")
	var dragon: DragonState = DragonState.new()
	dragon.id = "a"
	dragon.species_id = "DRG_001"
	dragon.level = 42
	dragon.age = DragonState.Age.ADULT
	dragon.form = third.from
	state.dragons.append(dragon)
	check(not EvolutionRules.can_start(dragon, third, state), "its own switch")
	equal(CodexRules.shown_forms(state).size(), 120, "the book waits too")
	equal(BagRules.sources(Catalog.p1().item("ITM_008"), state).size(), 1, "no daily scale while closed")
	state.third_forms_enabled = true
	equal([CodexRules.shown_forms(state).size(), BagRules.sources(Catalog.p1().item("ITM_008"), state).size()], [180, 2])
	equal([EvolutionRules.needs(dragon, third, state)[-1].id, EvolutionRules.can_start(dragon, third, state)], ["lineage", false], "blood counts")
	var mate: DragonState = DragonState.new()
	mate.id = "b"
	mate.species_id = "DRG_002"
	equal(EvolutionRules.child_descends(dragon, mate, state), EvolutionRules.Met.YES, "a parent that evolved twice")
	equal(EvolutionRules.child_descends(mate, mate, state), EvolutionRules.Met.NO)
	mate.parent_ids = ["a", "gone"]
	equal(EvolutionRules.child_descends(mate, mate, state), EvolutionRules.Met.YES, "a grandparent still on the island")
	mate.parent_ids = ["gone", ""]
	state.heirs["b"] = true
	equal(EvolutionRules.child_descends(mate, mate, state), EvolutionRules.Met.UNKNOWN, "the ancestor is out of sight")
	state.heirs["a"] = true
	var fits: bool = third.base >= third.least
	equal(EvolutionRules.can_start(dragon, third, state), fits, "the species decides the potential of a wild dragon")
	equal(EvolutionRules.reason(dragon, third, state), "", "everything is paid for")
	state.inventory["ITM_008"] = 0
	check(EvolutionRules.reason(dragon, third, state).contains("Vảy cổ"), "the missing item is named")
	state.balances["gold"] = 1
	check(not EvolutionRules.reason(dragon, third, state).contains("Vảy cổ"), "resources come first")
	equal([EvolutionRules.items(third), EvolutionRules.refund(third)["gold"], EvolutionRules.seconds(third)], [{"ITM_008": 1} as Dictionary[String, int], 25000, 86400])
	dragon.form = third.id
	equal([EvolutionRules.gained(third.id, "atk"), EvolutionRules.attempts_left(dragon), EvolutionRules.choices(dragon).size()], [48, 0, 0], "bonuses add up")


func test_branches_and_extra_tries() -> void:
	var state: IslandState = IslandState.new()
	state.account.hq_level = 18
	state.balances = {"food": 750, "gold": 500}
	state.evolution_enabled = true
	var ways: Array[Catalog.Evolution] = EvolutionRules.branches("DRG_001")
	var dragon: DragonState = DragonState.new()
	dragon.id = "a"
	dragon.species_id = "DRG_001"
	dragon.level = 15
	dragon.age = DragonState.Age.JUVENILE
	dragon.known_genes = {"hp": "6", "atk": "6", "def": "6"}
	state.dragons.append(dragon)
	equal(EvolutionRules.other_branch(dragon), null, "nothing to switch from")
	dragon.form = ways[0].id
	equal([EvolutionRules.other_branch(dragon).id, EvolutionRules.can_start(dragon, ways[1], state)], [ways[1].id, false], "its own switch")
	state.branches_enabled = true
	check(EvolutionRules.can_start(dragon, ways[1], state), "half the price is enough")
	state.balances["gold"] = 499
	check(not EvolutionRules.can_start(dragon, ways[1], state), "and not less")
	state.balances["gold"] = 500
	equal([EvolutionRules.refund(ways[1], true)["food"], EvolutionRules.seconds(ways[1], true)], [375, 43200])
	equal(EvolutionRules.items(Catalog.p1().evolution("EVO_003"), true), {} as Dictionary[String, int], "one scale has no half")
	dragon.next_switch_at = 100
	equal([EvolutionRules.can_start(dragon, ways[1], state, 99), EvolutionRules.can_start(dragon, ways[1], state, 100)], [false, true], "a week of rest")
	state.evolution = EvolutionRules.Running.new()
	state.evolution.dragon = "b"
	equal(EvolutionRules.reason(dragon, ways[1], state), I18n.t("ui.evo.switch.busy"), "a switch never waits in line")
	state.evolution = null
	# Bậc hai của nhánh kia không đòi gen riêng, nhưng rồng phải đủ gen đã mở ra nhánh đó.
	dragon.form = EvolutionRules.following(ways[0].id).id
	dragon.known_genes[ways[1].gene] = str(ways[1].least - 1)
	var across: Catalog.Evolution = EvolutionRules.other_branch(dragon)
	check(EvolutionRules.needs(dragon, across, state).any(func(need: EvolutionRules.Need) -> bool: return need.id == "gene" and need.met == EvolutionRules.Met.NO), "the gene of the first form counts")
	dragon.switches = 1
	equal([EvolutionRules.attempts_left(dragon), EvolutionRules.can_extend(dragon, state)], [0, true])
	equal(EvolutionRules.reason(dragon, EvolutionRules.following(dragon.form), state), I18n.error_text("NO_EVOLUTION_ATTEMPT"))
	dragon.extra_tries = EvolutionRules.extra_max()
	equal([EvolutionRules.attempts(dragon), EvolutionRules.attempts_left(dragon), EvolutionRules.can_extend(dragon, state)], [6, 3, false], "three more at most")


func test_form_gifts() -> void:
	var state: IslandState = IslandState.new()
	var first: Catalog.Evolution = Catalog.p1().evolution("EVO_001")
	var tell := func(node: Catalog.Evolution) -> Array:
		return EvolutionRules.gifts(node, state).map(func(gift: Reward) -> String: return "%s %d" % [gift.id, gift.qty])
	var sources := func() -> Array:
		return BagRules.sources(Catalog.p1().item("ITM_007"), state).map(func(source: Catalog.ItemSource) -> String: return source.kind)
	equal([tell.call(first), sources.call()], [[], ["recipe"]], "its own switch")
	state.form_gifts_enabled = true
	check(sources.call().has("evolution"), "the bag tells where it comes from")
	equal(tell.call(first), ["dragon_xp 1000", "ITM_006 2", "ITM_007 1"], "the first of its tier")
	state.codex_forms["EVO_004"] = true
	equal(tell.call(first), ["dragon_xp 1000", "ITM_006 2"], "the tier is known")
	equal(tell.call(Catalog.p1().evolution("EVO_003")), ["dragon_xp 8000", "ITM_006 2", "ITM_007 1"])
	state.codex_forms["EVO_001"] = true
	equal(tell.call(first), [], "once per form")


func test_decorations() -> void:
	var state: IslandState = _state()
	state.buildings.clear()
	state.account.tutorial_done = true
	state.account.hq_level = 2
	state.balances["gold"] = 120
	state.account.tutorial_flags["road_and_obstacle"] = true
	check(not DecorRules.is_open(state), "the server does not sell them")
	state.decor_enabled = true
	check(DecorRules.is_open(state), "open")
	var all: Array[Catalog.DecorKind] = Catalog.p1().decorations
	equal(all.size(), DecorRules.SETS.size() * DecorRules.PER_SET, "five full sets")
	equal(DecorRules.error(all[0], state), "")
	equal(DecorRules.error(all[12], state), "HQ_LOCKED")
	state.balances["gold"] = 90
	equal(DecorRules.error(all[6], state), "INSUFFICIENT")
	state.decor_kept[all[12].id] = 1
	equal(DecorRules.error(all[12], state), "", "an owned piece is free")
	var statue: Decoration = Decoration.new()
	statue.id = "DC1"
	statue.type_id = "DEC_004"
	statue.cell = Vector2i(20, 20)
	state.decor[statue.id] = statue
	equal(DecorRules.at(state, Vector2i(21, 21)), "DC1", "two by two")
	equal(DecorRules.at(state, Vector2i(22, 21)), "")
	check(not BuildRules.is_free(Rect2i(21, 21, 1, 1), state), "taken")
	check(BuildRules.is_free(Rect2i(21, 21, 2, 2), state, "DC1"), "it does not block itself")
	for kind: Catalog.DecorKind in all:
		var bounds: AABB = DecorModel.mesh(kind.id).get_aabb()
		check(maxf(bounds.size.x, bounds.size.z) <= kind.size + 0.1 and bounds.position.y > -0.2, kind.id + " stays on its cells")
		var node: MeshInstance3D = DecorModel.instance(kind.id)
		check(node.material_override != null or node.mesh.surface_get_material(0) != null, kind.id + " has its colours")
		node.free()


func test_roads() -> void:
	var state: IslandState = _state()
	state.buildings.clear()
	state.account.tutorial_done = true
	state.account.hq_level = 4
	state.account.tutorial_flags.erase("road_and_obstacle")
	check(not RoadRules.is_open(state), "the first journey teaches it")
	for flag: String in ["road_and_obstacle", "TUT_018.road5", "road:30:31"] as Array[String]:
		state.account.tutorial_flags[flag] = true
	check(RoadRules.is_open(state), "open")
	state.roads[Vector2i(20, 20)] = 1
	equal(RoadRules.tiles(state).size(), 2, "the starter road counts")
	check(not RoadRules.can_lay(Vector2i(20, 20), state) and not RoadRules.can_lay(Vector2i(15, 20), state), "taken, outside")
	check(not BuildRules.can_place(Catalog.p1().building(IslandState.FARM), Vector2i(18, 18), state), "nothing is built on a road")
	var cells: Array[Vector2i] = RoadRules.line(Vector2i(20, 20), Vector2i(23, 21))
	equal(cells.size(), 4, "every step shares a side")
	equal(cells[-1], Vector2i(23, 21))
	equal(RoadRules.payload(cells.slice(2)), "%d,%d;23,21" % [cells[2].x, cells[2].y])
	state.roads_kept = 1
	equal(RoadRules.quote(cells, state).gold, 30, "one is kept")
	state.account.hq_level = 5
	check(RoadRules.can_lay(Vector2i(20, 20), state), "a new era brings a new material")
	cells.append(Vector2i(20, 20))
	var quote: RoadRules.Quote = RoadRules.quote(cells, state)
	equal([quote.added, quote.from_store, quote.renewed, quote.gold], [4, 1, 1, 87], "three new and one at half price")


func test_story_is_one_chain_that_counts_past_work() -> void:
	var tale: StoryCatalog = StoryCatalog.load_once()
	equal(tale.chapters.size(), 5)
	var before: String = ""
	for chapter: StoryCatalog.Chapter in tale.chapters:
		equal(chapter.quests.size(), 5, chapter.id)
		check(Art.npc(chapter.id) != null, chapter.id + " has a portrait")
		for quest: StoryCatalog.Quest in chapter.quests:
			equal(quest.previous, before, quest.id + " follows the one before")
			before = quest.id
	var state: IslandState = IslandState.new()
	equal(StoryRules.current(state), null, "the tutorial comes first")
	state.account.tutorial_done = true
	state.quests.lifetime["collect_food"] = 199
	equal(StoryRules.current(state).id, "STQ_001")
	equal(StoryRules.claimable_count(state), 0)
	state.quests.lifetime["collect_food"] = 200
	equal(StoryRules.claimable_count(state), 0, "the server keeps the story closed")
	state.story_enabled = true
	equal(StoryRules.claimable_count(state), 1)
	equal(StoryRules.status(tale.quest("STQ_002"), state), QuestRules.Status.LOCKED)
	for i: int in range(1, 6):
		state.quests.claimed["STQ_00%d" % i] = 1
	check(StoryRules.is_done(tale.chapters[0], state), "chapter one is told")
	equal(StoryRules.current_chapter(state).id, "CHP_002")
	for i: int in range(6, 26):
		state.quests.claimed["STQ_%03d" % i] = 1
	equal(StoryRules.current(state), null, "the story is over")
	equal(StoryRules.current_chapter(state).id, "CHP_005")


func test_harvest_bubbles_never_cover_each_other() -> void:
	var alone: PackedVector2Array = [Vector2(100, 100), Vector2(400, 100)]
	equal(BubbleLayout.spread(alone, 60), alone, "bubbles with room stay put")
	var crowd: PackedVector2Array = []
	for i: int in 9:
		crowd.append(Vector2(300 + (i % 3) * 12, 300 + (i / 3) * 9))
	crowd.append(crowd[0])
	var placed: PackedVector2Array = BubbleLayout.spread(crowd, 54)
	for i: int in placed.size():
		for j: int in range(i + 1, placed.size()):
			check(placed[i].distance_to(placed[j]) >= 50.0, "bubbles %d and %d touch: %s" % [i, j, placed[i].distance_to(placed[j])])
	check(BubbleLayout.diameter(200) < BubbleLayout.diameter(40), "smaller from afar")


func test_speech_is_cut_between_sentences() -> void:
	equal(StoryRules.bubbles("Đủ thức ăn rồi. Mầm sống cần được chăm từng ngày. Hãy tiếp tục giữ đảo xanh tươi nhé."),
		PackedStringArray(["Đủ thức ăn rồi. Mầm sống cần được chăm từng ngày.", "Hãy tiếp tục giữ đảo xanh tươi nhé."]))
	equal(StoryRules.bubbles("Không có dấu chấm"), PackedStringArray(["Không có dấu chấm"]))
	for chapter: StoryCatalog.Chapter in StoryCatalog.load_once().chapters:
		for quest: StoryCatalog.Quest in chapter.quests:
			for text: Text2 in [quest.start, quest.complete, quest.companion] as Array[Text2]:
				equal(" ".join(StoryRules.bubbles(text.vi)), text.vi, quest.id)
				equal(" ".join(StoryRules.bubbles(text.en)), text.en, quest.id)


func test_quest_periods_end_at_utc_midnight() -> void:
	# 2026-12-24 04:00 UTC là thứ Năm.
	var now: int = 1_798_084_800
	equal(Time.get_datetime_string_from_unix_time(QuestRules.resets_at("daily", now)), "2026-12-25T00:00:00")
	equal(Time.get_datetime_string_from_unix_time(QuestRules.resets_at("weekly", now)), "2026-12-28T00:00:00")
	equal(Time.get_datetime_string_from_unix_time(QuestRules.resets_at("weekly", QuestRules.resets_at("weekly", now))), "2027-01-04T00:00:00")


## Tỷ lệ tương phản WCAG: 4,5 cho chữ thường, 3 cho chữ lớn và chữ trên nút khóa.
func test_text_stands_out_from_its_background() -> void:
	for ground: Color in [Palette.PANEL, Palette.RAISED, Palette.SELECTED, Palette.PAPER, Palette.CARD, Palette.CELL] as Array[Color]:
		for ink: Color in [Palette.TEXT, Palette.TEXT_SOFT, Palette.DANGER_TEXT, Palette.SUCCESS_TEXT] as Array[Color]:
			_contrast(ink, ground, 4.5)
		for rarity: String in Palette.RARITY:
			_contrast(Palette.RARITY[rarity], ground, 3.0)
	for ground: Color in [Palette.BUTTON, Palette.HONEY, Palette.PANEL.darkened(0.03)] as Array[Color]:
		_contrast(Palette.TEXT, ground, 4.5)
	_contrast(Palette.TEXT_SOFT, Palette.SHUT, 3.0)
	_contrast(Palette.TEXT_WOOD, Color(Palette.TOAST, 1.0), 4.5)
	_contrast(Palette.TEXT_SCENE, Palette.DANGER, 4.5)
	_contrast(Palette.TEXT_FAINT, Color.WHITE, 4.5)
	_contrast(Palette.TEXT_WOOD, Palette.WOOD_DARK, 4.5)


func _contrast(ink: Color, ground: Color, least: float) -> void:
	var a: float = ink.srgb_to_linear().get_luminance()
	var b: float = ground.srgb_to_linear().get_luminance()
	var ratio: float = (maxf(a, b) + 0.05) / (minf(a, b) + 0.05)
	check(ratio >= least, "%s on %s is %.2f, needs %.1f" % [ink.to_html(false), ground.to_html(false), ratio, least])


static func _todo(state: IslandState, now: int, kind: TodoRules.Kind) -> TodoRules.Item:
	for item: TodoRules.Item in TodoRules.items(state, now):
		if item.kind == kind:
			return item
	return null


func _state() -> IslandState:
	return IslandCodec.decode_reply(FileAccess.get_file_as_bytes(FIXTURE), 0).state


func test_a_blocked_spot_says_why() -> void:
	var state: IslandState = _state()
	var hq: BuildingState = state.building_of_type(IslandState.HQ)
	var one: Vector2i = Vector2i.ONE
	var name: String = I18n.name_of(Catalog.p1().building(IslandState.HQ).name)
	equal(BuildRules.blocked_text(Rect2i(Vector2i(hq.x, hq.y), one), state), I18n.t("ui.place.overlap_building", {"name": name}))
	equal(BuildRules.blocked_text(Rect2i(Vector2i(-9, -9), one), state), I18n.t("ui.place.outside"))
	var free: Vector2i = BuildRules.nearest_free(1, Vector2i(hq.x, hq.y), state)
	equal(BuildRules.blocked_text(Rect2i(free, one), state), "")
	state.roads[free] = 1
	equal(BuildRules.blocked_text(Rect2i(free, one), state), I18n.t("ui.place.overlap_road"))


func test_a_double_tap_steps_closer_then_back_out() -> void:
	equal(IslandCamera.next_stop(110, 110), IslandCamera.START_DISTANCE)
	equal(IslandCamera.next_stop(IslandCamera.START_DISTANCE, 110), IslandCamera.NEAR_DISTANCE)
	equal(IslandCamera.next_stop(IslandCamera.NEAR_DISTANCE, 110), 110.0)


func test_an_upgrade_says_what_it_brings() -> void:
	var state: IslandState = _state()
	var farm: BuildingState = BuildingState.new()
	farm.type_id = "BLD_004"
	farm.level = 1
	var def: Catalog.Building = Catalog.p1().building("BLD_004")
	farm.rate_per_hour_milli = def.level(1).rate * 1500
	farm.buffer_cap = def.level(1).capacity
	var gains: PackedStringArray = BuildRules.gains(farm, 2, state)
	equal(gains[0], I18n.t("ui.bld.gain.rate", {"a": I18n.number(def.level(1).rate * 3 / 2), "b": I18n.number(def.level(2).rate * 3 / 2)}), "bonuses carry over")
	equal(gains[1], I18n.t("ui.bld.gain.capacity", {"a": I18n.number(def.level(1).capacity), "b": I18n.number(def.level(2).capacity)}))
	# Mọi mức thêm từ rồng: số ở dòng nâng cấp phải bằng số trên thanh sản lượng.
	for kind: String in ["BLD_004", "BLD_005", "BLD_006", "BLD_007"]:
		farm.type_id = kind
		var levels: Catalog.Building = Catalog.p1().building(kind)
		if levels == null or levels.level(1).rate == 0:
			continue
		farm.buffer_cap = levels.level(1).capacity
		for bonus: int in range(0, 101):
			farm.rate_per_hour_milli = levels.level(1).rate * (1000 + bonus * 10)
			var shown: String = I18n.number(farm.rate_per_hour_milli / 1000)
			check(BuildRules.gains(farm, 2, state)[0].begins_with(shown + " "), "%s +%d%% shows %s" % [kind, bonus, shown])
	farm.type_id = "BLD_008"
	check(BuildRules.gains(farm, 2, state)[0].contains(I18n.number(1350)), "the warehouse protects more")
	farm.level = 25
	equal(BuildRules.gains(farm, 26, state).size(), 0, "nothing after the last level")
	state.balances["wood"] = 80
	equal(BuildRules.missing_text({"wood": 200} as Dictionary[String, int], state), I18n.t("ui.bld.short", {"what": "120 " + I18n.t("res.wood").to_lower()}))


func test_news_of_the_herd() -> void:
	var before: IslandState = _state()
	var after: IslandState = _state()
	equal(HerdRules.news(before, after).size(), 0, "nothing happened")
	before.dragons[0].age = DragonState.Age.JUVENILE
	after.dragons[0].age = DragonState.Age.ADULT
	var done: EvolutionRules.Running = EvolutionRules.Running.new()
	done.dragon = after.dragons[0].id
	after.evolution_ready.append(done)
	var job: JobState = JobState.new()
	job.id = "JOB_NEWS"
	job.kind = JobState.Kind.BREED
	before.jobs.append(job)
	equal(HerdRules.news(before, after).size(), 2, "a cancelled breeding brings no egg")
	after.eggs.append(EggState.new())
	var news: PackedStringArray = HerdRules.news(before, after)
	equal(news.size(), 3)
	check(news[0].contains(after.dragons[0].display_name(I18n.locale)), news[0])


func test_notices_take_turns() -> void:
	var notice: Notice = Notice.new()
	Settings.add_child(notice)
	notice.add("one")
	notice.add("two")
	equal(notice._label.text, "one")
	notice._next()
	equal(notice._label.text, "two")
	notice.say("now")
	equal(notice._label.text, "now", "an answer to a tap does not wait")
	notice._next()
	check(not notice.visible, "all told")
	notice.free()


func test_history_names_and_filters_refunds() -> void:
	var state: IslandState = IslandState.new()
	equal(HistoryRules.shown(state).size(), 0)
	for row: Array in [["upgrade", "BLD_004", 5], ["research", "TEC_018", 2], ["evolve", Catalog.p1().evolutions[0].id, 0], ["specialize", "BLD_004_buffer", 0], ["build", "BLD_005", 1]]:
		var item: RefundRecord = RefundRecord.new()
		item.kind = row[0]
		item.subject = row[1]
		item.level = row[2]
		state.history.append(item)
	equal(HistoryRules.shown(state)[0].kind, "build", "newest first")
	equal(HistoryRules.shown(state, "building").size(), 3)
	equal(HistoryRules.groups(state), ["building", "research", "evolution"] as Array[String])
	for item: RefundRecord in state.history:
		var text: String = HistoryRules.title(item)
		check(not text.contains("ui.") and not text.contains(item.subject) and not text.contains("{"), text)
	check(HistoryRules.title(state.history[0]).contains("5"), "the level is told")


func test_build_card_tells_the_time() -> void:
	var state: IslandState = IslandState.new()
	var def: Catalog.Building = Catalog.Building.new()
	def.levels.append(Catalog.BuildingLevel.new())
	def.levels[0].seconds = SpecRules.free_seconds(state)
	equal(BuildRules.time_text(def, state), I18n.t("ui.research.instant"))
	def.levels[0].seconds += 1
	check(BuildRules.time_text(def, state) != I18n.t("ui.research.instant"), "longer than the free limit tells the time")
