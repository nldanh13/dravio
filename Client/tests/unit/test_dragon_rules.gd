extends TestCase
## Luật ấp, lai, kỹ năng, trang bị, chế tạo, túi, thư và Sách rồng, đối chiếu với số của máy chủ.

const FIXTURE: String = "res://tests/fixtures/battle_reply.bin"
const NOW: int = 1800000000


func test_hatch_order_uses_newest_then_id_for_ties() -> void:
	var state: IslandState = IslandState.new()
	var older: EggState = _egg("EGG_1", "DRG_004", "Rare")
	older.received_at = NOW - 10
	var recent: EggState = _egg("EGG_3", "DRG_004", "Rare")
	recent.received_at = NOW - 1
	var same_time: EggState = _egg("EGG_2", "DRG_004", "Rare")
	same_time.received_at = NOW - 1
	var quick: EggState = _egg("EGG_4", "DRG_004", "Common")
	quick.received_at = NOW - 5
	state.eggs.assign([older, recent, same_time, quick])
	equal(HatchRules.sorted_eggs(state), [same_time, recent, quick, older], "newest")
	equal(HatchRules.sorted_eggs(state, "rarity"), [same_time, recent, older, quick], "rarity")
	equal(HatchRules.sorted_eggs(state, "time"), [quick, same_time, recent, older], "time")
	equal(state.eggs, [older, recent, same_time, quick], "inventory unchanged")


func test_hatching() -> void:
	var state: IslandState = _state()
	equal(HatchRules.owned_cap(4), 24, "owned cap")
	equal(HatchRules.egg_cap(state), 6 + state.nest_level() / 2, "egg cap")
	var egg: EggState = _egg("EGG_1", "DRG_004", "Rare")
	state.eggs.append(egg)
	equal(HatchRules.seconds(egg), 7200, "rare small egg")
	egg.hatch_seconds = 60
	equal(HatchRules.seconds(egg), 60, "the server's time wins")
	equal(HatchRules.start_block(state), "", "free nest")
	equal(HatchRules.start_payload(egg), "egg_id=EGG_1&slot_id=1&preview_id=pv_EGG_1")
	state.jobs.append(_job("JOB_1", JobState.Kind.INCUBATE, NOW + 10))
	equal(HatchRules.start_block(state), "ui.hatch.no_slot")
	equal(HatchRules.ready_count(state, NOW), 0)
	equal(HatchRules.ready_count(state, NOW + 10), 1)
	state.jobs.append(_job("JOB_2", JobState.Kind.BREED, NOW + 10))
	equal(HatchRules.egg_used(state), 2, "a running pair holds one egg slot")


func test_ready_egg_keeps_the_last_owned_place_when_the_active_roster_is_full() -> void:
	var state: IslandState = IslandState.new()
	state.account.hq_level = 1
	state.hatch_slots = 2
	state.active_cap = 1
	state.dragons.append(DragonState.new())
	var cap: int = HatchRules.owned_cap(state.account.hq_level)
	while state.owned_count() < cap - 1:
		state.preserved.append(DragonState.new())
	check(RosterRules.active_full(state), "new dragon will be preserved")
	equal(HatchRules.start_block(state), "", "one place left in the collection")
	state.jobs.append(_job("H", JobState.Kind.INCUBATE, NOW))
	equal(HatchRules.ready_count(state, NOW), 1)
	equal(HatchRules.start_block(state), "error.DRAGON_CAP_FULL", "a spare nest is not an ownership slot")
	state.jobs.clear()
	var baby: DragonState = DragonState.new()
	baby.id = "baby"
	state.preserved.append(baby)
	equal(state.owned_count(), cap)
	equal(state.preserved_dragon(baby.id), baby)
	equal(HatchRules.start_block(state), "error.DRAGON_CAP_FULL")


