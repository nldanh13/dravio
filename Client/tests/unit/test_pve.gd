extends TestCase
## Luật ra trận và phát lại. Dùng trận thật trong battle_reply.bin và nhật ký ngắn dựng tay.

const FIXTURE: String = "res://tests/fixtures/battle_reply.bin"
const NOW: int = 1800000000


func test_catalog_has_every_text_and_enemy() -> void:
	var catalog: PveCatalog = PveCatalog.p1()
	equal(catalog.stages.size(), 20, "stages")
	for stage: PveCatalog.Stage in catalog.stages:
		check(I18n.has_key("ui.arena." + stage.id) and I18n.has_key("ui.arena.desc." + stage.id), "text of " + stage.id)
		check(BattleArena.ground_color(stage.environment).a == 1.0, "ground of " + stage.id)
		check(not stage.first_win.is_empty() and not stage.repeat_win.is_empty(), "rewards of " + stage.id)
		for foe: PveCatalog.Foe in stage.foes:
			check(I18n.has_key("ui.arena." + foe.enemy.id) and Art.element(foe.enemy.element) != null, foe.enemy.id)
			var model: EnemyModel = EnemyModel.new(foe.enemy)
			var body: Mesh = (model.get_node("Body") as MeshInstance3D).mesh
			check(body.get_surface_count() <= 8 and body.get_aabb().size.y > 0.5 and model.height > 0.5, "model of " + foe.enemy.id)
			model.free()
	for tactic: String in PveRules.TACTICS:
		check(I18n.has_key("ui.prep.tactic." + tactic), tactic)
	equal(catalog.factor("fire", "wood"), 1.2, "fire beats wood")
	equal(catalog.factor("fire", "fire"), 1.0, "even")
	equal(catalog.stage("PVE_004").main_enemy().id, "ENM_021", "boss is the main enemy")


func test_stage_locks_and_next_stage() -> void:
	var state: IslandState = IslandState.new()
	var stages: Array[PveCatalog.Stage] = PveCatalog.p1().stages
	state.account.hq_level = 1
	check(PveRules.is_unlocked(stages[0], state), "first stage is open")
	check(not PveRules.is_unlocked(stages[1], state), "second stage waits for the first")
	equal(PveRules.next_stage(state), stages[0], "next")
	state.pve.first_wins["PVE_001"] = true
	equal(PveRules.next_stage(state), stages[1], "next after a win")
	for stage: PveCatalog.Stage in stages:
		state.pve.first_wins[stage.id] = true
	check(PveRules.needs_hq(stages[19], state), "main hall gates the last stage")
	check(not PveRules.lock_text(stages[19], state).is_empty(), "lock text")
	state.account.hq_level = 25
	equal(PveRules.next_stage(state), stages[19], "last open stage when all are won")


func test_roster_puts_ready_dragons_first() -> void:
	var state: IslandState = IslandState.new()
	var stage: PveCatalog.Stage = PveCatalog.p1().stages[0]
	state.dragons = [_dragon("low", 2, "fire"), _dragon("ill", 9, "fire"), _dragon("high", 6, "wood")]
	state.dragons[1].health = 10
	equal(_ids(PveRules.roster(stage, state, NOW)), "high,low,ill", "the one who cannot fight is last")
	equal(_ids(PveRules.roster(stage, state, NOW, "fire")), "low,ill", "one element")
	for dragon: DragonState in PveRules.roster(stage, state, NOW, PveRules.ADVANTAGE):
		check(PveRules.matchup(dragon, stage.main_enemy()) > 0, dragon.id)
	var picks: Array[String] = PveRules.roster_picks(stage, state)
	check(picks.has("fire") and picks.has("wood"), "both elements can be picked")
	state.dragons.pop_back()
	equal(PveRules.roster_picks(stage, state).size(), 0, "one element needs no filter")


func test_swapping_slots() -> void:
	equal(",".join(PveRules.swapped(["a", "", "b"], 0, 1)), ",a,b", "into an empty slot")
	equal(",".join(PveRules.swapped(["a", "", "b"], 0, 2)), "b,,a")
	equal(",".join(PveRules.swapped(["a", "", "b"], 2, 2)), "a,,b", "onto itself")


func test_a_young_herd_is_told_before_preparing() -> void:
	var state: IslandState = IslandState.new()
	equal(PveRules.age_text(state), "", "no dragon, nothing to wait for")
	state.dragons = [_dragon("late", 2, "fire"), _dragon("soon", 2, "wood")]
	for dragon: DragonState in state.dragons:
		dragon.age = DragonState.Age.BABY
		dragon.nickname = dragon.id
	equal(PveRules.age_text(state), I18n.t("ui.godot.pve_age"), "the clock is paused")
	state.dragons[0].grows_at = NOW + 7200
	state.dragons[1].grows_at = NOW + 3600
	equal(PveRules.age_text(state), I18n.t("ui.godot.pve_age_at", {"name": "soon", "t": I18n.clock(NOW + 3600)}), "the first to grow up")
	state.dragons[0].age = DragonState.Age.JUVENILE
	equal(PveRules.age_text(state), "", "one dragon is old enough")


