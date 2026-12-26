extends Node
## node Client/tools/check-island-framing.mjs [--gpu]
## Hoặc godot --headless --path Client res://tests/island_framing.tscn

var _failures: int = 0


func _ready() -> void:
	var camera: IslandCamera = preload("res://scripts/world/island_framing.gd").new()
	var host := SubViewport.new()
	host.size = Vector2i(1280, 720)
	add_child(host)
	host.add_child(camera)
	var centre := IslandCamera.CENTER
	var corner := Vector3(1.5, 0, 1.5)
	var original := IslandCamera.new()
	host.add_child(original)
	var frames: Dictionary[Vector2i, float] = {
		Vector2i(1024, 768): 0.20,
		Vector2i(1280, 720): 0.20,
		Vector2i(1440, 720): 0.205,
		Vector2i(1600, 720): 0.205,
		Vector2i(2340, 1080): 0.205,
		Vector2i(2400, 1080): 0.205,
	}
	for frame: Vector2i in frames:
		camera._set_view(centre, IslandCamera.START_DISTANCE)
		host.size = frame
		await get_tree().process_frame
		var width := camera.unproject_position(centre + corner).distance_to(camera.unproject_position(centre - corner))
		var initial := original.unproject_position(centre + corner).distance_to(original.unproject_position(centre - corner))
		_check(width < initial, "Mức mở đảo không nhỏ hơn camera gốc ở %s" % frame)
		_check(absf(width - frame.y * frames[frame]) < 0.5, "Sai tỉ lệ ở %s" % frame)
		_check(is_equal_approx(host.scaling_3d_scale, 1.0), "Thay độ phân giải 3D")
		camera._zoom(1.0, Vector2(frame) * 0.5)
		_check(camera.distance() == IslandCamera.START_DISTANCE, "Chỉ kéo ngang mà đổi cự ly")
		var finger := Vector2(frame) * Vector2(0.43, 0.52)
		var anchor := camera.ground_at(finger)
		camera._zoom(0.88, finger)
		_check(camera.ground_at(finger).distance_to(anchor) < 0.001, "Lệch điểm chạm ở %s" % frame)
		# Tách hoặc chụm hai ngón phải phóng ảnh theo đúng tỉ lệ ở cả hai phía mức mở đảo.
		for start: float in [40.0, IslandCamera.START_DISTANCE, 68.0]:
			for factor: float in [0.8, 1.25]:
				camera._set_view(centre, start)
				var middle := Vector2(frame) * 0.5
				var before := camera.unproject_position(centre + corner)
				camera._zoom(factor, middle)
				var expected := middle + (before - middle) / factor
				var actual := camera.unproject_position(centre + corner)
				var error := actual.distance_to(expected)
				_check(error < 0.1, "Lệch %.2f px ở %s, cự ly %s, hệ số %s" % [error, frame, start, factor])
		camera._zoom(0.01, finger)
		_check(is_equal_approx(camera.distance(), IslandCamera.NEAR_DISTANCE), "Vượt cận gần")
		camera._zoom(10.0, finger)
		_check(is_equal_approx(camera.distance(), IslandCamera.FAR_DISTANCE), "Vượt cận xa")
		var last := INF
		for step in range(28, 111):
			camera._set_view(centre, float(step))
			var now := camera.unproject_position(centre + corner).distance_to(camera.unproject_position(centre - corner))
			_check(now < last, "Đảo đổi chiều thu phóng ở %d" % step)
			last = now
			if step == 28 or step >= 84:
				_check(is_equal_approx(camera.fov, 20.0), "Đổi góc nhìn cận hoặc toàn đảo")
	host.free()
	await _check_isolated_island()
	if _failures == 0:
		print("island_framing: OK 6 khung hình, 36 lần thu phóng, điểm chạm, giới hạn camera và tên công trình")
	get_tree().quit(0 if _failures == 0 else 1)


