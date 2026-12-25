extends TestCase


func test_a_battle_left_in_the_middle_is_offered_again() -> void:
	SeenItems._path = "user://test_battle_watch.cfg"
	DirAccess.remove_absolute(SeenItems._path)
	var state: IslandState = IslandState.new()
	state.account.uid = "watcher"
	state.account.tutorial_done = true
	_fight(state, 4, 1000)
	BattleWatch.open(state)
	equal(BattleWatch.pending(state, 1100), null, "old battles count as seen on a new device")

	_fight(state, 5, 2000)
	equal(BattleWatch.pending(state, 2010).sequence, 5, "the newest battle waits")
	BattleWatch._uid = "" # ứng dụng tắt rồi mở lại
	BattleWatch.open(state)
	equal(BattleWatch.pending(state, 2010).sequence, 5, "it still waits after a restart")
	var rows: Array[TodoRules.Item] = TodoRules.items(state, 2010)
	check(rows.any(func(row: TodoRules.Item) -> bool: return row.kind == TodoRules.Kind.BATTLE), "the to-do list offers it")
	equal(BattleWatch.pending(state, 2001 + BattleWatch.KEEP), null, "a day later it is only history")

	BattleWatch.close(state)
	equal(BattleWatch.pending(state, 2010), null, "watched")
	BattleWatch._uid = ""
	BattleWatch.open(state)
	equal(BattleWatch.pending(state, 2010), null, "watched, also after a restart")
	DirAccess.remove_absolute(SeenItems._path)
	SeenItems._path = SeenItems.PATH
	BattleWatch._uid = ""


func _fight(state: IslandState, sequence: int, at: int) -> void:
	var record: BattleRecord = BattleRecord.new()
	record.sequence = sequence
	record.played_at = at
	record.outcome = BattleState.new()
	record.outcome.stage_id = "PVE_001"
	record.outcome.events.append(BattleState.Event.new())
	state.pve.history.append(record)
