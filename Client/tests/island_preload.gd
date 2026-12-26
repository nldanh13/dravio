extends Node
## node Client/tools/check-island-preload.mjs [--gpu]


func _ready() -> void:
	# Cảnh đảo tự lưu góc nhìn. Chỉ dùng một hồ sơ thử mới, tách khỏi đảo đang chơi.
	var profile := OS.get_environment("WINGS_PRELOAD_PROFILE")
	if profile.is_empty() or ProjectSettings.globalize_path("user://").trim_suffix("/") != profile:
		push_error("Chạy bằng check-island-preload.mjs để tách hồ sơ thử đảo")
		get_tree().quit(1)
		return
	AudioManager.notification(NOTIFICATION_APPLICATION_PAUSED)
	Settings.reduced_motion = true
	var island := _open_island()
	if not await _check_scroll_priority(Session.state.dragons):
		get_tree().quit(1)
		return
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
	if DisplayServer.get_name() != "headless" and not await _close_during_portraits():
		get_tree().quit(1)
		return
	# Rời đảo giữa lượt nạp. Cho phép lấy nốt ảnh đang đọc trên luồng phụ.
	island = _open_island()
	if DisplayServer.get_name() == "headless":
		await get_tree().create_timer(2.8).timeout
	elif not await _card_before_preload():
		get_tree().quit(1)
		return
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
	island = _open_island()
	if not await _wait_until(func() -> bool: return _loaded(pending) == pending.size()):
		push_error("Mở lại đảo chỉ nạp được %d/%d ảnh" % [_loaded(pending), pending.size()])
		get_tree().quit(1)
		return
	if DisplayServer.get_name() != "headless":
		for dragon: DragonState in Session.state.dragons:
			if not Portraits._host._cells.has(Portraits.key(dragon)):
				push_error("Thiếu chân dung khi mở lại đảo " + dragon.species_id)
				get_tree().quit(1)
				return
		Router.clear()
		island.free()
		if not await _check_preserved():
			get_tree().quit(1)
			return
	print("island_preload: OK")
	get_tree().quit()


## Số ngoại hình vượt 100 ô trên tấm ảnh chung. Cuộn xuống rồi quay lại khi đã chụp xong.
func _check_preserved() -> bool:
	var state := Session.state
	state.account.hq_level = 25
	state.preserved.clear()
	for i in 120:
		var species := Catalog.p1().species("DRG_%03d" % (i % 30 + 1))
		var dragon := CodexScreen._sample(species, (i / 30 % 3) as DragonState.Age)
		dragon.id = "stored_%03d" % i
		if i >= 90:
			dragon.known_genes["base_color"] = "palette_b"
		state.preserved.append(dragon)
	var screen := DragonListScreen.new()
	screen._tab = "preserved"
	screen._shown = state.preserved.size()
	add_child(screen)
	var scroll := screen._scrolls["dragons_preserved"]
	var ok := true
	for bottom: bool in [false, true, false]:
		if bottom:
			if not await _fling(scroll):
				ok = false
		else:
			scroll.scroll_vertical = 0
		for frame in 4:
			await get_tree().process_frame
		var host := Portraits._host
		var done := await _wait_until(func() -> bool: return not host._busy)
		var wanted := Portraits.key(state.preserved[-1 if bottom else 0])
		var far := Portraits.key(state.preserved[0 if bottom else -1])
		if not done or not host._pictures.has(wanted) or host._pictures[wanted].get_ref() == null:
			push_error("Thiếu chân dung đang xem trong Khu bảo tồn " + wanted)
			ok = false
		if host._pictures.has(far) and host._pictures[far].get_ref() != null:
			push_error("Thẻ xa vùng cuộn vẫn giữ chân dung " + far)
			ok = false
	screen.free()
	return ok


## Kéo rồi để danh sách trượt tiếp. Tới cuối, các thẻ chưa có ảnh sẽ được chụp sau 150 ms.
func _fling(scroll: ScrollContainer) -> bool:
	var host := Portraits._host
	var before := host._cells.size()
	var limit := scroll.get_v_scroll_bar()
	scroll.scroll_started.emit()
	for step in range(1, 25):
		scroll.scroll_vertical = roundi((limit.max_value - limit.page) * step / 24.0)
		await get_tree().process_frame
	scroll.scroll_ended.emit()
	await get_tree().create_timer(0.1).timeout
	if host._cells.size() != before:
		push_error("Máy vẫn chụp thêm %d chân dung khi vuốt nhanh" % (host._cells.size() - before))
		return false
	return true