func _check_isolated_island() -> void:
	var profile := OS.get_environment("DRAVIO_FRAMING_PROFILE")
	if not profile.is_empty():
		if ProjectSettings.globalize_path("user://").trim_suffix("/") != profile:
			_check(false, "Sai thư mục hồ sơ thử đảo")
			return
		await _check_building_labels()
		return
	# Lệnh Godot trực tiếp chỉ đổi user:// khi không có GPU ghi bộ nhớ đệm.
	if DisplayServer.get_name() != "headless":
		_check(false, "Chạy node Client/tools/check-island-framing.mjs --gpu để tách hồ sơ trước khi mở Godot")
		return
	# Cảnh đảo tự lưu góc nhìn và đồ đã xem. Chỉ chạy với thư mục trống riêng.
	const USER_DIR := "application/config/custom_user_dir_name"
	var current: String = ProjectSettings.get_setting(USER_DIR)
	var name := "framing_%d_%d" % [OS.get_process_id(), Time.get_ticks_usec()]
	var path := ProjectSettings.globalize_path("user://").path_join(name)
	ProjectSettings.set_setting(USER_DIR, current.path_join(name))
	if ProjectSettings.globalize_path("user://").trim_suffix("/") != path or DirAccess.dir_exists_absolute(path) or DirAccess.make_dir_absolute(path) != OK:
		ProjectSettings.set_setting(USER_DIR, current)
		_check(false, "Không tách được hồ sơ thử đảo")
		return
	await _check_building_labels()
	for file: String in DirAccess.get_files_at(path):
		DirAccess.remove_absolute(path.path_join(file))
	DirAccess.remove_absolute(path)
	ProjectSettings.set_setting(USER_DIR, current)


