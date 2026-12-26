class_name IslandCodec
extends RefCounted
## Giao thức nhị phân của IslandServer (IslandRequest, IslandReply, IslandSnapshotCodec).
## Thứ tự trường phải trùng từng byte với mã C# của máy chủ. Sai thứ tự, thừa byte hoặc hỏng SHA-256 đều trả null.

const REQUEST_MAGIC: int = 0x01435244
const RESPONSE_MAGIC: int = 0x01535244
const SNAPSHOT_MAGIC: int = 0x49565244
const BLOB_LIMIT: int = 16 * 1024 * 1024
const DIGEST: int = 32
const KIND_STATE: int = 1 | 4
const KIND_RECEIPT: int = 2 | 4


static func encode_request(request: CommandRequest) -> PackedByteArray:
	var out: StreamPeerBuffer = StreamPeerBuffer.new()
	out.put_32(REQUEST_MAGIC)
	out.put_64(request.sequence)
	for field: String in [request.id, request.uid, request.endpoint, request.target, request.payload]:
		if field.is_empty():
			out.put_32(-1)
		else:
			var bytes: PackedByteArray = field.to_utf8_buffer()
			out.put_32(bytes.size())
			out.put_data(bytes)
	return out.data_array


static func decode_reply(data: PackedByteArray, start: int = 0) -> IslandReply:
	var r: WireReader = WireReader.new(data, start)
	r.check(r.i32() == RESPONSE_MAGIC)
	var reply: IslandReply = IslandReply.new()
	reply.error = r.text(128)
	if not reply.error.is_empty():
		return reply if r.finished() else null
	reply.now = r.i64()
	reply.saved_at = r.i64()
	reply.last_visit_at = r.i64()
	reply.sequence = r.i64()
	reply.finished_while_away = r.i32()
	reply.grown_while_away = r.i32()
	r.check(reply.now >= 1 and reply.saved_at >= 1 and reply.saved_at <= reply.now and reply.sequence >= 0)
	var state_bytes: PackedByteArray = r.blob(BLOB_LIMIT)
	var receipt_bytes: PackedByteArray = r.blob(BLOB_LIMIT)
	if not r.finished():
		return null
	reply.state = decode_state(state_bytes)
	if reply.state == null:
		return null
	if not receipt_bytes.is_empty():
		reply.receipt = decode_receipt(receipt_bytes)
		if reply.receipt == null:
			return null
	return reply


static func decode_state(data: PackedByteArray) -> IslandState:
	var r: WireReader = _open(data, KIND_STATE)
	if r == null:
		return null
	var state: IslandState = _island(r, data.decode_u8(4))
	return state if r.finished() and not state.account.uid.is_empty() else null


static func decode_receipt(data: PackedByteArray) -> CommandReceipt:
	var r: WireReader = _open(data, KIND_RECEIPT)
	if r == null:
		return null
	var receipt: CommandReceipt = _receipt(r)
	if data.decode_u8(4) == 2:
		receipt.trial_runs = r.i32()
		receipt.trial_wins = r.i32()
		r.check(receipt.trial_runs > 0 and receipt.trial_wins >= 0 and receipt.trial_wins <= receipt.trial_runs)
	return receipt if r.finished() else null


static func _open(data: PackedByteArray, kind: int) -> WireReader:
	var length: int = data.size() - DIGEST
	if length < 6 or data.decode_s32(0) != SNAPSHOT_MAGIC or data.decode_u8(5) != kind:
		return null
	var version: int = data.decode_u8(4)
	if version < 1 or version > (44 if kind == KIND_STATE else 2):
		return null
	var hash: HashingContext = HashingContext.new()
	hash.start(HashingContext.HASH_SHA256)
	hash.update(data.slice(0, length))
	return WireReader.new(data, 6, length) if hash.finish() == data.slice(length) else null