func test_helpers() -> void:
	var state: IslandState = _state()
	var dragon: DragonState = state.dragon("DRG_A4")
	dragon.age = DragonState.Age.ADULT
	dragon.satiety = 100
	dragon.energy = 100
	var full: int = 1000 * Catalog.p1().species(dragon.species_id).work
	check(full >= 1000 and full <= 5000, "one to five stars")
	equal(WorkRules.bonus(dragon), full)
	dragon.age = DragonState.Age.JUVENILE
	equal(WorkRules.bonus(dragon), full * 3 / 4, "young")
	dragon.satiety = 24
	equal(WorkRules.bonus(dragon), full * 3 / 4 / 2, "young and hungry")
	equal(WorkRules.block(dragon), "ui.work.hungry")
	dragon.satiety = 25
	dragon.energy = 39
	equal(WorkRules.block(dragon), "ui.work.tired")
	dragon.energy = 40
	equal(WorkRules.block(dragon), "")
	equal(WorkRules.percent_text(3000), "+30%")
	var farm: BuildingState = state.building_of_type("BLD_004")
	var plain: float = Catalog.p1().building("BLD_004").level(farm.level).rate
	equal(WorkRules.rate(farm, 3000, state), int(plain * 1.3), "rate with a helper")
	equal(WorkRules.rate(farm, 90000, state), int(plain * 2), "never more than double")
	var builder: int = 500 + 500 * Catalog.p1().species(dragon.species_id).build
	dragon.satiety = 100
	equal(WorkRules.build_bonus(dragon), builder * 3 / 4, "young builder")
	dragon.age = DragonState.Age.ADULT
	equal(WorkRules.build_bonus(dragon), builder, "builder")
	var job: JobState = _job("JOB_1", JobState.Kind.UPGRADE, NOW + 1000)
	dragon.energy = 100
	equal(WorkRules.end_with(job, dragon, NOW, state), NOW + ceili(1000 * 10000.0 / (10000 + builder)), "short work")
	dragon.energy = 26
	job.end_at = NOW + 100000
	equal(WorkRules.end_with(job, dragon, NOW, state), NOW + 100000 - 3600 * builder / 10000, "one hour of help")
	state.jobs.assign([job])
	state.account.builders_owned = 2
	check(WorkRules.can_join(job.target_id, state), "a free builder can join")
	state.work_crews[job.target_id] = 2
	equal([state.busy_builders(), state.free_builders(), WorkRules.crew_speed(2)], [2, 0, 165])
	check(not WorkRules.can_join(job.target_id, state), "nobody is free")
	state.work_crews.clear()
	var pause: WorkPause = WorkPause.new()
	pause.at = job.start_at + 300
	pause.left = 900
	state.work_pauses[job.target_id] = pause
	job.end_at = JobState.PAUSED
	equal([state.busy_builders(), pause.done(job), BagRules.speedup_targets(state, NOW).size(), TodoRules.next_at(state, NOW) < JobState.PAUSED], [0, 0.25, 0, true], "paused")
	state.work_pauses.clear()
	state.jobs.clear()
	dragon.age = DragonState.Age.BABY
	equal(WorkRules.block(dragon, true), "ui.work.young")
	check(WorkRules.candidates(farm.id, state).size() == state.dragons.size(), "everyone on the island is listed")


func test_teaching_and_work_skills() -> void:
	var state: IslandState = _state()
	var teacher: DragonState = state.dragon("DRG_A4")
	var pupil: DragonState = state.dragon("DRG_A6")
	for dragon: DragonState in state.dragons:
		dragon.skills.clear()
		dragon.task = null
	pupil.species_id = teacher.species_id
	state.inventory.clear()
	var skill: DragonState.Skill = DragonState.Skill.new()
	skill.id = "SKL_006"
	skill.level = 2
	teacher.skills.append(skill)
	equal(SkillRules.lessons(pupil, state, NOW).size(), 0, "level 2 cannot teach")
	skill.level = 3
	equal(SkillRules.lessons(pupil, state, NOW).map(func(def: Catalog.Skill) -> String: return def.id), ["SKL_006"])
	equal(SkillRules.lessons(teacher, state, NOW).size(), 0, "nobody teaches itself")
	equal(SkillRules.teachers(pupil, "SKL_006", state, NOW), [teacher] as Array[DragonState])
	state.account.hq_level = 10
	equal(SkillRules.teach_price(state), 1350)
	var plain: int = WorkRules.bonus(teacher)
	skill.slot = 1
	equal(WorkRules.bonus(teacher), mini(WorkRules.MAX_HELP, plain + 700), "an equipped work skill")
	skill.id = SkillRules.UPGRADES_ONLY
	check(WorkRules.build_bonus(teacher) > WorkRules.build_bonus(teacher, true), "only for upgrades")


