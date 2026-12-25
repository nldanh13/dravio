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
	# Trên GPU, mở lại và kiểm tra tác vụ nạp trước vẫn hoạt động ở đảo mới.
	if DisplayServer.get_name() != "headless":
		_open_island()
		var first := Portraits.key(Session.state.dragons[0])
		await get_tree().create_timer(4.0).timeout
		var portrait_ready := is_instance_valid(Portraits._host) and Portraits._host._cells.has(first)
		var art_ready := false
		for key: String in pending:
			if Art._kept.has(key):
				art_ready = true
				break
		if not portrait_ready or not art_ready:
			push_error("Đảo đang mở không chuẩn bị chân dung hoặc ảnh giao diện")
			get_tree().quit(1)
			return
	get_tree().quit()


func _open_island() -> IslandScene:
	Session.state = IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	Session.state.account.tutorial_done = true
	var island := preload("res://scenes/IslandScene.tscn").instantiate() as IslandScene
	add_child(island)
	return island
