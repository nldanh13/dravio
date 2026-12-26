extends Node
## Chạy qua tools/check-live.mjs. Lượt `play` chơi hết hướng dẫn bằng đúng các lệnh client dùng; lượt `return` mở lại đảo đã lưu,
## lượt `grow` thu hoạch, nâng dần tới khi có Học viện và cho rồng đi dò đường.

const LIMIT_SECONDS: float = 90.0

var _failed: bool = false
var _rejected: String = ""


func _ready() -> void:
	# Lượt lệnh mạng không đo âm thanh. Tạm dừng riêng AudioManager để lệnh
	# cuối (nâng nhà hoặc bị từ chối) không khởi chạy tiếng mới ngay lúc thoát.
	AudioManager.notification(NOTIFICATION_APPLICATION_PAUSED)
	get_tree().create_timer(LIMIT_SECONDS).timeout.connect(_timeout)
	Session.command_rejected.connect(_on_rejected)
	var config: ServerConfig = ServerConfig.load_config()
	if not config.ready():
		_fail("Missing WINGS_REALTIME_URL or WINGS_REALTIME_TOKEN")
	else:
		PendingStore.new().clear()
		Session.start(config)
		await _until_online()
		if _failed:
			Session.stop()
			get_tree().quit(1)
			return
		var p1: bool = OS.get_cmdline_user_args().has("p1")
		if p1:
			var state: IslandState = Session.state
			_check(not (state.research.enabled or state.world.enabled or state.core.enabled
				or state.decor_enabled or state.genome_enabled or state.story_enabled
				or state.evolution_enabled or state.second_forms_enabled or state.third_forms_enabled or state.form_gifts_enabled or state.branches_enabled or state.achievements_enabled
				or state.events_enabled or state.forge_enabled or state.scrolls_enabled
				or state.more_weekly or state.festival.enabled or state.layouts_enabled or state.mastery_enabled
				or state.statuses_enabled or state.history_enabled or state.skill_sets_enabled or state.memories_enabled), "P1 has no optional features")
		if OS.get_cmdline_user_args().has("return"):
			_check_return()
		elif OS.get_cmdline_user_args().has("rough"):
			await _rough()
		elif OS.get_cmdline_user_args().has("settle"):
			await _settle_down()
		elif OS.get_cmdline_user_args().has("grow"):
			await _grow()
		else:
			await _play()
		if p1 and not _failed:
			# Kiểm tra cả dữ liệu rồng sau khi nở và khi mở lại, kể cả khi chỉ lộ một gen.
			for dragon: DragonState in Session.state.dragons:
				for gene: String in TemperRules.GENES:
					_check(not dragon.known_genes.has(gene), "P1 dragon has no " + gene + " gene")
	Session.stop()
	if not _failed:
		print("live_session: OK")
	get_tree().quit(1 if _failed else 0)


func _play() -> void:
	_check(not Session.state.account.tutorial_done, "A new island starts in the tutorial")
	var seen: PackedStringArray = []
	while not _failed and not Session.state.account.tutorial_done:
		var step: TutorialFlow.Step = TutorialFlow.current(Session.state)
		if step == null or seen.has(step.id):
			_fail("Tutorial is stuck after " + ", ".join(seen))
			return
		seen.append(step.id)
		if step.id == "TUT_006":
			while Session.state.hatch_job().seconds_left(Session.server_now()) > 0:
				await get_tree().create_timer(0.25).timeout
		var payload: String = "template=f&name=Mộc Lan" if step.id == "TUT_003" else TutorialFlow.payload(step, Session.state)
		await _command(step.endpoint, TutorialFlow.command_target(step), payload)
	_check(seen.size() == 10, "Ten interactive steps, got %d" % seen.size())
	_check(Session.state.dragons.size() == 1, "One dragon after the tutorial")
	await _build_and_claim()
	await _stale_revision()


## Đảo đổi đúng lúc bấm thì client tự gửi lại một lần, nên câu từ chối là lý do thật chứ không phải "dữ liệu đã cập nhật".
func _stale_revision() -> void:
	var state: IslandState = Session.state
	var before: int = Session._sequence
	_rejected = ""
	Session.send(RosterRules.MOVE, state.dragons[0].id, Session.with_revision(RosterRules.payload(state, state.dragons[0], "preserved"), 1))
	while _rejected.is_empty() and Session.link == Session.Link.ONLINE:
		await get_tree().process_frame
	_check(_rejected != "VERSION_MISMATCH" and Session._sequence > before, "A stale command is sent again once, got " + _rejected)
	_rejected = ""