## Mẫu có bảy chân dung khác nhau. Đang chụp tấm đầu thì đóng đảo,
## nhưng một thẻ khác vẫn cần tấm cuối trong cùng hàng chờ.
func _close_during_portraits() -> bool:
	var island := _open_island()
	var dragons := Session.state.dragons
	var first := Portraits.key(dragons[0])
	if not await _wait_until(func() -> bool: return is_instance_valid(Portraits._host) and Portraits._host._cells.has(first)):
		push_error("Đảo không bắt đầu chụp chân dung")
		return false
	var host := Portraits._host
	var last := Portraits.key(dragons[-1])
	var keep := Portraits.image(dragons[-1], 100)
	var dropped := Portraits.image(dragons[1], 100)
	dropped.free()
	island.queue_free()
	Session.stop()
	var done := await _wait_until(func() -> bool: return not host._busy)
	var delivered := keep.texture is AtlasTexture and host._cells.has(last)
	keep.free()
	if not done or not delivered:
		push_error("Thẻ còn mở mất chân dung khi đảo đóng")
		return false
	for i: int in range(1, dragons.size() - 1):
		if host._cells.has(Portraits.key(dragons[i])):
			push_error("Vẫn dựng chân dung không còn người xem " + dragons[i].species_id)
			return false
	return true


## Mở lại đảo sau khi đã có ảnh đầu và cuối. Lúc máy đang chụp ảnh tiếp
## theo, mở thẻ của con áp chót rồi kiểm tra lượt chụp ngay sau đó.
func _card_before_preload() -> bool:
	var host := Portraits._host
	var dragons := Session.state.dragons
	var cached := host._cells.size()
	if not await _wait_until(func() -> bool: return host._cells.size() > cached):
		push_error("Đảo không chụp tiếp chân dung khi mở lại")
		return false
	var dropped := Portraits.image(dragons[2], 100)
	dropped.free()
	var card := Portraits.image(dragons[-2], 100)
	add_child(card)
	var wanted := Portraits.key(dragons[-2])
	var next := await _wait_until(func() -> bool: return host._cells.size() >= cached + 2)
	var prioritized := next and host._cells.has(wanted)
	var done := await _wait_until(func() -> bool: return not host._busy)
	var delivered := card.texture is AtlasTexture
	card.free()
	if not prioritized or not delivered or not done:
		push_error("Thẻ đang mở phải nhận chân dung ở lượt chụp kế tiếp")
		return false
	return true


## Ảnh ở hàng cuối phải lên trước các thẻ đã cuộn ra ngoài, dù tất cả vẫn ở trong cây.
func _check_scroll_priority(dragons: Array[DragonState]) -> bool:
	var host := Portraits.new()
	host._busy = true # Giữ lượt chụp để kiểm thứ tự cả khi không có GPU.
	var rows := UiKit.column(8)
	var first := UiKit.image(Art.species(dragons[0].species_id), 100)
	var last := UiKit.image(Art.species(dragons[1].species_id), 100)
	rows.add_child(first)
	rows.add_child(last)
	var list := UiKit.scroll(rows)
	list.size = Vector2(180, 100)
	add_child(list)
	host._serve(dragons[0], first)
	host._serve(dragons[1], last)
	await get_tree().process_frame
	await get_tree().process_frame
	var top := host._next_portrait() == Portraits.key(dragons[0])
	# Hai thẻ cùng hiện. Thẻ ở mép trên còn 28 px, thẻ dưới đã tới giữa khung.
	list.scroll_vertical = 72
	await get_tree().process_frame
	var area := list.get_global_rect()
	var overlap := area.intersects(first.get_global_rect()) and area.intersects(last.get_global_rect())
	var middle := host._next_portrait() == Portraits.key(dragons[1])
	list.scroll_vertical = int(list.get_v_scroll_bar().max_value)
	await get_tree().process_frame
	var bottom := host._next_portrait() == Portraits.key(dragons[1])
	list.scroll_vertical = 0
	await get_tree().process_frame
	var back := host._next_portrait() == Portraits.key(dragons[0])
	list.free()
	host.free()
	if not overlap or not middle:
		push_error("Chụp thẻ ở mép trước thẻ giữa vùng cuộn")
		return false
	if not top or not bottom or not back:
		push_error("Chưa ưu tiên thẻ rồng trong vùng cuộn (đầu %s, cuối %s, trở lại %s)" % [top, bottom, back])
		return false
	return true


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
	# Trên máy chậm, 15 giây thực có thể chưa đủ 2 giây trên đảo vì bài thử
	# chạy với --fixed-fps 60. Trên máy nhanh, luồng đọc ảnh vẫn cần thời gian thực.
	const TIMEOUT_SECONDS := 15
	var limit := Time.get_ticks_msec() + TIMEOUT_SECONDS * 1000
	var game_seconds_left := float(TIMEOUT_SECONDS)
	while not done.call() and (Time.get_ticks_msec() < limit or game_seconds_left > 0.0):
		await get_tree().process_frame
		game_seconds_left -= get_process_delta_time()
	return done.call()


func _open_island() -> IslandScene:
	Session.state = IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	Session.state.account.tutorial_done = true
	var island := preload("res://scenes/IslandScene.tscn").instantiate() as IslandScene
	add_child(island)
	return island