static func _island(r: WireReader, version: int) -> IslandState:
	var s: IslandState = IslandState.new()
	s.revision = r.i64()
	r.check(s.revision >= 0)
	s.session_epoch = r.i64()
	s.active_cap = r.i32()
	s.hatch_slots = r.i32()
	s.codex_claimable = r.i32()
	s.next_event_at = r.i64()
	s.recommended_update = r.flag()
	s.has_tutorial_bush = r.flag()
	if s.has_tutorial_bush:
		var bush_x: int = r.i32()
		s.tutorial_bush = Vector2i(bush_x, r.i32())
	_account(r, s.account)
	s.balances = r.map_i64()
	s.inventory = r.map_i64()
	for i: int in r.count():
		if r.failed:
			return s
		var key: String = r.text()
		s.lineage[key] = _lineage(r)
	for i: int in r.count():
		if r.failed:
			return s
		s.jobs.append(_job(r))
	for i: int in r.count():
		if r.failed:
			return s
		s.buildings.append(_building(r))
	for i: int in r.count():
		if r.failed:
			return s
		s.eggs.append(_egg(r))
	for i: int in r.count():
		if r.failed:
			return s
		s.dragons.append(_dragon(r, version))
	for i: int in r.count():
		if r.failed:
			return s
		s.preserved.append(_dragon(r, version))
	for i: int in r.count():
		if r.failed:
			return s
		s.mail.append(_mail(r))
	for i: int in r.count():
		if r.failed:
			return s
		s.gear.append(_gear(r))
	s.codex_species = r.string_set()
	s.codex_seen = r.string_set()
	s.seen_items = r.string_set()
	s.quests.lifetime = r.map_i64()
	s.quests.daily = r.map_i64()
	s.quests.weekly = r.map_i64()
	s.quests.claimed = r.map_i64()
	s.quests.day_id = r.i64()
	s.quests.week_id = r.i64()
	s.pve.first_wins = r.string_set()
	s.pve.repeat_used = r.i32()
	s.pve.repeat_day = r.i64()
	s.pve.last_stage = r.text()
	s.pve.last_lineup = r.strings()
	s.pve.tactics = r.text()
	r.check(s.pve.last_lineup.size() == PveProgress.TEAM_MAX)
	if version == 1:
		return s
	var has_history: bool = r.flag()
	s.pve.history_omitted = not has_history
	if has_history:
		for i: int in r.count(BattleRecord.LIMIT):
			if r.failed:
				return s
			var record: BattleRecord = BattleRecord.new()
			record.sequence = r.i64()
			record.played_at = r.i64()
			record.tactics = r.text()
			record.outcome = _battle(r)
			s.pve.history.append(record)
	if version >= 3:
		_world(r, s, has_history, version)
	if version >= 4:
		_core(r, s, has_history)
	if version >= 5:
		_research(r, s)
	if version >= 6:
		_builds(r, s)
	if version >= 7:
		_specs(r, s)
	if version >= 8:
		_work(r, s, s.work_posts)
	if version >= 9:
		_work(r, s, s.work_projects)
	if version >= 10:
		s.feed_enabled = r.flag()
		s.feed_below = r.i32()
		s.feed_to = r.i32()
	if version >= 11:
		_wild(r, s)
	if version >= 12:
		_roads(r, s)
	if version >= 13:
		s.work_crews = r.map_i32()
	if version >= 14:
		s.land_step = r.i32()
		s.land_ends_at = r.i64()
		r.check(s.land_step >= 0 and s.land_step < Catalog.p1().land_steps.size())
	if version >= 15:
		for i: int in r.count():
			if r.failed:
				break
			var building: String = r.text()
			var pause: WorkPause = WorkPause.new()
			pause.at = r.i64()
			pause.left = r.i64()
			s.work_pauses[building] = pause
	if version >= 16:
		_decor(r, s)
	if version >= 17:
		s.genome_enabled = r.flag()
		for i: int in r.count():
			if r.failed:
				break
			var dragon: String = r.text()
			var study: GeneRules.Study = GeneRules.Study.new()
			study.gene = r.text()
			study.end_at = r.i64()
			s.gene_studies[dragon] = study
	if version >= 18:
		s.story_enabled = r.flag()
	if version >= 19:
		_evolution(r, s)
	if version >= 20:
		for i: int in r.count():
			if r.failed:
				break
			s.evolution_queue.append(_evolving(r))
		for i: int in r.count():
			if r.failed:
				break
			var done: EvolutionRules.Running = _evolving(r)
			r.check(s.dragon(done.dragon) != null)
			s.evolution_ready.append(done)
	if version >= 21:
		s.achievements_enabled = r.flag()
	if version >= 22:
		s.events_enabled = r.flag()
	if version >= 23:
		s.forge_enabled = r.flag()
		for i: int in r.count():
			if r.failed:
				break
			var gear: String = r.text()
			var make: ForgeRules.Make = ForgeRules.Make.new()
			for line: int in r.count():
				if r.failed:
					break
				var stat: String = r.text()
				make.lines[stat] = r.i32()
			make.gems = r.strings()
			r.check(s.gear_by_id(gear) != null)
			s.gear_makes[gear] = make
	if version >= 24:
		s.scrolls_enabled = r.flag()
	if version >= 25:
		s.more_weekly = r.flag()
	if version >= 26:
		for i: int in r.count():
			if r.failed:
				break
			var young: DragonState = s.any_dragon(r.text())
			r.i32() # đã rút bao nhiêu, máy chủ tự tính phần còn dùng được
			var grows_at: int = r.i64()
			var cut: int = r.i32()
			r.check(young != null)
			if young != null:
				young.grows_at = grows_at
				young.catalyst_cut = cut
	if version >= 27:
		_festival(r, s.festival, version)
	if version >= 31:
		_layouts(r, s)
	if version >= 32:
		s.codex_forms = r.string_set()
	if version >= 33:
		s.favorites = r.string_set()
	if version >= 35:
		s.mastery_enabled = r.flag()
		for i: int in r.count():
			if r.failed:
				break
			var id: String = r.text()
			s.mastery[id] = r.i32()
			r.check(s.any_dragon(id) != null)
	if version >= 36:
		s.statuses_enabled = r.flag()
	if version >= 37:
		s.second_forms_enabled = r.flag()
	if version >= 38:
		_history(r, s)
	if version >= 39:
		s.skill_sets_enabled = r.flag()
		for i: int in r.count():
			if r.failed:
				break
			var key: String = r.text()
			s.skill_sets[key] = r.strings()
			r.check(SkillSetRules.NAMES.has(key.get_slice("/", 0)) and s.any_dragon(key.get_slice("/", 1)) != null)
	if version >= 40:
		_memories(r, s)
	if version >= 41:
		_turns(r, s)
	if version >= 42:
		s.third_forms_enabled = r.flag()
		for id: String in r.string_set():
			s.heirs[id] = true
			r.check(s.any_dragon(id) != null)
	if version >= 43:
		s.form_gifts_enabled = r.flag()
	if version >= 44:
		s.branches_enabled = r.flag()
		for i: int in r.count():
			if r.failed:
				break
			var dragon: DragonState = s.any_dragon(r.text())
			var tries: PackedInt64Array = [r.i32(), r.i32(), r.i64()]
			r.check(dragon != null)
			if dragon != null:
				dragon.extra_tries = tries[0]
				dragon.switches = tries[1]
				dragon.next_switch_at = tries[2]
	return s