func test_one_reason_blocks_a_dragon() -> void:
	var dragon: DragonState = _dragon("A", 5, "fire")
	equal(PveRules.blocked_key(dragon, NOW), "", "ready")
	dragon.health = 39
	equal(PveRules.blocked_key(dragon, NOW), "ui.prep.reason.health", "health")
	dragon.age = DragonState.Age.BABY
	equal(PveRules.blocked_key(dragon, NOW), "ui.prep.reason.age", "age")
	dragon.task = DragonState.Task.new()
	dragon.task.end_at = NOW
	equal(PveRules.blocked_key(dragon, NOW), "ui.prep.reason.age", "a finished task does not block")
	dragon.task.end_at = NOW + 1
	equal(PveRules.blocked_key(dragon, NOW), "ui.prep.reason.busy", "busy")
	dragon.evolving = true
	equal(PveRules.blocked_key(dragon, NOW), "ui.prep.reason.evolving", "evolving")


func test_lineup_payload_and_suggestion() -> void:
	var stage: PveCatalog.Stage = PveCatalog.p1().stage("PVE_006")
	equal(PveRules.payload(stage, ["A", "", "B"], "nearest"),
		"stage_id=PVE_006&lineup=A,,B,,&tactics=nearest&config_version=GCD-1.0", "payload")
	var state: IslandState = IslandState.new()
	state.dragons = [_dragon("low", 1, "wood"), _dragon("high", 60, "wood"), _dragon("sick", 80, "wood")]
	state.dragons[2].health = 10
	equal(PveRules.suggested(stage, [], state, NOW), PackedStringArray(["high", "low", "", "", ""]), "ready dragons first, sick ones never")
	equal(PveRules.suggested(stage, ["", "", "low"], state, NOW), PackedStringArray(["high", "", "low", "", ""]), "fills gaps only")
	state.pve.last_lineup = ["high", "sick", "", "", ""]
	state.pve.last_stage = "PVE_001"
	equal(PveRules.quick_missing(state, NOW), 1, "one is missing")
	equal(PveRules.last_lineup(state, NOW), PackedStringArray(["high", "", "", "", ""]), "last lineup without the sick one")
	check(PveRules.can_quick(PveCatalog.p1().stage("PVE_001"), state), "last fought stage can be repeated")


func test_discarding_battle_screens_releases_their_nodes() -> void:
	var before := Node.get_orphan_node_ids().size()
	for i: int in 3:
		var screen := BattleScreen.new()
		screen.free()
	equal(Node.get_orphan_node_ids().size(), before, "discarded battle screens must not leave orphan nodes")


func _mount_battle(host: SubViewport, battle: BattleState = null) -> BattleScreen:
	host.size = Vector2i(1280, 720)
	host.own_world_3d = true
	Session.add_child(host)
	var screen := BattleScreen.new()
	screen._battle = battle if battle != null else IslandCodec.decode_reply(FileAccess.get_file_as_bytes(FIXTURE), 0).receipt.battle
	var paused := AudioManager.effects_paused()
	var pending := AudioManager._pending_music
	AudioManager.notification(Node.NOTIFICATION_APPLICATION_PAUSED)
	host.add_child(screen)
	AudioManager._pending_music = pending
	if not paused:
		AudioManager.notification(Node.NOTIFICATION_APPLICATION_RESUMED)
	return screen


func test_camera_fits_the_teams_between_phone_cutouts() -> void:
	var host := SubViewport.new()
	var motion := Settings.reduced_motion
	var inset := SafeArea.simulated_left
	Settings.reduced_motion = true
	SafeArea.simulated_left = 90.0
	var screen := _mount_battle(host)
	SafeArea.simulated_left = inset
	Settings.reduced_motion = motion

	var ally := screen._arena.actors[0]
	var foe := screen._arena.actors[-1]
	var tail := ally.position + Vector3(-maxf(1.25, ally.height * 0.8), 0, 0.5)
	var far_edge := foe.position + Vector3(maxf(1.25, foe.height * 0.8), 0, 0.5)
	# Đổi bên tai thỏ trong khi xem lại, vẫn còn đúng 1190 px để đặt hai đội.
	for left: float in [90.0, 0.0]:
		screen._controls.position.x = left
		check(screen._on_screen(tail).x >= left + BattleScreen.SIDE_MARGIN - 0.5, "dragon clear of left cutout")
		check(screen._on_screen(far_edge).x <= left + 1190.0 - BattleScreen.SIDE_MARGIN + 0.5, "enemy clear of right cutout")
	host.free()