func _build_and_claim() -> void:
	var lumber: Catalog.Building = null
	for def: Catalog.Building in Catalog.p1().buildings:
		if BuildRules.build_error(def, Session.state).is_empty():
			lumber = def
			break
	_check(lumber != null, "Something can be built after the tutorial")
	if lumber == null:
		return
	var hq: BuildingState = Session.state.building_of_type(IslandState.HQ)
	var cell: Vector2i = BuildRules.nearest_free(lumber.footprint, Vector2i(hq.x, hq.y), Session.state)
	var before: int = Session.state.buildings.size() + Session.state.jobs.size()
	await _command(BuildRules.BUILD, "", BuildRules.build_payload(lumber, cell))
	_check(Session.state.buildings.size() + Session.state.jobs.size() > before, "Building was placed")
	for tab: String in ["main", "daily"]:
		for quest: Catalog.Quest in QuestRules.claimable(tab, Session.state):
			for reward: Reward in quest.rewards:
				if reward.kind == Reward.Kind.RESOURCE and reward.id == "gold" and reward.qty > 0:
					await _claim_with_lost_reply(quest, reward.qty)
					return
	_fail("No quest with gold was claimable after the tutorial")


## Lệnh bị từ chối cũng tăng số thứ tự. Phải đối chiếu cả biên nhận và vàng thực nhận.
func _claim_with_lost_reply(quest: Catalog.Quest, gold: int) -> void:
	_rejected = ""
	var sequence: int = Session._sequence
	var before: int = Session.state.balance("gold")
	var uid: String = Session.state.account.uid
	var key: String = QuestRules.claim_key(quest, Session.state.quests)
	var receipts: Array[CommandReceipt] = []
	var collect: Callable = func(receipt: CommandReceipt) -> void: receipts.append(receipt)
	if not Session.send(QuestRules.CLAIM, quest.id, QuestRules.payload(quest, Session.state.quests)):
		_fail("Could not send claim " + key)
		return
	var request_id: String = Session._write.id
	# Máy chủ đã xử lý xong, nhưng không đưa phản hồi đầu tiên cho Session.
	# Ngắt trước khi đọc gói tin có thể chỉ thử gửi lại lệnh chưa tới máy chủ.
	Session._socket.replied.disconnect(Session._on_replied)
	var dropped: IslandReply = await Session._socket.replied
	Session._socket.replied.connect(Session._on_replied)
	if dropped.receipt == null or not dropped.receipt.accepted or dropped.receipt.request_id != request_id:
		_fail("Expected an accepted claim before dropping the first reply")
		return
	Session.receipt_received.connect(collect)
	Session._socket.close()
	_check(Session.link != Session.Link.ONLINE and FileAccess.file_exists(PendingStore.PATH), "Disconnected with a pending claim")
	await _until_online()
	Session.receipt_received.disconnect(collect)
	if _failed:
		return
	_check(_rejected.is_empty(), "Interrupted claim accepted " + _rejected)
	_check(Session.state.account.uid == uid and dropped.sequence == sequence + 1
		and Session._sequence == dropped.sequence, "Same island and one new sequence")
	_check(receipts.size() == 1 and receipts[0].request_id == request_id and receipts[0].quest_claim_key == key
		and not receipts[0].pending and receipts[0].settled_at == dropped.receipt.settled_at, "One final receipt for " + key)
	_check(Session.state.quests.claimed.has(key), "Claimed " + key)
	_check(Session.state.balance("gold") == before + gold, "Received exactly %d gold once" % gold)
	_check(not FileAccess.file_exists(PendingStore.PATH), "Nothing is left pending")


