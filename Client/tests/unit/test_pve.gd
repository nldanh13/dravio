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
			check(model.get_child_count() > 5 and model.height > 0.5, "model of " + foe.enemy.id)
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
		check(not BattleReplay.caption(event).is_empty(), "caption")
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


func _event(tick: int, actor: String, target: String, amount: int, heal: bool = false) -> BattleState.Event:
	var event: BattleState.Event = BattleState.Event.new()
	event.tick = tick
	event.actor = actor
	event.target = target
	event.amount = amount
	event.heal = heal
	return event


static func _ids(dragons: Array[DragonState]) -> String:
	var out: PackedStringArray = []
	for dragon: DragonState in dragons:
		out.append(dragon.id)
	return ",".join(out)