func test_breeding() -> void:
	var state: IslandState = _state()
	var a: DragonState = state.dragon("DRG_A4")
	var b: DragonState = state.dragon("DRG_A6")
	equal(BreedRules.reason(state.dragon("DRG_A3"), NOW), "ui.breed.reason.age")
	equal(BreedRules.reason(state.dragon("DRG_A1"), NOW), "ui.breed.reason.busy")
	equal(BreedRules.reason(a, NOW), "")
	check(BreedRules.kin(state, a, state.dragon("DRG_G1")), "parent and child")
	check(not BreedRules.kin(state, a, b), "strangers")
	check(BreedRules.compatible(a, b), "same family")
	check(not BreedRules.compatible(a, state.dragon("DRG_A1")), "other family")
	# Sử thi và Huyền thoại trung bình 3,5 bậc, làm tròn lên bậc 4.
	var cost: Dictionary[String, int] = BreedRules.cost(a, b, 4)
	equal(cost, {"food": 2250, "gold": 1350} as Dictionary[String, int], "price")
	equal(BreedRules.seconds(a, b), 7200 if Catalog.p1().species(a.species_id).size != "large" and Catalog.p1().species(b.species_id).size != "large" else 10800)
	var total: int = 0
	for share: int in BreedRules.rarity_odds(a, b).values():
		total += share
	equal(total, 10000, "rarity odds")
	equal(BreedRules.pair_block(state, a, null, NOW), "ui.breed.need_pair")
	equal(BreedRules.pair_block(state, a, b, NOW), "")
	equal(BreedRules.pair_block(state, a, state.dragon("DRG_G1"), NOW), "ui.breed.reason.age")
	state.balances["gold"] = 0
	equal(BreedRules.pair_block(state, a, b, NOW), "error.INSUFFICIENT")
	equal(BreedRules.payload(state, a, b), "parent_a_id=DRG_A4&parent_b_id=DRG_A6&preview_id=pv_%d_4_DRG_A4_DRG_008_Epic_%s_0_DRG_A6_DRG_010_Legendary_%s_0" % [state.session_epoch, a.element, b.element])


func test_every_pair_has_full_odds() -> void:
	var pairs: int = 0
	for a: Catalog.Species in Catalog.p1().species_list:
		for b: Catalog.Species in Catalog.p1().species_list:
			var children: Dictionary[String, int] = Catalog.p1().offspring(a.id, b.id)
			if children.is_empty():
				continue
			pairs += 1
			var total: int = 0
			for id: String in children:
				total += children[id]
				check(Catalog.p1().species(id) != null, "child " + id)
			equal(total, 10000, a.id + "+" + b.id)
	check(pairs >= 90, "pairs")


func test_skills() -> void:
	var state: IslandState = _state()
	equal([SkillRules.slots_at(1), SkillRules.slots_at(10), SkillRules.slots_at(25), SkillRules.slots_at(40)], [2, 3, 4, 5], "slots")
	equal(SkillRules.unlock_level(4), 25)
	equal(SkillRules.books_for(5), 5)
	var dragon: DragonState = DragonState.new()
	dragon.id = "D"
	dragon.level = 10
	for i: int in 3:
		var skill: DragonState.Skill = DragonState.Skill.new()
		skill.id = "SKL_00%d" % (i + 1)
		skill.slot = i
		dragon.skills.append(skill)
	equal(SkillRules.slots_after(dragon, "SKL_001", 3), PackedStringArray(["SKL_002", "SKL_003", "SKL_001"]), "into a free slot")
	equal(SkillRules.slots_after(dragon, "SKL_001", 1), PackedStringArray(["SKL_001", "SKL_003", ""]), "replaces")
	equal(SkillRules.slots_after(dragon, "SKL_003", 1), PackedStringArray(["SKL_003", "SKL_002", ""]), "swaps")
	equal(SkillRules.slots_after(dragon, "SKL_002", 0), PackedStringArray(["", "SKL_003", ""]), "removes")
	equal(SkillRules.equip_payload(dragon, SkillRules.slots_after(dragon, "SKL_002", 0)), "dragon_id=D&skill_ids=,SKL_003,")
	check(SkillRules.busy(state.dragon("DRG_A1"), 0, true), "a working dragon can't learn")
	check(not SkillRules.busy(state.dragon("DRG_A1"), 0, false), "but it can change slots")
	for item: Catalog.Item in Catalog.p1().items:
		if item.category == "skill_scroll":
			var def: Catalog.Skill = Catalog.p1().skill_of_scroll(item.id)
			check(def != null and I18n.has_key("ui.skills.fx." + def.effect) and I18n.has_key("ui.skills.kind." + def.kind), item.id)
			equal(def.values.size(), SkillRules.max_level(), def.id)


