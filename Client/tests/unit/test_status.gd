extends TestCase


func test_only_pairs_in_the_team_react() -> void:
	var team: Array[DragonState] = [_dragon("a", "water"), _dragon("b", "wood")]
	equal(_ids(StatusRules.statuses(team)), "STS_005", "wood leaves nothing in battle")
	equal(_ids(StatusRules.reactions(team)), "")
	team.append(_dragon("c", "ice"))
	team.append(_dragon("d", "lightning"))
	equal(_ids(StatusRules.reactions(team)), "REA_001,REA_002")
	var freeze: Dictionary = StatusRules.reactions(team)[1]
	equal(StatusRules.source(str(freeze["status"])), "water")
	check(StatusRules.reaction_text(freeze).contains("1"), "one second")


func test_every_status_and_reaction_has_words() -> void:
	for row: Dictionary in Catalog.p1().battle_statuses:
		check(I18n.has_key("ui.status.effect." + str(row["id"])), str(row["id"]))
	for row: Dictionary in Catalog.p1().battle_reactions:
		check(I18n.has_key("ui.battle.reaction." + str(row["id"])), str(row["id"]))
		check(not StatusRules.source(str(row["status"])).is_empty(), "the status can happen")


func test_a_mark_is_told_apart_from_a_strike() -> void:
	var event: BattleState.Event = BattleState.Event.new()
	event.actor = "a"
	event.target = "enemy"
	event.skill_id = "REA_001"
	event.cast = true
	equal(StatusRules.caption(event), StatusRules.title("REA_001"))
	equal(preload("res://scripts/core/audio_manager.gd").battle_cue(event), -1)
	var battle: BattleState = BattleState.new()
	battle.team = ["a"]
	battle.events = [event, event]
	equal(StatusRules.played(battle).get("REA_001"), 2)
	event = BattleState.Event.new()
	event.skill_id = StatusRules.BLIND
	equal(StatusRules.caption(event), I18n.t("ui.status.missed"))
	event.skill_id = "STS_001"
	event.amount = 12
	check(StatusRules.caption(event).ends_with("-12"), "burning")


func test_marks_float_beside_the_strike_that_left_them() -> void:
	var battle: BattleState = BattleState.new()
	battle.team = ["a"]
	battle.hp_max = {"a": 100}
	battle.enemy_maxima = [100]
	battle.seconds = 60
	for row: Array in [["SKL_017", 10, false], ["STS_001", 0, true], ["STS_001", 12, false], [StatusRules.BLIND, 0, false]]:
		var event: BattleState.Event = BattleState.Event.new()
		event.tick = 5
		event.actor = "a"
		event.target = "enemy"
		event.enemy_index = 0
		event.skill_id = row[0]
		event.amount = row[1]
		event.cast = row[2]
		battle.events.append(event)
	var replay: BattleReplay = BattleReplay.new(battle)
	equal(replay.moves.size(), 1, "a mark is not a strike")
	equal(replay.moves[0].skill_id, "SKL_017", "a mark does not rename the skill")
	var words: PackedStringArray = []
	for note: BattleReplay.Note in replay.notes(replay.advance(5)):
		words.append(note.number() + note.word())
	equal(words, PackedStringArray(["-10", StatusRules.title("STS_001"), StatusRules.title("STS_001") + " -12", I18n.t("ui.status.missed")]))
	equal(replay.hp[1], 78, "burning takes health")


func test_a_link_joins_the_nearest_pair() -> void:
	var freeze: Dictionary = StatusRules.reaction("REA_002")
	var team: Array[DragonState] = [_dragon("a", "water"), null, _dragon("b", "water"), _dragon("c", "ice"), null]
	equal(StatusRules.link(freeze, team), Vector2i(2, 3))
	team[3] = null
	equal(StatusRules.link(freeze, team), Vector2i(-1, -1), "no ice, no link")


func test_the_result_names_who_set_it_off() -> void:
	var battle: BattleState = BattleState.new()
	battle.team = ["a", "b"]
	for actor: String in ["b", "enemy", "b", "a"]:
		var event: BattleState.Event = BattleState.Event.new()
		event.skill_id = "REA_002"
		event.actor = actor
		battle.events.append(event)
	equal(",".join(StatusRules.triggers(battle, "REA_002")), "b,a")


func _dragon(id: String, element: String) -> DragonState:
	var dragon: DragonState = DragonState.new()
	dragon.id = id
	dragon.element = element
	return dragon


static func _ids(rows: Array[Dictionary]) -> String:
	var out: PackedStringArray = []
	for row: Dictionary in rows:
		out.append(str(row["id"]))
	return ",".join(out)
