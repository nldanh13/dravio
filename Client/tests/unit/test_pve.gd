extends TestCase
## Luật ra trận và phát lại. Dùng trận thật trong battle_reply.bin và nhật ký ngắn dựng tay.

const FIXTURE: String = "res://tests/fixtures/battle_reply.bin"
const NOW: int = 1800000000


func test_catalog_has_every_text_and_enemy() -> void:
	var catalog: PveCatalog = PveCatalog.p1()
	equal(catalog.stages.size(), 20, "stages")
	for stage: PveCatalog.Stage in catalog.stages:
		check(I18n.has_key("ui.arena." + stage.id) and I18n.has_key("ui.arena.desc." + stage.id), "text of " + stage.id)
		check(BattleArena.LOOKS.has(stage.environment), "look of " + stage.id)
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


func test_every_skill_has_an_effect_within_budget() -> void:
	check(BattleEffects.EMITTERS <= 20 and BattleEffects.EMITTERS * BattleEffects.BITS_EACH <= 300, "particle budget")
	var known: PackedStringArray = ["cone", "nova", "burst", "strike", "projectile", "beam", "pulse", "aura", "proc"]
	for id: String in (load(PveCatalog.PATH) as JSON).data["skills"]:
		check(known.has(PveCatalog.p1().skill(id).shape), id)
	var effects: BattleEffects = BattleEffects.new()
	Session.add_child(effects)
	for i: int in 60:
		effects.splash(Vector3.ZERO, BattleEffects.style("fire"), 1.0, 1.0)
		effects.star(Vector3.ZERO, 1.0, BattleEffects.style("ice"), 1.0)
	equal(effects.busy_count(), BattleEffects.EMITTERS + BattleEffects.SHEETS, "the pools never grow")
	effects.free()


func _team_battle() -> BattleState:
	var battle: BattleState = BattleState.new()
	battle.stage_id = "PVE_006"
	battle.team = ["A", "B"]
	battle.hp_max = {"A": 100, "B": 100}
	battle.enemy_maxima = [100, 100]
	battle.seconds = 60
	return battle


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