func test_gear() -> void:
	var state: IslandState = _state()
	var def: Catalog.Gear = Catalog.p1().gear("GEA_001")
	equal(GearRules.value(def, 0), 8.0)
	equal(GearRules.value(def, 5), 10.4, "five steps of 6%")
	equal([GearRules.chance(5, 0), GearRules.chance(6, 0), GearRules.chance(6, 1), GearRules.chance(10, 0), GearRules.chance(10, 1), GearRules.chance(10, 3)], [100, 90, 100, 50, 66, 100], "chance and pity")
	var dragon: DragonState = state.dragon("DRG_A4")
	equal(GearRules.worn(state, dragon.id, Catalog.p1().gear("GEA_007").slot).id, "G_2")
	equal(GearRules.preset_payload(state, dragon, 1), "dragon_id=DRG_A4&preset_index=1&gear_ids=G_5,,", "a lost item leaves its slot empty")
	var spare: GearState = GearState.new()
	spare.def_id = "GEA_001"
	spare.enhance = 5
	var on: GearState = GearRules.worn(state, dragon.id, def.slot)
	equal(GearRules.gain(state, dragon.id, on), 0.0, "the worn item changes nothing")
	equal(GearRules.gain(state, "nobody", spare), 10.4, "an empty slot gains all of it")
	on.def_id = "GEA_001"
	on.enhance = 0
	check(is_equal_approx(GearRules.gain(state, dragon.id, spare), 2.4), "against the worn item")
	check(not GearRules.equip_block(state.dragon("DRG_A5"), def).is_empty(), "level 2 has no attack slot")
	for gear: GearState in state.gear:
		check(not DragonGearTab.stat_text(Catalog.p1().gear(gear.def_id), gear.enhance).contains("ui."), gear.def_id)


func test_crafting() -> void:
	var state: IslandState = _state()
	var recipe: Catalog.Recipe = Catalog.p1().recipe("REC_002")
	equal(CraftRules.craftable(recipe, state), 3, "limited by the scarcer input")
	equal(CraftRules.block(recipe, state), "")
	equal(CraftRules.payload(recipe, 2), "recipe_id=REC_002&quantity=2&preview_id=local")
	state.inventory["ITM_011"] = 0
	equal(CraftRules.block(recipe, state), I18n.t("ui.craft.missing"))
	for other: Catalog.Recipe in Catalog.p1().recipes:
		check(not CraftRules.output_name(other).is_empty(), other.id)


func test_bag() -> void:
	var state: IslandState = _state()
	var all: Array[Catalog.Item] = BagRules.owned("all", state)
	equal(all.size(), 13, "every owned item is known")
	equal(all[0].category, "speedup", "speedups first")
	for item: Catalog.Item in Catalog.p1().items:
		check(BagRules.ORDER.has(item.category) and I18n.has_key("ui.bag.cat." + item.category) and I18n.has_key("ui.bag.desc." + item.category), item.id)
		for source: Catalog.ItemSource in item.sources:
			check(I18n.has_key("ui.bag.src." + source.kind), source.kind)
	var five: Catalog.Item = Catalog.p1().item("ITM_003")
	var job: JobState = _job("JOB_1", JobState.Kind.BUILD, NOW + 301)
	state.jobs.append(_job("JOB_2", JobState.Kind.INCUBATE, NOW + 50))
	state.jobs.append(job)
	equal(BagRules.speedup_targets(state, NOW), [job] as Array[JobState], "only construction")
	equal(BagRules.enough(five, job, state, NOW), 2)
	equal(BagRules.use_payload(five, 2, job), "item_id=ITM_003&quantity=2&target_id=JOB_1&preview_id=local")


func test_mail() -> void:
	var state: IslandState = _state()
	state.mail.append(_mail("M_OLD", NOW - 100, -1))
	state.mail.append(_mail("M_NEW", NOW - 10, -1))
	state.mail.append(_mail("M_GONE", NOW - 5, NOW))
	state.mail.append(_mail("M_WAIT", NOW - 200, -1))
	state.mail[3].waiting_reason = "egg_storage_full"
	state.mail.append(_mail("M_DONE", NOW, -1))
	state.mail[4].claimed_at = NOW
	var order: PackedStringArray = []
	var safe: Array[MailState] = []
	for mail: MailState in MailRules.visible("reward", state, NOW):
		order.append(mail.id)
		if MailRules.safe(mail, NOW):
			safe.append(mail)
	equal(order, PackedStringArray(["M_NEW", "M_OLD", "M_WAIT", "M_DONE"]))
	equal(MailRules.claim_all_payload(safe), "entitlement_ids=M_NEW,M_OLD")
	equal(MailRules.unclaimed_count(state, NOW), 3)