## Hướng của trang trí. Hướng ghi trong các bố cục chưa dùng thì chỉ máy chủ cần tới.
static func _turns(r: WireReader, s: IslandState) -> void:
	var turns: Dictionary[String, int] = r.map_i32()
	for id: String in turns:
		var piece: Decoration = s.decor.get(id)
		r.check(piece != null)
		if piece != null:
			piece.turn = turns[id]
	for slot: int in s.layout_plans.size():
		r.map_i32()


static func _memories(r: WireReader, s: IslandState) -> void:
	s.memories_enabled = r.flag()
	for i: int in r.count():
		if r.failed:
			return
		var moment: DragonMoment = DragonMoment.new()
		moment.at = r.i64()
		moment.dragon_id = r.text()
		moment.kind = r.text()
		moment.subject = r.text()
		moment.count = r.i32()
		r.check(MemoryRules.KINDS.has(moment.kind))
		s.memories.append(moment)
	for i: int in r.count():
		if r.failed:
			return
		var id: String = r.text()
		s.battles_won[id] = r.i32()


static func _history(r: WireReader, s: IslandState) -> void:
	s.history_enabled = r.flag()
	for i: int in r.count():
		if r.failed:
			return
		var item: RefundRecord = RefundRecord.new()
		item.at = r.i64()
		item.kind = r.text()
		item.subject = r.text()
		item.level = r.i32()
		item.amounts = r.map_i64()
		r.check(HistoryRules.GROUPS.has(item.kind))
		s.history.append(item)