## Đặt tên rồng nhiều lần qua đường truyền chập chờn. Người chơi không phải bấm gì để nối lại, và lệnh nào cũng được làm đúng một lần.
func _rough() -> void:
	var id: String = Session.state.dragons[0].id
	var first: int = Session._sequence
	var slowest: int = 0
	var uid := Session.state.account.uid
	var losses: Array[String] = []
	var remember := func(link: int, code: String) -> void:
		if link == Session.Link.RECONNECTING:
			losses.append(code)
	Session.link_changed.connect(remember)
	const TIMES: int = 12
	for i: int in TIMES:
		var before: int = Time.get_ticks_msec()
		var wanted: String = "Lá %d" % i
		await _command(WorkRules.RENAME, id, "name=" + wanted)
		while not _failed and Session.link != Session.Link.ONLINE:
			if Session.link == Session.Link.BLOCKED:
				_fail("The player has to reconnect by hand: " + Session.link_code)
			await get_tree().process_frame
		if _failed:
			break
		slowest = maxi(slowest, Time.get_ticks_msec() - before)
		_check(Session.state.dragon(id).nickname == wanted, "Name %d arrived" % i)
	Session.link_changed.disconnect(remember)
	if _failed:
		return
	_check(not losses.is_empty(), "Rough pass actually lost the connection")
	_check(Session.state.account.uid == uid and not FileAccess.file_exists(PendingStore.PATH), "Same island and no pending write after reconnect")
	_check(Session._sequence == first + TIMES, "Every command ran exactly once")
	print("Slowest command: %.1f s" % (slowest / 1000.0))


## Mỗi lượt cách nhau một ngày trên đồng hồ máy chủ: nhận hết, cho rồng đi một chuyến, rồi làm một việc xây kế tiếp.
func _grow() -> void:
	await _command(TodoRules.HARVEST_ALL, "", "")
	if Session.state.dragons[0].satiety < 100:
		await _command(TodoRules.FEED_ALL, "", "")
	await _explore()
	for quest: Catalog.Quest in QuestRules.claimable("main", Session.state):
		await _command(QuestRules.CLAIM, quest.id, QuestRules.payload(quest, Session.state.quests))
	var hq: BuildingState = Session.state.building_of_type(IslandState.HQ)
	if hq.level < Catalog.p1().building(ResearchCatalog.ACADEMY).unlock_hq:
		await _command(BuildRules.UPGRADE, hq.id, "")
		return
	for id: String in [ResearchCatalog.ACADEMY, "BLD_006"] as Array[String]:
		var def: Catalog.Building = Catalog.p1().building(id)
		if Session.state.count_of_type(id) == 0:
			await _command(BuildRules.BUILD, "", BuildRules.build_payload(def, BuildRules.nearest_free(def.footprint, Vector2i(hq.x, hq.y), Session.state)))
			return


## Ấp quả trứng của hành trình đầu tiên, để đảo có con rồng thứ hai.
func _hatch() -> void:
	for job: JobState in Session.state.jobs_of(JobState.Kind.INCUBATE):
		if job.seconds_left(Session.server_now()) == 0:
			await _command(HatchRules.CLAIM, "", "job_id=" + job.id)
	if not Session.state.eggs.is_empty() and HatchRules.start_block(Session.state).is_empty():
		await _command(HatchRules.START, "", HatchRules.start_payload(HatchRules.sorted_eggs(Session.state)[0]))


## Một ngày xây tới Nhà chính 5 và nghiên cứu "Chuyên môn công trình": làm lần lượt, thiếu gì thì để hôm sau.
func _settle_down() -> void:
	await _command(TodoRules.HARVEST_ALL, "", "")
	await _hatch()
	for quest: Catalog.Quest in QuestRules.claimable("main", Session.state):
		await _command(QuestRules.CLAIM, quest.id, QuestRules.payload(quest, Session.state.quests))
	var hall: BuildingState = Session.state.building_of_type(IslandState.HQ)
	for type_id: String in ["BLD_005", "BLD_006", "BLD_007", ResearchCatalog.ACADEMY] as Array[String]:
		var def: Catalog.Building = Catalog.p1().building(type_id)
		while hall.level < def.unlock_hq:
			if not await _raise_hall():
				return
			hall = Session.state.building_of_type(IslandState.HQ)
		if Session.state.count_of_type(type_id) == 0:
			if not BuildRules.build_error(def, Session.state).is_empty():
				return
			await _command(BuildRules.BUILD, "", BuildRules.build_payload(def, BuildRules.nearest_free(def.footprint, Vector2i(hall.x, hall.y), Session.state)))
			await _finish(Session.state.jobs[-1].target_id)
	for id: String in ["TEC_001", "TEC_003", "TEC_009", "TEC_014"] as Array[String]:
		var tech: ResearchCatalog.Tech = ResearchCatalog.p2().tech(id)
		while Session.state.account.hq_level < tech.unlock_hq:
			if not await _raise_hall():
				return
		if Session.state.research.level_of(id) > 0:
			continue
		var plan: ResearchRules.Plan = ResearchRules.plan_for(tech, Session.state)
		if not plan.block.is_empty() or plan.queue or not ResearchRules.can_pay(tech, plan.level, Session.state):
			return
		await _command(ResearchRules.START, "", ResearchRules.payload(tech, plan))
		if id == "TEC_003" or id == "TEC_009":
			await _command(ResearchRules.FINISH, "", "slot=0")
			_check(Session.state.research.level_of(id) == 1, "Research finished for free")