func test_battle_labels_follow_a_lunge_in_the_same_frame() -> void:
	var host := SubViewport.new()
	var screen := _mount_battle(host)

	screen._tag(0, "A", 1.0)
	screen._process(0.0)
	# Tween di chuyển thân sau _process. Giả lập cả bước vẽ khi chạy headless.
	var before := screen._above(0)
	screen._arena.actors[0]._rig.position.z += 1.5
	RenderingServer.frame_pre_draw.emit()
	var at := screen._above(0)
	check(absf(at.x - before.x) > 40, "the dragon lunged")
	check(absf(screen._bars[0].get_rect().get_center().x - at.x) < 1.0, "health follows the dragon")
	check(absf(screen._tags[0].get_rect().get_center().x - at.x) < 1.0, "skill follows the dragon")
	host.free()


func test_five_health_cards_fit_inside_the_phone_safe_area() -> void:
	var screen := BattleScreen.new()
	screen._battle = BattleState.new()
	screen._battle.team = ["A", "B", "C", "D", "E"]
	for id: String in screen._battle.team:
		var portrait := BattleState.Portrait.new()
		portrait.species_id = "DRG_001"
		portrait.name = Text2.new("Rồng có tên rất dài", "A dragon with a long name")
		screen._battle.portraits[id] = portrait
	screen._controls = Control.new()
	Session.add_child(screen._controls)
	screen._build_team()
	var line := screen._controls.get_child(0) as HBoxContainer
	for width: int in [1190, 1600]:
		# Khung 1280 chừa 90 cho tai thỏ, sau đó mở rộng trở lại.
		screen._controls.size = Vector2(width, 720)
		line.notification(Container.NOTIFICATION_SORT_CHILDREN)
		var previous := 0.0
		for bar: HealthBar in screen._cards:
			var info := bar.get_parent() as VBoxContainer
			var card := info.get_parent() as HBoxContainer
			var panel := card.get_parent() as PanelContainer
			for box: Container in [panel, card, info]:
				box.notification(Container.NOTIFICATION_SORT_CHILDREN)
			var bounds := panel.get_global_rect()
			check(bounds.position.x >= previous and bounds.end.x <= width, "card inside safe area")
			check(bounds.encloses(bar.get_global_rect()), "health stays inside its card")
			equal((card.get_child(0) as TextureRect).size.x, 56.0, "portrait width stays unchanged")
			var expected := 132.4 if width == 1190 else 150.0
			check(absf(bar.size.x - expected) < 1.0, "equal share with rounding, full width restored")
			previous = bounds.end.x
	screen._controls.free()
	screen.free()


func test_replay_folds_to_the_settled_result() -> void:
	var battle: BattleState = IslandCodec.decode_reply(FileAccess.get_file_as_bytes(FIXTURE), 0).receipt.battle
	var replay: BattleReplay = BattleReplay.new(battle)
	var shown: int = 0
	for tick: int in range(0, replay.end_tick() + 1):
		shown += replay.advance(tick).size()
	check(shown > 0 and shown <= battle.events.size(), "events shown")
	equal(replay.foes_standing() == 0, battle.win, "a win leaves no enemy")
	var fast: BattleReplay = BattleReplay.new(battle)
	fast.advance(fast.end_tick())
	equal(fast.hp, replay.hp, "skipping reaches the same health")
	for event: BattleState.Event in battle.events:
		check(replay.target_of(event) >= 0 and replay.actor_of(event) >= 0, "known units")
	var dealt: int = 0
	var rows: Dictionary[String, BattleReplay.Contribution] = BattleReplay.contributions(battle)
	for id: String in rows:
		dealt += rows[id].dealt
	check(not battle.win or dealt >= battle.enemy_hp_max, "damage covers enemy health")


func test_replay_shows_dragons_that_have_left() -> void:
	var battle: BattleState = IslandCodec.decode_reply(FileAccess.get_file_as_bytes(FIXTURE), 0).receipt.battle
	var replay: BattleReplay = BattleReplay.new(battle)
	var before: IslandState = Session.state
	Session.state = IslandState.new()
	var arena: BattleArena = BattleArena.new(replay)
	equal(arena.actors.size(), replay.hp.size(), "a released dragon still stands in its old battle")
	arena.free()
	Session.state = before