static func _layouts(r: WireReader, s: IslandState) -> void:
	s.layouts_enabled = r.flag()
	s.layout_active = r.i32()
	s.layout_switched_at = r.i64()
	for i: int in r.count():
		if r.failed:
			return
		var slot: int = r.text().to_int()
		var plan: LayoutRules.Plan = LayoutRules.Plan.new()
		var cells: Dictionary[String, int] = r.map_i32()
		for id: String in cells:
			plan.buildings[id] = Vector2i(cells[id] / Catalog.ISLAND_SIZE, cells[id] % Catalog.ISLAND_SIZE)
		var road: PackedByteArray = Marshalls.base64_to_raw(r.text())
		r.check(slot >= 1 and slot <= LayoutRules.count() and slot != s.layout_active and road.size() % 3 == 0)
		if r.failed:
			return
		for at: int in range(0, road.size(), 3):
			plan.roads[Vector2i(road[at], road[at + 1])] = road[at + 2]
		for j: int in r.count():
			var corner: PackedStringArray = r.text().split(":")
			var type_id: String = r.text()
			r.check(corner.size() == 2 and Catalog.p1().decoration(type_id) != null)
			if r.failed:
				return
			plan.decor[Vector2i(corner[0].to_int(), corner[1].to_int())] = type_id
		s.layout_plans[slot] = plan


static func _festival(r: WireReader, f: FestivalRules.Book, version: int) -> void:
	f.enabled = r.flag()
	f.week = r.i64()
	f.days = r.i32()
	f.claimed = r.i32()
	f.owned = r.string_list()
	for slot: String in FestivalRules.SLOTS:
		f.worn[slot] = r.text() if slot != "outfit" or version >= 29 else ""
	if version >= 28:
		f.holiday = r.text()
		f.holiday_days = r.i32()
		f.holiday_claimed = r.flag()
		r.i64() # ngày chơi gần nhất, chỉ máy chủ cần
		f.return_day = r.i64()
		f.return_days = r.i32()
		f.return_claimed = r.i32()
		f.return_rewards = r.strings()
	f.rewards = r.strings()
	if version >= 28:
		f.holiday_rewards = r.strings()


static func _evolving(r: WireReader) -> EvolutionRules.Running:
	var item: EvolutionRules.Running = EvolutionRules.Running.new()
	item.dragon = r.text()
	item.node = r.text()
	r.check(Catalog.p1().evolution(item.node) != null)
	return item


static func _evolution(r: WireReader, s: IslandState) -> void:
	s.evolution_enabled = r.flag()
	var running: EvolutionRules.Running = EvolutionRules.Running.new()
	running.dragon = r.text()
	running.node = r.text()
	running.end_at = r.i64()
	if not running.dragon.is_empty():
		s.evolution = running
		r.check(s.dragon(running.dragon) != null and Catalog.p1().evolution(running.node) != null)
	for i: int in r.count():
		if r.failed:
			break
		var dragon: DragonState = s.any_dragon(r.text())
		var form: String = r.text()
		r.check(dragon != null and Catalog.p1().evolution(form) != null)
		if dragon != null:
			dragon.form = form


static func _account(r: WireReader, a: AccountState) -> void:
	a.uid = r.text()
	a.created_at = r.i64()
	a.region = r.text()
	a.leader_name = r.text()
	a.leader_model = r.text()
	a.leader_level = r.i32()
	a.leader_exp = r.i64()
	a.leader_next_xp = r.optional_i64()
	a.hq_level = r.i32()
	a.builders_owned = r.i32()
	a.tutorial_done = r.flag()
	a.tutorial_flags = r.string_set()
	a.titles_owned = r.string_set()
	a.equipped_title = r.text()
	a.representative_dragon_id = r.text()
	a.linked_provider = r.text()
	a.linked_email = r.text()


static func _lineage(r: WireReader) -> LineageNode:
	var n: LineageNode = LineageNode.new()
	n.id = r.text()
	n.species_id = r.text()
	n.element = r.text()
	n.name = r.text()
	n.released = r.flag()
	n.parent_ids = r.strings()
	return n