## Nâng Nhà chính một cấp. Trả false nếu hôm nay chưa đủ tài nguyên hoặc phải chờ.
func _raise_hall() -> bool:
	var hall: BuildingState = Session.state.building_of_type(IslandState.HQ)
	if not BuildRules.upgrade_error(hall, Session.state).is_empty():
		return false
	await _command(BuildRules.UPGRADE, hall.id, "")
	return await _finish(hall.id)


func _finish(building_id: String) -> bool:
	var job: JobState = Session.state.construction_job(building_id)
	if job.seconds_left(Session.server_now()) > SpecRules.free_seconds(Session.state):
		return false
	await _command(SpecRules.FINISH, building_id, "")
	_check(Session.state.construction_job(building_id) == null and Session.state.building(building_id).level > 0, "Finished for free")
	return true


## Dò Bãi quả Lộc, rồi dò Đảo Đá Trắng, rồi đánh tập ở đó. Hôm sau mở lại thì chuyến hôm trước đã xong.
func _explore() -> void:
	if not ExpeditionRules.is_open(Session.state):
		return
	for id: String in ["POI_001", "POI_020"] as Array[String]:
		var poi: WorldCatalog.Poi = WorldCatalog.p2().poi(id)
		var job: String = ExpeditionRules.job_at(poi, Session.state)
		if job == ExpeditionRules.GATHER:
			continue
		var now: int = Session.server_now()
		var team: PackedStringArray = ExpeditionRules.suggested(job, Session.state, now)
		if team.is_empty():
			print("     no dragon can go: ", ExpeditionRules.dragon_block(Session.state.dragons[0], now))
			return
		await _command(ExpeditionRules.PREVIEW, "", ExpeditionRules.preview_payload(poi, team, job))
		var quote: WorldState.Flight = Session.state.world.preview
		_check(quote.path == WorldCatalog.p2().path_to(id), "The client draws the same route as the server")
		_check(quote.arrive_at - quote.start_at == ExpeditionRules.travel_seconds(poi, Session.state), "The client promises the same flight time")
		await _command(ExpeditionRules.START, "", "preview_id=" + quote.id)
		_check(Session.state.world.missions.size() == 1 and ExpeditionRules.is_away(Session.state.dragon(team[0])), "%s: %s" % [id, job])
		return


func _check_return() -> void:
	var account: AccountState = Session.state.account
	_check(account.tutorial_done, "Tutorial stays done")
	_check(account.leader_name == "Mộc Lan", "Leader name survives, got " + account.leader_name)
	_check(Session.state.dragons.size() == 1, "Dragon survives")


func _command(endpoint: String, target: String, payload: String) -> void:
	_rejected = ""
	if not Session.send(endpoint, target, payload):
		_fail("Not sent: " + endpoint)
		return
	while Session.is_busy() and not _failed:
		if Session.link == Session.Link.BLOCKED:
			_fail("The player has to reconnect by hand: " + Session.link_code)
			return
		await get_tree().process_frame
	_check(_rejected.is_empty(), "%s accepted %s" % [endpoint, _rejected])


func _until_online() -> void:
	while not _failed and (Session.link != Session.Link.ONLINE or Session.is_busy()):
		if Session.link == Session.Link.BLOCKED:
			_fail("Blocked: " + Session.link_code)
			return
		await get_tree().process_frame


func _on_rejected(code: String) -> void:
	_rejected = code


func _timeout() -> void:
	_fail("Timed out, link %s %s" % [Session.link, Session.link_code])
	get_tree().quit(1)


func _check(condition: bool, message: String) -> void:
	if condition:
		print("ok   ", message)
	else:
		_fail(message)


func _fail(message: String) -> void:
	_failed = true
	printerr("FAIL ", message)