func test_replay_ignores_hits_on_the_fallen_and_clamps_heals() -> void:
	var battle: BattleState = BattleState.new()
	battle.stage_id = "PVE_001"
	battle.team = ["A"]
	battle.hp_max["A"] = 100
	battle.enemy_hp_max = 50
	battle.seconds = 180
	battle.events = [_event(5, "enemy", "A", 30), _event(8, "A", "A", 90, true), _event(10, "enemy", "A", 100), _event(12, "A", "enemy", 20)]
	battle.events[2].defeat = true
	var replay: BattleReplay = BattleReplay.new(battle)
	replay.advance(5)
	equal(replay.hp[0], 70, "hit")
	replay.advance(8)
	equal(replay.hp[0], 100, "heal stops at the maximum")
	replay.advance(12)
	equal(replay.hp, PackedInt32Array([0, 30]), "defeat")
	equal(replay.end_tick(), 22, "a wipe ends one second after the last hit")
	battle.timeout = true
	equal(replay.end_tick(), 1800, "a timeout runs the full clock")
	battle.events.append(_event(13, "enemy", "A", 5))
	equal(replay.advance(13).size(), 0, "nothing happens to the fallen")


func test_moves_group_one_strike_on_many_targets() -> void:
	var battle: BattleState = _team_battle()
	battle.events = [
		_event(5, "A", "enemy", 10, false, "SKL_017", 0), _event(5, "A", "enemy", 0, false, BattleReplay.DODGE, 1),
		_event(5, "enemy", "A", 4, false, BattleReplay.REFLECT, 0), _event(5, "B", "enemy", 6, false, "", 0), _event(9, "A", "enemy", 3, false, "", 0),
	]
	var replay: BattleReplay = BattleReplay.new(battle)
	equal(replay.moves.size(), 4, "sweep, reflect, bite, later bite")
	equal(replay.moves[0].targets, PackedInt32Array([2, 3]), "a dodge stays in the sweep")
	equal(replay.moves[0].skill_id, "SKL_017", "the dodge does not rename the skill")
	equal(replay.moves[1].skill_id, BattleReplay.REFLECT, "a reflected hit is its own move")
	equal(replay.moves[2].actor, 1, "each dragon has its own move")


func test_boss_phases_match_the_stage_data() -> void:
	var battle: BattleState = _team_battle()
	battle.stage_id = "PVE_008"
	battle.events = [_event(40, "enemy", "enemy", 0, false, "", 0), _event(44, "enemy", "enemy", 0, false, "SKL_027", 0), _event(90, "enemy", "enemy", 0, false, "", 0)]
	for event: BattleState.Event in battle.events:
		event.cast = true
	var moves: Array[BattleReplay.Move] = BattleReplay.new(battle).moves
	equal(moves[0].phase.action, "self_atk_buff", "first phase")
	check(moves[1].phase == null, "a skill is not a phase")
	equal(moves[2].phase.action, "self_shield", "second phase")
	for stage: PveCatalog.Stage in PveCatalog.p1().stages:
		for phase: PveCatalog.Phase in stage.boss_phases:
			check(phase.telegraph > 0.0 and I18n.has_key("ui.battle.phase." + phase.action), stage.id + " " + phase.action)


func test_notes_add_up_same_tick_hits() -> void:
	var battle: BattleState = _team_battle()
	battle.events = [
		_event(5, "A", "enemy", 10, false, "", 0), _event(5, "B", "enemy", 7, false, "", 0), _event(5, "A", "enemy", 20, false, "", 0),
		_event(5, "B", "enemy", 0, false, "", 0), _event(5, "B", "enemy", 0, false, "", 1), _event(5, "enemy", "A", 0, false, BattleReplay.DODGE, 0),
	]
	battle.events[2].crit = true
	var replay: BattleReplay = BattleReplay.new(battle)
	var notes: Array[BattleReplay.Note] = replay.notes(replay.advance(5))
	equal(notes.size(), 4, "sum, critical, blocked elsewhere, dodge")
	equal(notes[0].amount, 17, "plain hits add up")
	equal(notes[1].tone, BattleReplay.Tone.CRIT, "a critical hit stands alone")
	equal(notes[2].unit, 3, "blocked shows only where no health was lost")
	for note: BattleReplay.Note in notes:
		check(not (note.number() + note.word()).is_empty(), "a note is never blank")


func test_camera_fits_adult_dragons_between_the_cutout_and_health_cards() -> void:
	_check_adult_team(["DRG_027", "DRG_028", "DRG_029", "DRG_030", "DRG_026"])
	_check_adult_team(["DRG_021", "DRG_022", "DRG_023", "DRG_024", "DRG_025"])
	_check_adult_team(["DRG_006", "DRG_007", "DRG_008", "DRG_009", "DRG_010"])


func _adult_team(team: Array[String]) -> BattleState:
	var battle := _team_battle()
	battle.team = team
	for slot: int in battle.team.size():
		var id := battle.team[slot]
		battle.hp_max[id] = 100
		var portrait := BattleState.Portrait.new()
		portrait.species_id = id
		portrait.age = DragonState.Age.ADULT
		portrait.slot = slot
		battle.portraits[id] = portrait
	return battle