static func _job(r: WireReader) -> JobState:
	var j: JobState = JobState.new()
	j.id = r.text()
	var kind: int = r.i32()
	r.check(kind >= 0 and kind <= JobState.Kind.BREED)
	j.kind = kind as JobState.Kind
	j.target_id = r.text()
	j.building_name = r.text2()
	j.target_level = r.i32()
	j.egg_id = r.text()
	j.species_id = r.text()
	j.rarity = r.text()
	j.parent_ids = r.strings()
	j.start_at = r.i64()
	j.end_at = r.i64()
	if r.flag():
		for i: int in r.count():
			if r.failed:
				break
			var resource: String = r.text()
			j.cost[resource] = r.i64()
	return j


static func _building(r: WireReader) -> BuildingState:
	var b: BuildingState = BuildingState.new()
	b.id = r.text()
	b.type_id = r.text()
	b.level = r.i32()
	b.step = r.i32()
	b.x = r.i32()
	b.y = r.i32()
	b.rotation = r.i32()
	b.rate_per_hour_milli = r.i64()
	b.buffer_cap = r.i64()
	b.last_settled_at = r.i64()
	b.carry_milli = r.i64()
	return b


static func _egg(r: WireReader) -> EggState:
	var e: EggState = EggState.new()
	e.id = r.text()
	e.species_id = r.text()
	e.rarity = r.text()
	e.source = r.text()
	e.received_at = r.i64()
	e.parent_ids = r.strings()
	e.hatch_seconds = r.i32()
	return e


static func _dragon(r: WireReader, version: int = 1) -> DragonState:
	var d: DragonState = DragonState.new()
	d.id = r.text()
	d.species_id = r.text()
	d.species_name = r.text2()
	d.nickname = r.text()
	d.rarity = r.text()
	d.level = r.i32()
	d.xp = r.i64()
	d.next_xp = r.optional_i64()
	d.age = _age(r)
	d.element = r.text()
	d.secondary_elements = r.strings()
	d.satiety = r.i32()
	d.energy = r.i32()
	d.health = r.i32()
	if r.flag():
		d.task = DragonState.Task.new()
		d.task.kind = r.text()
		d.task.building_id = r.text()
		d.task.building_name = r.text2()
		d.task.end_at = r.i64()
	d.evolving = r.flag()
	if r.flag():
		d.stats = DragonState.Stats.new()
		d.stats.hp = r.i64()
		d.stats.atk = r.i64()
		d.stats.def = r.i64()
		d.stats.spd = r.i64()
		d.stats.crit = r.f64()
		d.stats.res = r.f64()
		if version >= 34:
			for part: Dictionary[String, int] in [d.stats.body, d.stats.gear] as Array[Dictionary]:
				for stat: String in StatRules.SPLIT:
					part[stat] = r.i64()
	d.born_at = r.i64()
	d.parent_ids = r.strings()
	d.breed_ready_at = r.i64()
	if r.flag():
		# Đồng hồ lớn lên của máy chủ; client chỉ hiển thị tuổi đã chốt nên bỏ qua phần dư.
		r.i64()
		r.i32()
		r.flag()
		r.flag()
		r.i32()
		r.i32()
		r.i32()
	for i: int in r.count():
		if r.failed:
			return d
		var skill: DragonState.Skill = DragonState.Skill.new()
		skill.id = r.text()
		skill.level = r.i32()
		skill.slot = r.i32()
		skill.innate = r.flag()
		d.skills.append(skill)
	d.known_genes = r.map_text()
	for i: int in r.count():
		if r.failed:
			return d
		var stat: DragonState.ElementStat = DragonState.ElementStat.new()
		stat.element = r.text()
		stat.affinity = r.i32()
		stat.mastery = r.i32()
		d.element_stats.append(stat)
	for i: int in 3:
		var preset: PackedStringArray = r.strings()
		r.check(preset.size() == 3)
		d.gear_presets.append(preset)
	d.active_preset = r.i32()
	d.last_roster_move_at = r.i64()
	return d


static func _age(r: WireReader) -> DragonState.Age:
	var age: int = r.i32()
	r.check(age >= 0 and age <= DragonState.Age.ADULT)
	return age as DragonState.Age