func _check_building_labels() -> void:
	# Không khởi chạy nhạc đảo hoặc tiếng mở bảng trong cảnh kiểm tra khung hình.
	AudioManager.notification(NOTIFICATION_APPLICATION_PAUSED)
	var state := IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	state.account.tutorial_done = true
	state.account.hq_level = Hud.CODEX_HQ
	Session.state = state
	Settings.reduced_motion = true
	var island := preload("res://scenes/IslandScene.tscn").instantiate() as IslandScene
	add_child(island)
	await get_tree().process_frame
	await get_tree().process_frame
	var camera := island._camera
	var hud := island._hud
	var hall := island._buildings[state.building_of_type(IslandState.HQ).id]
	camera.focus_on(hall.position, IslandCamera.START_DISTANCE)
	_check(hall._label.visible, "Thiếu tên Nhà chính ở giữa màn hình")
	var point := hud._resources.get_global_rect().get_center()
	var anchor := hall.label_anchor()
	var hit: Vector3 = Plane(Vector3.UP, anchor.y).intersects_ray(camera.project_ray_origin(point), camera.project_ray_normal(point))
	camera.focus_on(hall.position + anchor - hit)
	_check(hud.covers(camera.unproject_position(anchor)) and not hall._label.visible, "Chưa đặt tên dưới thanh tài nguyên")
	Router.open("quests")
	state.revision += 1
	Session.state_changed.emit(state)
	Router.back()
	await get_tree().process_frame
	_check(hud.is_visible_in_tree() and not hall._label.visible, "Tên hiện xuyên qua thanh tài nguyên khi đóng Nhiệm vụ")
	island._on_language(I18n.locale)
	await get_tree().process_frame
	_check(not hall._label.visible, "Tên hiện xuyên qua thanh tài nguyên sau khi dựng lại HUD")
	camera.focus_on(hall.position)
	_check(hall._label.visible, "Tên không hiện lại khi kéo đảo")
	# Đưa tên Nhà chính trùng với chữ dưới nút Hộp thư, rồi dưới nút Xây.
	var mail: Label = hud._side.get_child(1).get_child(-1)
	var build: Label = hud._nav.get_child(-1).get_child(-1)
	for caption: Label in [mail, build]:
		camera.focus_on(hall.position, IslandCamera.NEAR_DISTANCE)
		# Cửa sổ headless có thể vuông. Để tên chồng nút nhưng vẫn đủ chỗ khi nút ẩn.
		var caption_rect := caption.get_global_rect()
		point = caption_rect.get_center()
		point.x = minf(point.x, hud.get_global_rect().end.x - hall.label_half_size.x / camera.pixel_unit() - 1.0)
		_check(caption_rect.has_point(point), "Điểm thử nằm ngoài nút " + caption.text)
		hit = Plane(Vector3.UP, anchor.y).intersects_ray(camera.project_ray_origin(point), camera.project_ray_normal(point))
		camera.focus_on(hall.position + anchor - hit)
		_check(caption.is_visible_in_tree() and camera.unproject_position(anchor).distance_to(point) < 1.0, "Chưa đặt tên dưới " + caption.text)
		_check(not hall._label.visible, "Tên công trình đè lên " + caption.text)
	hud.set_bottom_visible(false)
	_check(hall._label.visible, "Nút Xây đã ẩn vẫn che tên công trình")
	hud.set_bottom_visible(true)
	_check(not hall._label.visible, "Nút Xây hiện lại bị chồng chữ")
	var goal := hud._goal.get_global_rect()
	var nav := hud._nav.get_global_rect()
	_check(hud.covers(goal.get_center()), "Tên công trình có thể lẫn vào mục tiêu")
	if nav.position.x - goal.end.x > 80.0:
		var gap := Vector2((goal.end.x + nav.position.x) / 2, goal.get_center().y)
		_check(not hud.covers(gap), "Khoảng trống giữa hai dải nút cũng che tên nhà")
	camera.focus_on(hall.position, IslandCamera.START_DISTANCE)
	_check(hall._label.visible, "Thiếu tên sau khi kéo khỏi nút Xây")
	# Tâm tên kho nằm ngoài dải nút nhưng cuối dòng vẫn phủ lên chữ Hộp thư.
	var store := island._buildings[state.building_of_type(LedgerScreen.STORAGE).id]
	var title := store._label.text
	anchor = store.label_anchor()
	var clear_gap := roundi(get_viewport().get_visible_rect().size.y * 0.12)
	for gap_x: int in [32, clear_gap]:
		camera.focus_on(store.position, IslandCamera.NEAR_DISTANCE)
		point = Vector2(hud._side.get_global_rect().position.x - gap_x, mail.get_global_rect().get_center().y)
		hit = Plane(Vector3.UP, anchor.y).intersects_ray(camera.project_ray_origin(point), camera.project_ray_normal(point))
		camera.focus_on(store.position + anchor - hit)
		_check(camera.unproject_position(anchor).distance_to(point) < 1.0, "Chưa đặt tên kho sát Hộp thư")
		_check(store._label.visible == (gap_x == clear_gap), "Sai khoảng trống giữa tên kho và Hộp thư ở %d" % gap_x)
	# Cùng vị trí, tên dài thêm do công trình đang tạm nghỉ.
	store.set_label(title + " · " + I18n.t("ui.crew.pause"))
	island._fit_labels()
	_check(not store._label.visible, "Chưa tính lại độ rộng tên khi trạng thái công trình thay đổi")
	store.set_label(title)
	island._fit_labels()
	_check(store._label.visible, "Tên kho đã ngắn lại vẫn bị ẩn")
	_check_done_mark(island, store)
	await _check_card_pan(island, store, island._dragons[state.dragons[0].id].target())
	await _check_walking_dragon(island, island._dragons[state.dragons[0].id])
	await _check_card_labels(island, hall, island._dragons[state.dragons[0].id].target())
	# Chữ 3D nằm trên đảo nhưng cả dòng phải lọt trong vùng an toàn của HUD.
	anchor = hall.label_anchor()
	for inset: float in [0.0, 90.0]:
		island._hud_host.offset_left = inset
		await get_tree().process_frame
		camera.focus_on(hall.position, IslandCamera.NEAR_DISTANCE)
		var half := hall.label_half_size / camera.pixel_unit()
		var safe := hud.get_global_rect()
		_check(is_equal_approx(safe.position.x, inset), "Chưa áp lề trái của vùng an toàn")
		for fits: bool in [false, true]:
			camera.focus_on(hall.position)
			point = Vector2(inset + (half.x + 5.0 if fits else 5.0), safe.get_center().y)
			hit = Plane(Vector3.UP, anchor.y).intersects_ray(camera.project_ray_origin(point), camera.project_ray_normal(point))
			camera.focus_on(hall.position + anchor - hit)
			_check(camera.unproject_position(anchor).distance_to(point) < 1.0, "Chưa đặt tên sát mép trái")
			_check(hall._label.visible == fits, "Tên bị cắt hoặc không hiện lại ở lề %d, đủ chỗ %s" % [inset, fits])
	island._hud_host.offset_left = 0.0
	await _check_card_resize(island, store)
	await _check_nearby_labels(island, store)
	_check_harvest_targets(island)
	await _check_harvest_flights(island)
	island.free()
	Session.state = null