func test_health_bars_clear_crests_and_wings_at_rest() -> void:
	var motion := Settings.reduced_motion
	Settings.reduced_motion = true
	var battle := _adult_team(["DRG_021", "DRG_008", "DRG_023", "DRG_001", "DRG_025"])
	battle.stage_id = "PVE_001"
	battle.enemy_maxima = [100]
	var host := SubViewport.new()
	var screen := _mount_battle(host, battle)
	screen._frame()
	for slot: int in battle.team.size():
		var bar := screen._bars[slot]
		var sign := bar.get_child(-1) as TextureRect
		var area := bar.get_rect().merge(sign.get_global_rect())
		check(area.position.y >= screen._controls.position.y + BattleScreen.HUD_TOP - 0.5, "health below header")
		var dragon := screen._arena.actors[slot]._dragon
		var body := dragon.find_child("Body", true, false) as MeshInstance3D
		dragon._player.play(&"idle", 0.0)
		var below := Rect2(0, area.end.y + 1.0, host.size.x, host.size.y)
		for phase: float in [0.0, 0.5]:
			dragon._player.seek(phase * dragon._player.current_animation_length, true)
			check(_fits_idle(screen._arena.camera, body, below), "%s idle %.1f hits its HP bar" % [battle.team[slot], phase])
	host.free()
	Settings.reduced_motion = motion


func test_health_bars_leave_the_next_dragons_face_visible() -> void:
	var motion := Settings.reduced_motion
	Settings.reduced_motion = true
	var battle := _adult_team(["DRG_006", "DRG_007", "DRG_008", "DRG_009", "DRG_010"])
	battle.stage_id = "PVE_001"
	battle.enemy_maxima = [100]
	var host := SubViewport.new()
	var screen := _mount_battle(host, battle)
	screen._frame()
	for slot: int in battle.team.size():
		var bar := screen._bars[slot]
		var sign := bar.get_child(-1) as TextureRect
		var area := bar.get_rect().merge(sign.get_global_rect())
		for other: int in battle.team.size():
			if other == slot:
				continue
			var face := screen._on_screen(screen._arena.actors[other].mouth())
			check(not area.grow(14).has_point(face), "bar %d covers dragon %d" % [slot, other])
	host.free()
	Settings.reduced_motion = motion


func test_element_icons_do_not_cover_another_health_bar() -> void:
	var motion := Settings.reduced_motion
	Settings.reduced_motion = true
	_check_bar_spacing("PVE_008", ["DRG_026", "DRG_027", "DRG_028", "DRG_029", "DRG_030"])
	_check_bar_spacing("PVE_012", ["DRG_011", "DRG_012", "DRG_013", "DRG_014", "DRG_015"])
	_check_bar_spacing("PVE_020", ["DRG_026", "DRG_027", "DRG_028", "DRG_029", "DRG_030"])
	Settings.reduced_motion = motion


func _check_bar_spacing(stage: String, team: Array[String]) -> void:
	var battle := _adult_team(team)
	battle.stage_id = stage
	battle.enemy_maxima.resize(PveCatalog.p1().stage(stage).foes.size())
	battle.enemy_maxima.fill(100)
	var host := SubViewport.new()
	var screen := _mount_battle(host, battle)
	for left: float in [90.0, 0.0]:
		screen._controls.offset_left = left
		screen._controls.offset_right = left - 90.0
		screen._frame()
		var occupied: Array[Rect2] = []
		for bar: HealthBar in screen._bars:
			var sign := bar.get_child(-1) as TextureRect
			var area := bar.get_global_rect().merge(sign.get_global_rect())
			check(screen._controls.get_global_rect().grow(0.5).encloses(area), stage + " health inside safe area")
			for previous: Rect2 in occupied:
				check(not area.grow(1.0).intersects(previous), stage + " element overlaps a health bar")
			occupied.append(area)
	host.free()


func _check_adult_team(team: Array[String]) -> void:
	var battle := _adult_team(team)
	var host := SubViewport.new()
	host.size = Vector2i(1280, 720)
	host.own_world_3d = true
	Session.add_child(host)
	var free := Rect2(114, 92, 1142, 532)
	for stage: String in ["PVE_001", "PVE_020"]:
		battle.stage_id = stage
		battle.enemy_maxima = []
		for foe: PveCatalog.Foe in PveCatalog.p1().stage(stage).foes:
			battle.enemy_maxima.append(100)
		var arena := BattleArena.new(BattleReplay.new(battle))
		host.add_child(arena)
		arena.frame(1280.0 / 720.0, Rect2(free.position / Vector2(host.size), free.size / Vector2(host.size)))
		for slot: int in battle.team.size():
			var dragon := arena.actors[slot]._dragon
			var body := dragon.find_child("Body", true, false) as MeshInstance3D
			check(_fits_body(arena.camera, body, free), "%s dragon %s fits the visible arena" % [stage, battle.team[slot]])
			dragon._player.play(&"idle", 0.0)
			# Cánh Vũ long vươn xa nhất ở giữa nhịp, Hải long quét đuôi ngay đầu nhịp.
			for phase: float in [0.0, 0.5]:
				dragon._player.seek(phase * dragon._player.current_animation_length, true)
				check(_fits_idle(arena.camera, body, free), "%s idle %s at %.1f clears HUD" % [stage, battle.team[slot], phase])
		arena.free()
	host.free()