static func _mail(r: WireReader) -> MailState:
	var m: MailState = MailState.new()
	m.id = r.text()
	m.kind = r.text()
	m.title = r.text2()
	m.body = r.text2()
	m.created_at = r.i64()
	m.expires_at = r.optional_i64()
	m.read_at = r.optional_i64()
	m.claimed_at = r.optional_i64()
	m.waiting_reason = r.text()
	m.needs_choice = r.flag()
	m.rewards = _rewards(r)
	return m


static func _gear(r: WireReader) -> GearState:
	var g: GearState = GearState.new()
	g.id = r.text()
	g.def_id = r.text()
	g.enhance = r.i32()
	g.fails = r.i32()
	g.dragon_id = r.text()
	return g


static func _rewards(r: WireReader) -> Array[Reward]:
	var out: Array[Reward] = []
	if not r.flag():
		return out
	for i: int in r.count():
		if r.failed:
			break
		var reward: Reward = Reward.new()
		var kind: int = r.i32()
		r.check(kind >= 0 and kind <= Reward.Kind.EGG)
		reward.kind = kind as Reward.Kind
		reward.id = r.text()
		reward.qty = r.i64()
		out.append(reward)
	return out


static func _battle(r: WireReader) -> BattleState:
	var b: BattleState = BattleState.new()
	b.stage_id = r.text()
	b.win = r.flag()
	b.first_win = r.flag()
	b.seconds = r.i32()
	b.rewards = _rewards(r)
	b.xp = r.i32()
	b.team = r.string_list()
	if r.flag():
		for i: int in r.count():
			if r.failed:
				return b
			var key: String = r.text()
			var portrait: BattleState.Portrait = BattleState.Portrait.new()
			portrait.species_id = r.text()
			portrait.element = r.text()
			portrait.name = r.text2()
			portrait.age = _age(r)
			portrait.slot = r.i32()
			portrait.traits = r.map_text()
			b.portraits[key] = portrait
	for i: int in r.count():
		if r.failed:
			return b
		b.enemy_maxima.append(r.i32())
	for i: int in r.count():
		if r.failed:
			return b
		var id: String = r.text()
		var progress: BattleState.DragonProgress = BattleState.DragonProgress.new()
		progress.level_before = r.i32()
		progress.level_after = r.i32()
		progress.xp = r.i32()
		b.progress[id] = progress
	for i: int in r.count():
		if r.failed:
			return b
		var event: BattleState.Event = BattleState.Event.new()
		event.tick = r.i32()
		event.enemy_index = r.i32()
		event.enemy_actor_index = r.i32()
		event.skill_id = r.text()
		event.actor = r.text()
		event.target = r.text()
		event.amount = r.i32()
		event.crit = r.flag()
		event.counter = r.flag()
		event.heal = r.flag()
		event.defeat = r.flag()
		event.cast = r.flag()
		b.events.append(event)
	b.enemy_id = r.text()
	b.enemy_hp_max = r.i32()
	b.hp_max = r.map_i32()
	b.timeout = r.flag()
	return b


## Đảo từng chạy thử tính năng ngoài P1 vẫn mang dữ liệu cũ. Đọc qua cho đúng khung, không đưa vào model.
static func _world(r: WireReader, s: IslandState, has_history: bool, version: int) -> void:
	var w: WorldState = s.world
	w.enabled = r.flag()
	w.discovered = r.string_set()
	w.remaining = r.map_i64()
	w.respawn_at = r.map_i64()
	for ids: Array in [w.discovered.keys(), w.remaining.keys(), w.respawn_at.keys()]:
		for id: String in ids:
			r.check(WorldCatalog.p2().poi(id) != null)
	if version >= 30:
		w.cleared = r.string_set()
	if r.flag():
		w.preview = _flight(r, false, version)
	if r.flag():
		w.last_return = _flight(r, has_history, version)
	for i: int in r.count(WorldState.MISSION_LIMIT):
		if r.failed:
			return
		w.missions.append(_flight(r, false, version))


