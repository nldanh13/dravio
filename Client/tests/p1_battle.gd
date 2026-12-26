extends "res://tests/ui_walk.gd"
## Lượt đầu đánh trên đảo mới. Lượt hai mở lại từ bản lưu của máy chủ và chỉ xem lịch sử.


func _ready() -> void:
	# Godot headless có thể mở khung vuông ngay cả khi dự án dùng 1280 × 720.
	var size := Vector2i(1280, 720)
	get_window().size = size
	await get_tree().process_frame
	if get_viewport().get_visible_rect().size != Vector2(size):
		printerr("Unexpected P1 battle viewport: ", get_viewport().get_visible_rect().size)
		get_tree().quit(1)
		return
	await super()


func _shot(title: String) -> void:
	if title == "boot":
		# Chờ MarginContainer xếp nút mã người chơi trước khi kiểm tra toàn bộ bố cục.
		await get_tree().process_frame
		if OS.get_cmdline_user_args().has("replay"):
			var version: Control = _main.get_node("%Version")
			var copy: HoldButton = _find(func(node: Node) -> bool: return node is HoldButton, version) as HoldButton
			if copy == null or not copy.is_visible_in_tree() or not version.get_global_rect().encloses(copy.get_global_rect()):
				_fail("Missing or misplaced player ID button after restart")
				return
	await super(title)


func _pve() -> void:
	await _fight_or_replay()
	# Sau khi bỏ qua trận, nhạc đảo và nhạc trận còn đang chuyển tiếp.
	# Khi đảo rời cây, Router.clear() có thể gọi lại nhạc và tiếng biển.
	AudioManager.notification(NOTIFICATION_APPLICATION_PAUSED)
	for child: Node in AudioManager.get_children():
		if child is AudioStreamPlayer:
			(child as AudioStreamPlayer).stop()
	await get_tree().process_frame
	await get_tree().process_frame


func _fight_or_replay() -> void:
	if Session.state == null:
		_fail("Missing island")
		return
	var state: IslandState = Session.state
	if (state.research.enabled or state.world.enabled or state.core.enabled
		or state.decor_enabled or state.genome_enabled or state.story_enabled
		or state.evolution_enabled or state.achievements_enabled
		or state.events_enabled or state.forge_enabled or state.scrolls_enabled
		or state.more_weekly or state.festival.enabled or state.layouts_enabled or state.mastery_enabled
		or state.statuses_enabled or state.second_forms_enabled or state.third_forms_enabled or state.form_gifts_enabled or state.branches_enabled or state.history_enabled or state.skill_sets_enabled or state.memories_enabled):
		_fail("Optional feature enabled in P1 battle or replay")
		return
	await _wait(0.6)
	Router.clear()
	await _wait(0.3)
	var gold: int = Session.state.balance("gold")
	if OS.get_cmdline_user_args().has("replay"):
		if not _one_win():
			_fail("First battle missing after reopening the island")
			return
		var sequence: int = Session._sequence
		Router.open("pve_history")
		await _wait(0.3)
		await _press(I18n.t("ui.replay.again"))
		await _until(func() -> bool: return Router.current() == "battle", "Saved battle did not open")
		Router.back()
		await _wait(0.3)
		await _press(I18n.t("ui.btn.close"))
		await _wait(0.3)
		if Router.current() != "pve_history" or Session._sequence != sequence or Session.state.balance("gold") != gold or not _one_win():
			_fail("Replay changed the island or did not return to history")
			return
		_record()
		return
	if not Session.state.pve.history.is_empty():
		_fail("Expected a fresh campaign")
		return
	Router.open("pve")
	await _wait(0.4)
	await _press(I18n.t("ui.pve.prepare"))
	await _wait(0.4)
	await _press(I18n.t("ui.prep.fight"))
	await _until(func() -> bool: return Router.current() == "battle", "First battle did not open")
	await _wait(1.6)
	await _press(I18n.t("ui.replay.skip"))
	await _wait(0.5)
	if not _one_win() or Session.state.balance("gold") <= gold:
		_fail("First battle did not give a single win and reward")
		return
	_record()


func _record() -> void:
	var state: IslandState = Session.state
	var battle: BattleRecord = state.pve.history[0]
	var file: FileAccess = FileAccess.open(OS.get_environment("P1_BATTLE_RESULT"), FileAccess.WRITE)
	if file == null:
		_fail("Cannot save test result")
		return
	file.store_string(JSON.stringify([state.account.uid, battle.sequence, battle.played_at,
		battle.outcome.stage_id, battle.outcome.events.size(), state.balance("gold"), state.pve.repeat_used]))
	file.close()


func _one_win() -> bool:
	var pve: PveProgress = Session.state.pve
	if not pve.first_wins.has("PVE_001") or pve.history.size() != 1:
		return false
	var battle: BattleState = pve.history[0].outcome
	return battle != null and battle.stage_id == "PVE_001" and battle.win and not battle.events.is_empty()
