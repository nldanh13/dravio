extends Node
## node Client/tools/check-island-preload.mjs [--gpu]


func _ready() -> void:
	# Cảnh đảo tự lưu góc nhìn. Chỉ dùng một hồ sơ thử mới, tách khỏi đảo đang chơi.
	var profile := OS.get_environment("DRAVIO_PRELOAD_PROFILE")
	if profile.is_empty() or ProjectSettings.globalize_path("user://").trim_suffix("/") != profile:
		push_error("Chạy bằng check-island-preload.mjs để tách hồ sơ thử đảo")
		get_tree().quit(1)
		return
	AudioManager.notification(NOTIFICATION_APPLICATION_PAUSED)
	Settings.reduced_motion = true
	var island := _open_island()
	await get_tree().create_timer(1.2).timeout
	Router.clear()
	island.queue_free()
	Session.stop()
	await get_tree().process_frame
	# Chờ qua cả hai mốc nạp ảnh, kể cả khi không có GPU để chụp chân dung.
	var pending := Art._early()
	for key: String in Art._kept:
		pending.erase(key)
	await get_tree().create_timer(3.0).timeout
	for key: String in pending:
		if Art._kept.has(key):
			push_error("Đảo đã đóng vẫn nạp " + key)
			get_tree().quit(1)
			return
	# Rời đảo giữa lượt nạp. Cho phép lấy nốt ảnh đang đọc trên luồng phụ.
	island = _open_island()
	await get_tree().create_timer(2.8).timeout
	Router.clear()
	var before := _loaded(pending)
	if not await _wait_until(func() -> bool: return _loaded(pending) > before):
		push_error("Đảo mở chưa bắt đầu nạp ảnh")
		get_tree().quit(1)
		return
	var started := _loaded(pending)
	island.queue_free()
	Session.stop()
	await get_tree().process_frame
	if not await _wait_until(_idle.bind(pending)):
		push_error("Vẫn còn yêu cầu đọc ảnh sau khi đóng đảo")
		get_tree().quit(1)
		return
	var extra := _loaded(pending) - started
	if extra > 1 or started + 1 >= pending.size():
		push_error("Đã nạp %d ảnh trước khi đóng đảo, thêm %d ảnh sau khi đóng" % [started, extra])
		get_tree().quit(1)
		return

	# Phiên mới phải nạp tiếp đến hết, kể cả khi không có GPU.
	_open_island()
	var first := Portraits.key(Session.state.dragons[0])
	if not await _wait_until(func() -> bool: return _loaded(pending) == pending.size()):
		push_error("Mở lại đảo chỉ nạp được %d/%d ảnh" % [_loaded(pending), pending.size()])
		get_tree().quit(1)
		return
	if DisplayServer.get_name() != "headless" and (not is_instance_valid(Portraits._host) or not Portraits._host._cells.has(first)):
		push_error("Thiếu chân dung rồng trên đảo")
		get_tree().quit(1)
		return
	get_tree().quit()


func _loaded(paths: PackedStringArray) -> int:
	var count := 0
	for path: String in paths:
		if Art._kept.get(path) != null:
			count += 1
	return count


func _idle(paths: PackedStringArray) -> bool:
	for path: String in paths:
		if ResourceLoader.load_threaded_get_status(path) != ResourceLoader.THREAD_LOAD_INVALID_RESOURCE:
			return false
	return true


func _wait_until(done: Callable) -> bool:
	var limit := Time.get_ticks_msec() + 15000
	while not done.call() and Time.get_ticks_msec() < limit:
		await get_tree().process_frame
	return done.call()


func _open_island() -> IslandScene:
	Session.state = IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	Session.state.account.tutorial_done = true
	var island := preload("res://scenes/IslandScene.tscn").instantiate() as IslandScene
	add_child(island)
	return island