static func _flight(r: WireReader, has_battle: bool, version: int) -> WorldState.Flight:
	var f: WorldState.Flight = WorldState.Flight.new()
	f.id = r.text()
	f.poi_id = r.text()
	f.resource = r.text()
	f.stage_id = r.text()
	f.dragon_ids = r.strings()
	f.path = r.strings()
	f.start_at = r.i64()
	f.arrive_at = r.i64()
	f.return_at = r.i64()
	f.home_at = r.i64()
	f.energy_cost = r.i32()
	f.rate_tenths = r.i32()
	f.cargo = r.i64()
	f.arrived = r.flag()
	f.loaded = r.flag()
	if has_battle and r.flag():
		f.battle = _battle(r)
	if version >= 30:
		f.gift_id = r.text()
		f.gift = r.i32()
	f.won = r.flag()
	r.check(not f.dragon_ids.is_empty() and f.path.size() > 1 and f.path[-1] == f.poi_id)
	for id: String in f.path:
		r.check(WorldCatalog.p2().poi(id) != null)
	return f


static func _builds(r: WireReader, s: IslandState) -> void:
	for i: int in r.count(BuildRules.QUEUE_MAX):
		if r.failed:
			return
		var order: BuildOrder = BuildOrder.new()
		order.building_id = r.text()
		order.level = r.i32()
		r.i32() # Step: mọi cấp trong GameData đều có một bậc
		if r.flag():
			for j: int in r.count():
				var resource: String = r.text()
				order.cost[resource] = r.i64()
		r.check(s.building(order.building_id) != null)
		s.build_orders.append(order)


static func _specs(r: WireReader, s: IslandState) -> void:
	for i: int in r.count():
		if r.failed:
			return
		var id: String = r.text()
		var item: BuildingSpec = BuildingSpec.new()
		item.id = r.text()
		item.next_id = r.text()
		item.start_at = r.i64()
		item.end_at = r.i64()
		if r.flag():
			for j: int in r.count():
				var resource: String = r.text()
				item.cost[resource] = r.i64()
		r.check(s.building(id) != null and ResearchCatalog.p2().specialization(item.id) != null)
		r.check(item.next_id.is_empty() or ResearchCatalog.p2().specialization(item.next_id) != null)
		s.specs[id] = item


static func _work(r: WireReader, s: IslandState, posts: Dictionary[String, WorkPost]) -> void:
	for i: int in r.count():
		if r.failed:
			return
		var id: String = r.text()
		var post: WorkPost = WorkPost.new()
		post.dragon_id = r.text()
		post.bonus = r.i32()
		r.check(s.building(id) != null and (post.dragon_id.is_empty() or s.dragon(post.dragon_id) != null))
		posts[id] = post


static func _wild(r: WireReader, s: IslandState) -> void:
	r.i64()
	r.i64()
	r.i32()
	for i: int in r.count():
		if r.failed:
			return
		var obstacle: ObstacleState = ObstacleState.new()
		obstacle.id = r.text()
		obstacle.type_id = r.text()
		obstacle.cell.x = r.i32()
		obstacle.cell.y = r.i32()
		obstacle.clear_at = r.i64()
		obstacle.reward = r.i64()
		r.check(Catalog.p1().obstacle(obstacle.type_id) != null)
		s.wild[obstacle.id] = obstacle


static func _roads(r: WireReader, s: IslandState) -> void:
	var tiles: Dictionary[String, int] = r.map_i32()
	for key: String in tiles:
		var parts: PackedStringArray = key.split(":")
		r.check(parts.size() == 2 and tiles[key] >= 1 and tiles[key] <= Catalog.p1().road_prices.size())
		if r.failed:
			return
		s.roads[Vector2i(parts[0].to_int(), parts[1].to_int())] = tiles[key]
	for era: int in Catalog.p1().road_prices.size():
		s.roads_kept += r.i32()


static func _decor(r: WireReader, s: IslandState) -> void:
	s.decor_enabled = r.flag()
	r.i32()
	for i: int in r.count():
		if r.failed:
			return
		var item: Decoration = Decoration.new()
		item.id = r.text()
		item.type_id = r.text()
		item.cell.x = r.i32()
		item.cell.y = r.i32()
		r.check(Catalog.p1().decoration(item.type_id) != null)
		s.decor[item.id] = item
	s.decor_kept = r.map_i32()