## Với Hải long, tư thế chờ đã uốn đuôi ra ngoài lưới gốc ngay từ khung đầu.
func _fits_idle(camera: Camera3D, body: MeshInstance3D, free: Rect2) -> bool:
	var skeleton := body.get_parent() as Skeleton3D
	var pose: Array[Transform3D] = []
	for i: int in body.skin.get_bind_count():
		var bone := body.skin.get_bind_bone(i)
		if bone < 0:
			bone = skeleton.find_bone(body.skin.get_bind_name(i))
		pose.append(skeleton.get_bone_global_pose(bone) * body.skin.get_bind_pose(i))
	var safe := free.grow(0.5)
	var arrays := body.mesh.surface_get_arrays(0)
	var vertices: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
	var weights: PackedFloat32Array = arrays[Mesh.ARRAY_WEIGHTS]
	var joints: PackedInt32Array = arrays[Mesh.ARRAY_BONES]
	var stride := weights.size() / vertices.size()
	for i: int in vertices.size():
		var at := Vector3.ZERO
		for j: int in stride:
			var index := i * stride + j
			if weights[index] > 0.0:
				at += pose[joints[index]] * vertices[i] * weights[index]
		if not safe.has_point(camera.unproject_position(body.to_global(at))):
			return false
	return true


func _fits_body(camera: Camera3D, body: MeshInstance3D, free: Rect2) -> bool:
	var safe := free.grow(0.5)
	for surface: int in body.mesh.get_surface_count():
		var vertices: PackedVector3Array = body.mesh.surface_get_arrays(surface)[Mesh.ARRAY_VERTEX]
		for vertex: Vector3 in vertices:
			if not safe.has_point(camera.unproject_position(body.to_global(vertex))):
				return false
	return true


func test_camera_keeps_enemy_feet_and_tails_between_hud_and_cutout() -> void:
	var battle := _team_battle()
	battle.team = ["A", "B", "C", "D", "E"]
	for id: String in battle.team:
		battle.hp_max[id] = 100
	for stage: String in ["PVE_011", "PVE_020"]:
		battle.stage_id = stage
		battle.enemy_maxima = []
		for foe: PveCatalog.Foe in PveCatalog.p1().stage(stage).foes:
			battle.enemy_maxima.append(100)
		var arena := BattleArena.new(BattleReplay.new(battle))
		var host := SubViewport.new()
		host.size = Vector2i(1280, 720)
		host.own_world_3d = true
		Session.add_child(host)
		host.add_child(arena)
		var free := Rect2(24, 92, 1142, 532)
		arena.frame(1280.0 / 720.0, Rect2(free.position / Vector2(host.size), free.size / Vector2(host.size)))
		for index: int in range(battle.team.size(), arena.actors.size()):
			var body := arena.actors[index]._enemy.get_node("Body") as MeshInstance3D
			check(_fits_body(arena.camera, body, free), "%s enemy %d fits the visible arena" % [stage, index])
		host.free()


func test_everyone_stands_in_the_middle_of_their_own_tile() -> void:
	for team: int in [1, 2, 3, 5]:
		for stage: PveCatalog.Stage in PveCatalog.p1().stages:
			var battle: BattleState = BattleState.new()
			battle.stage_id = stage.id
			for i: int in team:
				battle.team.append(str(i))
				battle.hp_max[str(i)] = 100
			for foe: PveCatalog.Foe in stage.foes:
				battle.enemy_maxima.append(100)
			var replay: BattleReplay = BattleReplay.new(battle)
			var taken: Array[Vector2i] = []
			for unit: int in replay.hp.size():
				# Ô thứ 0 nằm ngay bên phải vạch giữa sân.
				var tile: Vector2 = replay.place(unit) / BattleReplay.CELL - Vector2(0.5, 0)
				check(tile.is_equal_approx(tile.round()), "%s: unit %d straddles a line at %s" % [stage.id, unit, tile])
				check(roundi(tile.x) >= -BattleShore.REACH.x and roundi(tile.x) < BattleShore.REACH.x and absi(roundi(tile.y)) <= BattleShore.REACH.y, "%s: unit %d leaves the tiles" % [stage.id, unit])
				check(not taken.has(Vector2i(tile.round())), "%s: two units share a tile" % stage.id)
				taken.append(Vector2i(tile.round()))