func test_codex() -> void:
	var state: IslandState = _state()
	equal(CodexRules.status("DRG_010", state), CodexRules.Status.OWNED)
	equal(CodexRules.count_of("DRG_010", state), 2)
	equal(CodexRules.status("DRG_002", state), CodexRules.Status.OWNED_BEFORE)
	equal(CodexRules.status("DRG_011", state), CodexRules.Status.SEEN)
	equal(CodexRules.status("DRG_030", state), CodexRules.Status.UNKNOWN)
	check(CodexRules.source_open(Catalog.p1().species("DRG_004"), state), "the stage before it was won")
	check(not CodexRules.source_open(Catalog.p1().species("DRG_020"), state), "a far stage stays secret")


func test_roster() -> void:
	var state: IslandState = _state()
	equal(RosterRules.leave_block(state, state.dragon("DRG_A4"), NOW), "ui.reason.roster_rep")
	equal(RosterRules.leave_block(state, state.dragon("DRG_A1"), NOW), "ui.reason.roster_busy")
	var dragon: DragonState = state.dragon("DRG_A2")
	equal(RosterRules.leave_block(state, dragon, NOW), "")
	dragon.last_roster_move_at = NOW - 299
	equal(RosterRules.leave_block(state, dragon, NOW), "ui.reason.roster_cooldown")
	equal(RosterRules.payload(state, dragon, "active", "X"), "dragon_id=DRG_A2&destination=active&expected_revision=%d&swap_dragon_id=X" % state.revision)


func test_release() -> void:
	var state: IslandState = _state()
	equal(RosterRules.release_block(state, state.dragon("DRG_A4")), "ui.release.rep")
	equal(RosterRules.release_block(state, state.dragon("DRG_A1")), "ui.reason.roster_busy")
	var dragon: DragonState = state.dragon("DRG_A2")
	equal(RosterRules.release_block(state, dragon), "")
	# Ví dụ của S32 §2.8: trưởng thành, cấp 20, thời đại III.
	state.account.hq_level = 10
	dragon.age = DragonState.Age.ADULT
	dragon.level = 20
	equal(RosterRules.release_reward(state, dragon), {"food": 1800, "gold": 900})
	state.quests.daily["dragon_release"] = RosterRules.REWARDED_PER_DAY
	equal(RosterRules.release_reward(state, dragon).size(), 0)
	equal(RosterRules.represent_wait(state, NOW), 0)
	state.quests.lifetime["representative_changed_at"] = NOW - 60
	equal(RosterRules.represent_wait(state, NOW), RosterRules.REPRESENT_WAIT - 60)


func test_auto_feed() -> void:
	var state: IslandState = _state()
	equal([state.feed_enabled, state.feed_below, state.feed_to], [true, 25, 75])
	state.buildings.clear()
	equal(FeedRules.reserve(state), 200)
	var store: BuildingState = BuildingState.new()
	store.type_id = "BLD_008"
	store.level = 2
	state.buildings.append(store)
	equal(FeedRules.reserve(state), 470)
	equal([FeedRules.least_to(25), FeedRules.least_to(50)], [50, 55])
	equal(FeedRules.payload(false, 30, 80), "enabled=0&below=30&to=80")


func test_number_text() -> void:
	equal([I18n.duration(45), I18n.duration(300), I18n.duration(330), I18n.duration(7200)], ["45s", "5p", "5p 30s", "2g 0p"])
	equal([I18n.decimal(1.5), I18n.decimal(10.0), I18n.decimal(1.65)], ["1,5", "10", "1,65"])


func _egg(id: String, species: String, rarity: String) -> EggState:
	var egg: EggState = EggState.new()
	egg.id = id
	egg.species_id = species
	egg.rarity = rarity
	return egg


func _job(id: String, kind: JobState.Kind, end_at: int) -> JobState:
	var job: JobState = JobState.new()
	job.id = id
	job.kind = kind
	job.end_at = end_at
	return job


func _mail(id: String, created_at: int, expires_at: int) -> MailState:
	var mail: MailState = MailState.new()
	mail.id = id
	mail.kind = "reward"
	mail.created_at = created_at
	mail.expires_at = expires_at
	mail.rewards.append(Reward.new())
	return mail


func _state() -> IslandState:
	var state: IslandState = IslandCodec.decode_reply(FileAccess.get_file_as_bytes(FIXTURE), 0).state
	var task: DragonState.Task = DragonState.Task.new()
	task.kind = "production"
	task.end_at = NOW + 60
	state.dragon("DRG_A1").task = task
	return state