static func _research(r: WireReader, s: IslandState) -> void:
	s.research.enabled = r.flag()
	s.research.levels = r.map_i32()
	for i: int in r.count(ResearchRules.SLOT_LIMIT):
		if r.failed:
			return
		var slot: ResearchState.Slot = ResearchState.Slot.new()
		slot.tech_id = r.text()
		slot.level = r.i32()
		slot.start_at = r.i64()
		slot.end_at = r.i64()
		slot.queued_id = r.text()
		slot.queued_level = r.i32()
		r.check(_known(slot.tech_id, slot.level) and _known(slot.queued_id, slot.queued_level))
		s.research.used_slots.append(slot)
	for id: String in s.research.levels:
		r.check(not id.is_empty() and _known(id, s.research.levels[id]))


static func _known(id: String, level: int) -> bool:
	if id.is_empty():
		return level == 0
	var tech: ResearchCatalog.Tech = ResearchCatalog.p2().tech(id)
	return tech != null and level >= 1 and level <= tech.levels.size()


static func _core(r: WireReader, s: IslandState, has_history: bool) -> void:
	var c: CoreState = s.core
	c.enabled = r.flag()
	c.tended = r.i32()
	c.defended = r.i32()
	c.sheltered = r.i32()
	c.missed = r.i32()
	c.tend_ends_at = r.i64()
	c.storm_at = r.i64()
	c.ends_at = r.i64()
	c.next_at = r.i64()
	c.tender_id = r.text()
	c.stage_id = r.text()
	r.flag() # StormLive, client tự suy ra từ giờ
	c.last_id = r.text()
	r.i64() # LastAt
	c.last_result = r.text()
	r.check(c.last_result in ["", "won", "lost", "sheltered", "missed"])
	if has_history and r.flag():
		c.last_battle = _battle(r)


static func _receipt(r: WireReader) -> CommandReceipt:
	var c: CommandReceipt = CommandReceipt.new()
	c.request_id = r.text()
	c.accepted = r.flag()
	c.error_code = r.text()
	c.settled_at = r.i64()
	c.pending = r.flag()
	c.retry_after_ms = r.i64()
	c.battle_id = r.text()
	r.i64() # session_epoch
	c.balance_delta = r.map_i64()
	c.satiety_after = r.map_i32()
	c.buildings_collected = r.i32()
	r.map_i64() # collected_milli
	r.text() # collected_resource
	r.i64() # collected_amount
	if r.flag():
		c.started_job = _job(r)
	if r.flag():
		c.new_building = _building(r)
	r.text() # removed_building
	c.quest_claim_key = r.text()
	c.quest_rewards = _rewards(r)
	c.item_delta = r.map_i64()
	c.leader_xp = r.i64()
	for i: int in r.count():
		if r.failed:
			return c
		c.new_eggs.append(_egg(r))
	r.text() # egg_consumed
	r.text() # claimed_job_id
	if r.flag():
		c.new_dragon = _dragon(r)
	c.hatch_preserved = r.flag()
	c.codex_first = r.flag()
	c.roster_dragon = r.text()
	c.roster_destination = r.text()
	r.text() # roster_swap_dragon
	r.strings() # breed_parents
	r.map_i64() # breed_ready_at
	r.text() # skill_dragon_id
	c.skill_learned = r.text()
	c.skill_upgraded = r.text()
	r.strings() # skill_slots
	c.skill_level = r.i32()
	r.map_i64() # job_end_at
	r.text() # ticket_id
	c.mail_claimed = r.string_list()
	c.mail_skipped = r.i32()
	r.map_i64() # progress_delta
	if r.flag():
		c.battle = _battle(r)
	r.text() # tactics
	c.dragon_xp = r.map_i64()
	r.map_text() # gear_owner
	r.text() # gear_preset_dragon
	r.i32() # gear_preset_index
	r.strings() # gear_preset_ids
	c.gear_enhanced = r.text()
	c.gear_enhance_ok = r.flag()
	c.gear_level = r.i32()
	r.i32() # gear_fails
	c.craft_recipe = r.text()
	c.craft_qty = r.i32()
	for i: int in r.count():
		if r.failed:
			return c
		_gear(r) # new_gear
	r.text() # linked_provider
	r.text() # linked_email
	r.text() # leader_created_name
	r.text() # leader_created_model
	c.tutorial_event = r.text()
	c.tutorial_completed = r.flag()
	r.flag() # tutorial_bush_cleared
	c.level_up_dragon = r.text()
	r.string_list() # journey_events
	r.i32() # builders_owned_set
	c.level_up_to = r.i32()
	return c
