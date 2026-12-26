extends "res://tests/ui_walk.gd"
## Trên đảo P1 mới, hồ sơ rồng phải dùng được cả khi tab tiến hóa bị ẩn.


func _ready() -> void:
	# Godot headless có thể bỏ qua --resolution. Đo cửa sổ trước khi Main tạo giao diện.
	for arg: String in OS.get_cmdline_user_args():
		if arg.begins_with("size="):
			var parts: PackedStringArray = arg.trim_prefix("size=").split("x")
			var target := Vector2i(parts[0].to_int(), parts[1].to_int())
			get_window().size = target
			await get_tree().process_frame
			var viewport_size: Vector2 = get_viewport().get_visible_rect().size
			print("P1 window ", get_window().size, " viewport ", viewport_size)
			if get_window().size != target or not is_equal_approx(viewport_size.aspect(), Vector2(target).aspect()):
				printerr("P1 viewport does not match ", target)
				get_tree().quit(1)
				return
	# Lượt chơi kiểm rồng ngáp và bật rồi tắt tương phản cao. Máy chạy thử có thể
	# yêu cầu giảm chuyển động hoặc đã bật tương phản cao ngay từ đầu.
	Settings.reduced_motion = false
	Settings.set_high_contrast(false)
	await super()


func _pinch() -> void:
	# Với chữ lớn, thẻ Nhà chính có thể phủ cả hai vị trí đặt ngón tay.
	var card: BottomCard = _find(func(node: Node) -> bool: return node is BottomCard)
	if card != null and card.visible:
		await _tap(card._close.get_global_rect().get_center())
		await _until(func() -> bool: return not card.visible, "The HQ card still covers the island")
	await super()


func _profile() -> void:
	Router.open("dragons")
	await _wait(0.2)
	await _press_named(Session.state.dragons[0].display_name(I18n.locale))
	await _until(func() -> bool: return Router.current() == "dragon" and Session.state.quests.daily.has(DragonScreen.VISIT), "Dragon profile did not record a visit")
	await _shot("screen_dragon")
	var evolution: String = I18n.t("ui.dprof.tab.evo")
	if _find(func(node: Node) -> bool: return node is Button and node.text == evolution and node.is_visible_in_tree()) != null:
		_fail("Evolution tab visible on a new P1 island")
	for tab: String in ["overview", "skills", "gear", "genes"]:
		await _press(I18n.t("ui.dprof.tab." + tab))
		await _wait(0.1)
	if not _has_heading("ui.gene.elements"):
		_fail("Missing elements section on the Genes tab")
	if _has_heading("ui.gene.personality"):
		_fail("Personality section visible on a new P1 island")
	Router.back()
	if Router.current() != "dragons":
		_fail("Back did not return to the dragon list")
	Router.back()


func _has_heading(key: String) -> bool:
	var heading: String = I18n.t(key)
	return _find(func(node: Node) -> bool: return node is Label and node.text == heading and node.is_visible_in_tree()) != null