func test_every_body_fits_inside_its_tile() -> void:
	var actors: Dictionary[String, BattleActor] = {}
	for kind: Catalog.Species in Catalog.p1().species_list:
		for age: int in 3:
			var portrait: BattleState.Portrait = BattleState.Portrait.new()
			portrait.species_id = kind.id
			portrait.age = age as DragonState.Age
			actors["%s %d" % [kind.id, age]] = BattleActor.dragon(portrait)
	for stage: PveCatalog.Stage in PveCatalog.p1().stages:
		for foe: PveCatalog.Foe in stage.foes:
			if not actors.has(foe.enemy.id):
				actors[foe.enemy.id] = BattleActor.foe(foe.enemy)
	var tile: Vector2 = BattleReplay.CELL / 2
	for id: String in actors:
		var actor: BattleActor = actors[id]
		var model: Node3D = actor._model()
		var box: AABB = model.transform * (model.find_child("Body", true, false) as MeshInstance3D).mesh.get_aabb()
		# Mặt nhìn dọc theo chiều dài của ô.
		check(box.position.z >= -tile.x and box.end.z <= tile.x and box.position.x >= -tile.y and box.end.x <= tile.y, "%s spills out of its tile: %s" % [id, box])
		# Con thấp mà bè ngang như nhện vẫn dễ nhìn, nên đo cạnh dài nhất.
		check(box.get_longest_axis_size() > 1.0, "%s is too small to read: %s" % [id, box.size])
		actor.free()


func test_camera_keeps_everyone_clear_of_the_hud() -> void:
	var battle: BattleState = IslandCodec.decode_reply(FileAccess.get_file_as_bytes(FIXTURE), 0).receipt.battle
	for id: String in ["PVE_001", "PVE_020"]:
		battle.stage_id = id
		battle.enemy_maxima = []
		for foe: PveCatalog.Foe in PveCatalog.p1().stage(id).foes:
			battle.enemy_maxima.append(100)
		var arena: BattleArena = BattleArena.new(BattleReplay.new(battle))
		for aspect: float in [4.0 / 3.0, 16.0 / 9.0, 20.0 / 9.0]:
			var free: Rect2 = Rect2(0.03, 0.13, 0.94, 0.73)
			arena.frame(aspect, free)
			var look: Transform3D = Transform3D(arena.effects.facing, arena.camera.position).affine_inverse()
			for actor: BattleActor in arena.actors:
				for lift: float in [0.0, actor.height]:
					var seen: Vector3 = look * (actor.position + Vector3(0, lift, 0))
					var half: Vector2 = Vector2(aspect, 1.0) * tan(deg_to_rad(BattleArena.FOV / 2.0))
					var at: Vector2 = Vector2(seen.x, -seen.y) / -seen.z / half * 0.5 + Vector2.ONE * 0.5
					check(free.grow(0.005).has_point(at), "%s at %.2f: a unit is at %s" % [id, aspect, at])
		arena.free()


func _team_battle() -> BattleState:
	var battle: BattleState = BattleState.new()
	battle.stage_id = "PVE_006"
	battle.team = ["A", "B"]
	battle.hp_max = {"A": 100, "B": 100}
	battle.enemy_maxima = [100, 100]
	battle.seconds = 60
	return battle


func test_a_loss_says_how_close_it_was_and_what_to_try() -> void:
	var battle: BattleState = BattleState.new()
	battle.stage_id = "PVE_012"
	battle.team = ["A", "B"]
	battle.hp_max = {"A": 10, "B": 10}
	battle.enemy_maxima = [100, 50, 50]
	battle.seconds = 20
	battle.events = [_event(5, "A", "enemy", 50), _event(9, "B", "enemy", 30)]
	battle.events[0].enemy_index = 1
	var left: String = PveRules.loss_left(battle)
	check(left.contains("2/3") and left.contains("60%"), left)
	var state: IslandState = IslandState.new()
	state.dragons = [_dragon("A", 8, "water"), _dragon("B", 6, "water")]
	var tactic: String = I18n.t("ui.godot.loss.tactic", {"t": I18n.t("ui.prep.tactic.lowest_hp")})
	var level: String = I18n.t("ui.result.tip_level", {"n": "25", "m": "7"})
	equal(PveRules.loss_tips(battle, state, NOW), PackedStringArray([tactic, level]), "target first, then level; nothing won yet to replay")
	state.pve.first_wins["PVE_001"] = true
	state.pve.tactics = "lowest_hp"
	equal(PveRules.loss_tips(battle, state, NOW), PackedStringArray([level, I18n.t("ui.godot.loss.train", {"n": "3"})]), "no target tip once it is used")
	state.dragons[0].element = "fire"
	state.dragons[1].element = "fire"
	equal(PveRules.loss_tips(battle, state, NOW).size(), 1, "a countered team hears about the element")
	state.dragons[0].element = "water"
	state.dragons[1].element = "water"
	state.dragons[0].level = 30
	state.dragons[1].level = 30
	equal(PveRules.loss_tips(battle, state, NOW).size(), 0, "no false reason")