func _label_rect(camera: IslandCamera, view: BuildingView) -> Rect2:
	var offset := view._label.offset * Vector2(1, -1) * view._label.pixel_size / camera.pixel_unit()
	var center := camera.unproject_position(view.label_anchor()) + offset
	var half := view.label_half_size / camera.pixel_unit()
	return Rect2(center - half, half * 2.0)


func _check_nearby_labels(island: IslandScene, store: BuildingView) -> void:
	var original := get_window().size
	get_window().size = Vector2i(1280, 720)
	await get_tree().process_frame
	var camera := island._camera
	var wood := island._buildings["B_LUMBER"]
	var cell := Vector2i(28, 25)
	_check(BuildRules.can_place(Catalog.p1().building(wood.type_id), cell, Session.state, wood.building_id), "Ô sát kho bị chắn")
	var title := store._label.text
	store.set_label(title + " · " + I18n.t("ui.crew.pause"))
	camera.focus_on(store.position, IslandScene.LABEL_DISTANCE)
	island._start_moving(wood.building_id, false)
	island._move_ghost(cell)
	for depth: float in [IslandScene.LABEL_DISTANCE, IslandCamera.NEAR_DISTANCE, IslandCamera.START_DISTANCE]:
		if depth != IslandScene.LABEL_DISTANCE:
			camera.focus_on(store.position, depth)
		_check(wood._label.visible and store._label.visible, "Mất tên xưởng hoặc kho ở cự ly %s" % depth)
		_check(not _label_rect(camera, wood).intersects(_label_rect(camera, store)), "Tên xưởng chồng lên trạng thái kho ở cự ly %s" % depth)
		if depth == IslandCamera.NEAR_DISTANCE:
			_check(wood._label.offset == Vector2.ZERO and store._label.offset == Vector2.ZERO, "Đã nhìn gần mà tên vẫn lệch")
	island._card.close()
	store.set_label(title)
	island._fit_labels()
	_check(wood._label.offset == Vector2.ZERO and store._label.offset == Vector2.ZERO, "Hủy dời nhà chưa trả tên về chỗ cũ")
	_check_bubble_labels(island, store)
	get_window().size = original


func _check_bubble_labels(island: IslandScene, store: BuildingView) -> void:
	var camera := island._camera
	var farm := Session.state.building_of_type(IslandState.FARM)
	var original := farm.carry_milli
	farm.carry_milli = farm.buffer_cap * 1000
	Session.state.work_pauses[store.building_id] = WorkPause.new()
	island._refresh_buildings()
	camera.focus_on(store.position, IslandScene.LABEL_DISTANCE)
	island._start_moving(farm.id, false)
	# Một vị trí còn chỗ ở dòng trên. Vị trí sau chắn cả hai dòng nhưng còn chỗ bên cạnh.
	for cell: Vector2i in [Vector2i(28, 23), Vector2i(28, 25)]:
		_check(BuildRules.can_place(Catalog.p1().building(farm.type_id), cell, Session.state, farm.id), "Ô thử nông trại bị chắn")
		island._move_ghost(cell)
		var center := island._bubbles[farm.id]
		var box := _label_rect(camera, store)
		var radius := BubbleLayout.diameter(camera.distance()) / 2.0
		_check(store._label.visible, "Mất tên kho dù vẫn còn chỗ ở %s" % cell)
		_check(center.distance_to(center.clamp(box.position, box.end)) >= radius, "Bong bóng che tên kho ở %s" % cell)
		_check(island._bubble_at(center) == island._buildings[farm.id].target, "Mất vùng chạm thu hoạch cạnh kho")
	island._card.close()
	_check(store._label.visible and store._label.offset == Vector2.ZERO, "Tên kho vẫn lệch sau khi hủy dời nông trại")
	Session.state.work_pauses.erase(store.building_id)
	farm.carry_milli = original
	island._refresh_buildings()


func _check_harvest_after_shaking(island: IslandScene, view: BuildingView) -> void:
	# S20 §9. Kéo đảo lúc mất mạng, ngay khi bong bóng đang lắc sang bên.
	var camera := island._camera
	var reduced := Settings.reduced_motion
	Settings.reduced_motion = false
	view.refuse()
	Settings.reduced_motion = reduced
	view._shaking.custom_step(0.06)
	camera._set_view(view.position + Vector3(0.6, 0, 0.2), IslandCamera.NEAR_DISTANCE)
	var pushed := camera.unproject_position(view._plate.global_position)
	view._shaking.custom_step(0.35)
	var center := camera.unproject_position(view._plate.global_position)
	var direction := center.direction_to(pushed)
	var radius := BubbleLayout.diameter(camera.distance()) * 0.5
	_check(center.distance_to(pushed) > 2.0, "Bong bóng không lắc khi mất mạng")
	_check(island._bubble_at(center - direction * (radius - 1.0)) == view.target, "Chạm hụt mép bong bóng sau khi lắc")
	_check(island._bubble_at(center + direction * (radius + 1.0)) != view.target, "Vùng trống vẫn nhận thu hoạch sau khi lắc")


func _check_harvest_targets(island: IslandScene) -> void:
	var farm := Session.state.building_of_type(IslandState.FARM)
	farm.carry_milli = farm.buffer_cap * 1000
	island._refresh_buildings()
	var view := island._buildings[farm.id]
	_check_harvest_after_shaking(island, view)
	var home := view.position
	var camera := island._camera
	camera.focus_on(home, IslandCamera.START_DISTANCE)
	island._start_moving(farm.id, false)
	island._move_ghost(Vector2i(farm.x + 5, farm.y - 5))
	# Kéo đảo trong lúc chọn chỗ làm vùng chạm đi theo hình xem trước.
	camera.focus_on((home + view.position) * 0.5)
	var preview := camera.unproject_position(view.bubble_anchor())
	island._card.close()
	var restored := camera.unproject_position(view.bubble_anchor())
	_check(view.position == home and view.has_bubble(), "Nông trại chưa về chỗ cũ sau khi hủy")
	_check(island._bubble_at(restored) == view.target, "Chạm hụt bong bóng khi hủy dời nông trại")
	_check(island._bubble_at(preview) != view.target, "Ô xem trước vẫn nhận thu hoạch sau khi hủy")

	# Lệnh đã gửi, hình đứng ở ô mới trong khi chờ ảnh đảo. Không nối tới máy chủ.
	camera.focus_on(home, IslandCamera.START_DISTANCE)
	restored = camera.unproject_position(view.bubble_anchor())
	island._start_moving(farm.id, false)
	island._move_ghost(Vector2i(farm.x + 5, farm.y - 5))
	preview = camera.unproject_position(view.bubble_anchor())
	island._placing.send = func(_cell: Vector2i, _turn: int) -> bool: return true
	island._confirm_placing()
	_check(island._bubble_at(preview) == view.target, "Chạm hụt bong bóng khi đang chờ lệnh dời")
	_check(island._bubble_at(restored) != view.target, "Ô cũ vẫn nhận thu hoạch sau khi dời")