## Bảng kết quả thua phải vừa khung ở chữ dài và chữ to.
func test_the_loss_panel_fits() -> void:
	var battle: BattleState = IslandCodec.decode_reply(FileAccess.get_file_as_bytes(FIXTURE), 0).receipt.battle
	battle.win = false
	battle.stage_id = "PVE_012"
	Session.state = IslandState.new()
	Session.state.pve.first_wins["PVE_011"] = true
	var host: Control = Control.new()
	host.size = Vector2(1280, 720)
	Session.add_child(host)
	for locale: String in I18n.LOCALES:
		I18n.set_language(locale)
		for text: float in [1.0, 1.3]:
			Settings.set_text_scale(text)
			I18n.stretch = 0.4 if text == 1.0 else 0.0
			var result: BattleResult = BattleResult.new(battle, false)
			host.add_child(result)
			var size: Vector2 = (result.get_child(1) as Control).get_combined_minimum_size()
			check(size.x <= 1240 and size.y <= 700, "%s ×%.1f loss panel is %s" % [locale, text, size])
			result.free()
	I18n.stretch = 0.0
	Settings.set_text_scale(1.0)
	I18n.set_language("vi")
	host.free()
	Session.state = null


## Thanh XP và thưởng chạy dần, nhưng chạm một cái là hiện đủ.
func test_a_tap_finishes_the_result_animations() -> void:
	var battle: BattleState = IslandCodec.decode_reply(FileAccess.get_file_as_bytes(FIXTURE), 0).receipt.battle
	Session.state = IslandCodec.decode_reply(FileAccess.get_file_as_bytes(FIXTURE), 0).state
	var id: String = battle.team[0]
	battle.win = true
	battle.xp = 40
	battle.progress[id] = BattleState.DragonProgress.new()
	battle.progress[id].xp = 40
	var dragon: DragonState = Session.state.dragon(id)
	dragon.xp = 50
	dragon.next_xp = 100
	var egg: Reward = Reward.new()
	egg.kind = Reward.Kind.EGG
	egg.id = "DRG_001"
	egg.qty = 1
	battle.rewards = [egg]
	var result: BattleResult = BattleResult.new(battle, false)
	Session.add_child(result)
	var bar: ProgressBar = result.find_children("*", "ProgressBar", true, false)[0]
	check(is_equal_approx(bar.value, 0.1), "the bar starts where the dragon was, not at %s" % bar.value)
	var tap: InputEventMouseButton = InputEventMouseButton.new()
	tap.button_index = MOUSE_BUTTON_LEFT
	tap.pressed = true
	result._input(tap)
	check(is_equal_approx(bar.value, 0.5), "a tap fills the bar at once, not %s" % bar.value)
	result.free()
	Session.state = null


func test_an_egg_that_did_not_fit_is_said_to_be_in_the_mail() -> void:
	var state: IslandState = IslandState.new()
	check(not MailRules.egg_waits(state, "DRG_001"), "nothing waits")
	var mail: MailState = MailState.new()
	mail.waiting_reason = "egg_storage_full"
	mail.created_at = 100
	var reward: Reward = Reward.new()
	reward.kind = Reward.Kind.EGG
	reward.id = "DRG_001"
	mail.rewards = [reward]
	state.mail = [mail]
	check(MailRules.egg_waits(state, "DRG_001"), "the egg is in the mail")
	check(not MailRules.egg_waits(state, "DRG_002"), "another species is not")
	var egg: EggState = EggState.new()
	egg.species_id = "DRG_001"
	egg.received_at = 200
	state.eggs = [egg]
	check(not MailRules.egg_waits(state, "DRG_001"), "the newest egg went to storage")
	equal(PveProgress.renews_in(86400 * 3 + 86000), 400, "seconds to the next UTC day")


func _dragon(id: String, level: int, element: String) -> DragonState:
	var dragon: DragonState = DragonState.new()
	dragon.id = id
	dragon.level = level
	dragon.element = element
	dragon.age = DragonState.Age.ADULT
	dragon.health = 100
	return dragon


func _event(tick: int, actor: String, target: String, amount: int, heal: bool = false, skill: String = "", foe: int = 0) -> BattleState.Event:
	var event: BattleState.Event = BattleState.Event.new()
	event.tick = tick
	event.actor = actor
	event.target = target
	event.amount = amount
	event.heal = heal
	event.skill_id = skill
	event.enemy_index = foe
	event.enemy_actor_index = 0 if actor == "enemy" else -1
	return event


static func _ids(dragons: Array[DragonState]) -> String:
	var out: PackedStringArray = []
	for dragon: DragonState in dragons:
		out.append(dragon.id)
	return ",".join(out)