func _check_harvest_flights(island: IslandScene) -> void:
	# S20 §8. Đặt hai nơi sản xuất sát nhau để bong bóng phải dạt ra khi nhìn toàn đảo.
	var farm := Session.state.building_of_type(IslandState.FARM)
	var wood := Session.state.building("B_LUMBER")
	var original := get_window().size
	get_window().size = Vector2i(1280, 720)
	await get_tree().process_frame
	var cell := Vector2i(farm.x - 1, farm.y - 3)
	_check(BuildRules.can_place(Catalog.p1().building(wood.type_id), cell, Session.state, wood.id), "Ô thử xưởng gỗ bị chắn")
	wood.x = cell.x
	wood.y = cell.y
	for producer: BuildingState in [farm, wood]:
		producer.carry_milli = producer.buffer_cap * 1000
	island._sync_buildings(Session.state)
	var camera := island._camera
	var view := island._buildings[farm.id]
	camera._set_view(view.position, IslandCamera.FAR_DISTANCE)
	var starts: Array[Vector2] = [island._bubbles[farm.id], island._bubbles[wood.id]]
	_check(starts[0].distance_to(camera.unproject_position(view.bubble_anchor())) > 1.0, "Chưa tách hai bong bóng")

	# GameSession phát ảnh đảo mới trước biên nhận. Lúc nhận, cả hai bong bóng đã ẩn.
	var after := IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	after.revision = Session.state.revision + 1
	after.account.tutorial_done = true
	after.account.hq_level = Hud.CODEX_HQ
	after.building(wood.id).x = wood.x
	after.building(wood.id).y = wood.y
	Session.state = after
	Session.state_changed.emit(after)
	_check(not island._bubbles.has(farm.id) and not island._bubbles.has(wood.id), "Còn bong bóng sau khi thu")
	var receipt := CommandReceipt.new()
	receipt.accepted = true
	receipt.buildings_collected = starts.size()
	var hud := island._hud
	var first := hud.get_child_count()
	var reduced := Settings.reduced_motion
	Settings.reduced_motion = false
	Session.receipt_received.emit(receipt)
	Settings.reduced_motion = reduced
	get_window().size = original
	_check(hud.get_child_count() == first + starts.size(), "Thiếu biểu tượng khi thu nhiều công trình")
	if hud.get_child_count() != first + starts.size():
		return
	for i: int in starts.size():
		var icon := hud.get_child(first + i) as TextureRect
		_check(icon != null and icon.get_global_rect().get_center().distance_to(starts[i]) < 0.1, "Biểu tượng %d bay lệch tâm bong bóng" % i)


func _check_card_resize(island: IslandScene, store: BuildingView) -> void:
	var camera := island._camera
	var window := get_window()
	var original := window.size
	window.size = Vector2i(1600, 720)
	await get_tree().process_frame
	camera.focus_on(store.position, IslandCamera.START_DISTANCE)
	island._on_target(store.target)
	# Đưa kho sát cạnh phải, rồi chỉ đổi khung hình mà không kéo đảo.
	camera.focus_on(store.position + (store.position - camera.ground_at(Vector2(1552, 360))))
	await get_tree().process_frame
	_check(island._card.visible and camera.is_position_in_frustum(store.position), "Chưa đặt kho sát mép phải")
	var saved := camera.view()
	window.size = Vector2i(1480, 720)
	await get_tree().process_frame
	await get_tree().process_frame
	_check(not camera.is_position_in_frustum(store.position) and island._card.visible, "Kho còn một phần trong khung hẹp phải giữ thẻ")
	window.size = Vector2i(1280, 720)
	await get_tree().process_frame
	await get_tree().process_frame
	_check(camera.view() == saved, "Đổi khung hình lại đổi tâm hoặc cự ly")
	_check(not island._card.visible and island._hud._nav.visible and store._halo == null, "Thẻ kho còn che nút khi khung hình thu hẹp")
	window.size = original


func _check_card_pan(island: IslandScene, store: BuildingView, dragon: WorldTarget) -> void:
	var camera := island._camera
	var card := island._card
	var away := IslandCamera.CENTER + Vector3(18, 0, 18)
	for target: WorldTarget in [store.target, dragon]:
		camera.focus_on(target.global_position, IslandCamera.NEAR_DISTANCE)
		island._on_target(target)
		_check(card.visible and not island._hud._nav.visible, "Chưa mở thẻ nhanh")
		# Tâm ở mép màn, một phần vật vẫn còn trong khung.
		var edge := camera.get_viewport().get_visible_rect().size * Vector2(0.5, 0.0)
		camera.focus_on(target.global_position + (target.global_position - camera.ground_at(edge)))
		await get_tree().process_frame
		_check(card.visible, "Đóng thẻ khi vật còn ở mép")
		# Hai ngón có thể đưa vật ra ngoài rồi vào lại trong cùng khung hình.
		camera.focus_on(away)
		camera.focus_on(target.global_position)
		await get_tree().process_frame
		_check(card.visible, "Đóng thẻ theo vị trí trung gian khi thu phóng")
		camera.focus_on(away)
		await get_tree().process_frame
		_check(not card.visible and island._hud._nav.visible and store._halo == null, "Thẻ hoặc viền còn sau khi kéo vật khỏi màn")
		card.close()
	# Từ Nhiệm vụ, thẻ mở ngay khi camera còn đang đi tới kho.
	island._show_building(store.building_id)
	camera.focus_on(away - Vector3(1, 0, 1))
	await get_tree().process_frame
	_check(card.visible, "Đóng thẻ trước khi tới kho")
	camera.focus_on(store.position)
	await get_tree().process_frame
	_check(card.visible, "Thiếu thẻ khi tới kho")
	camera.focus_on(away)
	await get_tree().process_frame
	_check(not card.visible, "Đã kéo khỏi kho sau khi tới từ Nhiệm vụ")
	card.close()
	camera.focus_on(dragon.global_position)
	island._on_target(dragon)
	card.show_sending(dragon.id)
	camera.focus_on(away)
	await get_tree().process_frame
	_check(card.visible and card.sending == dragon.id, "Kéo tới nơi giao việc lại đóng thẻ rồng")
	card.close()
	camera.focus_on(store.position)
	island._show_building(store.building_id)
	island._start_moving(store.building_id)
	camera.focus_on(away)
	await get_tree().process_frame
	_check(card.visible and camera.placing, "Kéo sang nơi khác lại hủy dời kho")
	card.close()


func _check_walking_dragon(island: IslandScene, dragon: DragonView) -> void:
	var camera := island._camera
	var card := island._card
	var start := dragon.position
	camera.focus_on(dragon.global_position, IslandCamera.NEAR_DISTANCE)
	island._on_target(dragon.target())
	await get_tree().process_frame
	var saved := camera.view()
	var left := Vector2(0.0, camera.get_viewport().get_visible_rect().size.y * 0.5)
	var edge := camera.ground_at(left)
	dragon.position = edge - camera.basis.x * 0.1
	await get_tree().process_frame
	await get_tree().process_frame
	_check(card.visible, "Đóng thẻ khi rồng mới đi qua một phần mép màn")
	dragon.position = edge - camera.basis.x * 3.0
	await get_tree().process_frame
	await get_tree().process_frame
	_check(not card.visible and island._hud._nav.visible, "Rồng đã đi khuất nhưng thẻ vẫn che thanh điều hướng")
	_check(camera.view() == saved, "Máy quay tự di chuyển theo rồng")
	card.close()
	dragon.position = start
	island._on_target(dragon.target())
	card.show_sending(dragon.dragon_id)
	dragon.position = edge - camera.basis.x * 3.0
	await get_tree().process_frame
	await get_tree().process_frame
	_check(card.visible and card.sending == dragon.dragon_id, "Rồng đi xa làm mất lựa chọn nơi giao việc")
	card.close()
	dragon.position = start


func _check_done_mark(island: IslandScene, store: BuildingView) -> void:
	var camera := island._camera
	for depth: float in [IslandCamera.NEAR_DISTANCE, IslandCamera.START_DISTANCE, IslandCamera.FAR_DISTANCE]:
		camera.focus_on(store.position, depth)
		store.finish()
		var center := store._done.global_position
		var point := camera.unproject_position(center)
		var inside := camera.unproject_position(center + camera.basis.x * 0.65)
		var outside := camera.unproject_position(center + camera.basis.x * 0.85)
		_check(island._bubble_at(inside) == store.target, "Chạm hụt sát mép dấu hoàn thành ở %s" % depth)
		_check(island._bubble_at(outside) != store.target, "Dấu hoàn thành chiếm cả vùng bên ngoài ở %s" % depth)
		store.set_bubble("gold")
		_check(island._bubble_at(point) != store.target, "Dấu đã ẩn vẫn nhận chạm")
		store.set_bubble("")
		camera._forget_taps()
		camera._tap(point)
		_check(store._done == null and store._halo != null and island._card.visible, "Chạm dấu hoàn thành chưa mở kho ở %s" % depth)
		_check(island._bubble_at(point) != store.target, "Đã xem kho nhưng dấu vẫn nhận chạm")
		island._card.close()


func _check_card_labels(island: IslandScene, hall: BuildingView, dragon: WorldTarget) -> void:
	var camera := island._camera
	var card := island._card
	island._on_target(dragon)
	for frame: int in 3:
		await get_tree().process_frame
	var panel := card.get_global_rect()
	var button := card._close.get_global_rect()
	card.close()
	var middle := panel.get_center().x
	var points: Array[Vector2] = [
		Vector2(middle, panel.position.y - 2.0),
		button.position + Vector2(-5.0, 6.0),
		Vector2(middle, button.position.y + 6.0),
	]
	var anchor := hall.label_anchor()
	for i: int in points.size():
		camera.focus_on(hall.position, IslandCamera.NEAR_DISTANCE)
		var point := points[i]
		var hit: Vector3 = Plane(Vector3.UP, anchor.y).intersects_ray(camera.project_ray_origin(point), camera.project_ray_normal(point))
		camera.focus_on(hall.position + anchor - hit)
		_check(hall._label.visible and camera.unproject_position(anchor).distance_to(point) < 1.0, "Thiếu tên trước khi mở thẻ %d" % i)
		# Không di chuyển camera sau khi mở hoặc đóng thẻ.
		island._on_target(dragon)
		await get_tree().process_frame
		_check(card.visible and hall._label.visible == (i == 2), "Sai vùng che tên của thẻ rồng %d" % i)
		if i == 1:
			# Thẻ rộng ra thì nút đóng đi theo góc phải, không còn che chữ.
			var initial := card.custom_minimum_size
			card.custom_minimum_size.x = panel.size.x + 240.0
			card.reset_size()
			await get_tree().process_frame
			_check(hall._label.visible, "Nút đóng đã dời sang phải vẫn che tên")
			card.custom_minimum_size = initial
			card.reset_size()
			await get_tree().process_frame
			_check(not hall._label.visible, "Nút đóng trở lại chồng lên tên")
		card.close()
		_check(hall._label.visible, "Tên không hiện lại khi đóng thẻ rồng %d" % i)


func _check(condition: bool, message: String) -> void:
	if not condition:
		_failures += 1
		push_error(message)
