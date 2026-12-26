extends TestCase


func _touch(camera: IslandCamera, point: Vector2, down: bool, canceled: bool = false, finger: int = 0) -> void:
	var event := InputEventScreenTouch.new()
	event.index = finger
	event.position = point
	event.pressed = down
	event.canceled = canceled
	camera._unhandled_input(event)


func _drag(camera: IslandCamera, canceled: bool) -> void:
	var start := Vector2(640, 360)
	_touch(camera, start, true)
	var drag := InputEventScreenDrag.new()
	drag.position = start + Vector2(120, 0)
	camera._unhandled_input(drag)
	_touch(camera, drag.position, false, canceled)


func _finish_glide(camera: IslandCamera) -> void:
	if camera._glide != null and camera._glide.is_running():
		camera._glide.custom_step(1.0)


func _tap(camera: IslandCamera, point: Vector2) -> void:
	_touch(camera, point, true)
	_touch(camera, point, false)


func test_pan_across_the_beach_stops_four_tiles_past_the_buildable_area() -> void:
	var host := SubViewport.new()
	host.own_world_3d = true
	host.size = Vector2i(1280, 720)
	Session.add_child(host)
	var camera := IslandCamera.new()
	host.add_child(camera)
	var middle := Vector2(host.size) * 0.5
	for step: Catalog.LandStep in Catalog.p1().land_steps:
		camera.fit(step.grid)
		for side: Vector3 in [Vector3.LEFT, Vector3.RIGHT, Vector3.FORWARD, Vector3.BACK]:
			var edge := IslandCamera.CENTER + side * (step.grid * 0.5)
			# Kéo từ ô cát thứ ba hoặc từ ngoài bãi về giữa màn hình. Đo trước khi thả tay.
			for tiles: float in [3.0, 5.0]:
				camera._set_view(edge, IslandCamera.NEAR_DISTANCE)
				_touch(camera, camera.unproject_position(edge + side * tiles), true)
				_move_finger(camera, 0, middle)
				var expected := edge + side * minf(tiles, 4.0)
				var label := "grid %d, side %s, drag %d" % [step.grid, side, tiles]
				check(camera.ground_at(middle).distance_to(expected) < 0.001, label)
				_touch(camera, middle, false, true)
	host.free()


func test_centered_overview_fits_land_and_shore_on_phone_screens() -> void:
	var host := SubViewport.new()
	host.own_world_3d = true
	Session.add_child(host)
	var camera := IslandCamera.new()
	host.add_child(camera)
	var terrain := IslandTerrain.new()
	host.add_child(terrain)
	var water: MeshInstance3D
	for piece: Node in terrain.get_children():
		if piece is MeshInstance3D and (piece as MeshInstance3D).material_override == terrain.sea():
			water = piece
	check(water != null, "missing sea plane")
	if water == null:
		host.free()
		return
	for step: Catalog.LandStep in Catalog.p1().land_steps:
		camera.fit(step.grid)
		terrain.grow(step.grid)
		var radius: float = terrain.sea().get_shader_parameter("shore_radius")
		# Tính cả đường bờ ở đúng độ cao mặt nước, kể cả phía gần máy nhất.
		var shore := PackedVector3Array()
		for i: int in IslandTerrain.SEGMENTS:
			var angle := TAU * i / IslandTerrain.SEGMENTS
			var offset := radius * IslandTerrain.reach(angle)
			shore.append(water.position + Vector3(cos(angle), 0, sin(angle)) * offset)
		for frame: Vector2i in [Vector2i(1280, 720), Vector2i(1600, 720), Vector2i(2340, 1080), Vector2i(2400, 1080)]:
			host.size = frame
			camera._set_view(IslandCamera.CENTER, IslandCamera.START_DISTANCE)
			camera._zoom(20.0, Vector2(frame) * 0.5)
			var screen := Rect2(Vector2.ZERO, Vector2(frame))
			var label := "%s, grid %d" % [frame, step.grid]
			for x: int in [-1, 1]:
				for z: int in [-1, 1]:
					var corner := IslandCamera.CENTER + Vector3(x, 0, z) * (step.grid * 0.5)
					check(screen.has_point(camera.unproject_position(corner)), "buildable corner in frame %s" % label)
			var bounds := Rect2(camera.unproject_position(shore[0]), Vector2.ZERO)
			for point: Vector3 in shore:
				bounds = bounds.expand(camera.unproject_position(point))
			check(screen.encloses(bounds), "entire shore in frame %s" % label)
			check(bounds.end.y <= frame.y * 0.98, "space below near shore %s" % label)
	host.free()


func test_resize_discards_old_touches_and_tap_history() -> void:
	var host := SubViewport.new()
	host.own_world_3d = true
	host.size = Vector2i(1280, 720)
	Session.add_child(host)
	var camera := IslandCamera.new()
	host.add_child(camera)
	var point := Vector2(800, 360)
	var farm := WorldTarget.new(WorldTarget.Kind.BUILDING, "farm", Vector3.ONE)
	host.add_child(farm)
	var hits: PackedStringArray = []
	camera.target_tapped.connect(func(target: WorldTarget) -> void: hits.append(target.id))
	# Khi màn hình rộng ra, biểu tượng thu hoạch dịch vào chỗ đang giữ tay.
	camera.floating = func(at: Vector2) -> WorldTarget: return farm if host.size.x == 1600 and at == point else null
	_touch(camera, point, true)
	host.size = Vector2i(1600, 720)
	check(camera._hold_timer.is_stopped(), "resize cancels the pending lift")
	_touch(camera, point, false)
	check(hits.is_empty(), "release after resize cannot harvest")
	hits.clear()
	_tap(camera, point)
	equal(hits.size(), 1, "fresh tap can harvest")
	camera.floating = Callable()

	var start := camera.view()
	_touch(camera, point, true)
	_touch(camera, point + Vector2(100, 0), true, false, 1)
	host.size = Vector2i(1280, 720)
	_move_finger(camera, 1, point + Vector2(180, 0))
	_touch(camera, point + Vector2(180, 0), false, false, 1)
	_touch(camera, point, false)
	check(camera.view().is_equal_approx(start), "old pinch cannot move the resized view")
	camera.restore(start)
	_tap(camera, point)
	host.size = Vector2i(1600, 720)
	_tap(camera, point)
	_finish_glide(camera)
	equal(camera.distance(), IslandCamera.START_DISTANCE, "two taps across a resize cannot zoom")
	_tap(camera, point)
	_finish_glide(camera)
	equal(camera.distance(), IslandCamera.NEAR_DISTANCE, "new double tap can zoom")
	host.free()


func test_holding_still_is_not_a_tap() -> void:
	var camera := IslandCamera.new()
	Session.add_child(camera)
	var point := camera.get_viewport().get_visible_rect().size / 2
	var farm := WorldTarget.new(WorldTarget.Kind.BUILDING, "farm", Vector3.ONE)
	camera.add_child(farm)
	camera.floating = func(_at: Vector2) -> WorldTarget: return farm
	var hits: PackedStringArray = []
	camera.target_tapped.connect(func(target: WorldTarget) -> void: hits.append(target.id))
	# S20 §6. Đã quá thời gian chạm nhanh nhưng chưa đủ nửa giây để nhấc nhà.
	_touch(camera, point, true)
	camera._pressed_ms -= 250
	camera._pressed_frame -= 30
	_touch(camera, point, false)
	check(hits.is_empty(), "releasing a slow press must not harvest")
	check(camera._hold_timer.is_stopped(), "release cancels the pending lift")
	hits.clear()
	_tap(camera, point)
	equal(hits, PackedStringArray(["farm"]), "a new short tap can harvest")

	camera.floating = Callable()
	farm.collision_layer = 0
	var cells: Array[Vector2i] = []
	camera.ground_tapped.connect(func(cell: Vector2i) -> void: cells.append(cell))
	_touch(camera, point, true)
	camera._pressed_ms -= 500
	camera._pressed_frame -= 30
	camera._on_held()
	_touch(camera, point, false)
	check(cells.is_empty(), "holding empty ground must not close a panel")
	_tap(camera, point)
	_finish_glide(camera)
	equal(camera.distance(), IslandCamera.START_DISTANCE, "a hold cannot start a double tap")

	for mode: String in ["placing", "painting"]:
		camera.placing = mode == "placing"
		camera.painting = mode == "painting"
		cells.clear()
		_touch(camera, point, true)
		camera._pressed_ms -= 300
		camera._pressed_frame -= 30
		_touch(camera, point, false)
		check(cells.is_empty(), mode + " ignores a stationary hold")
		_tap(camera, point)
		equal(cells.size(), 1, mode + " accepts a fresh tap")
	camera.free()


func test_a_quick_tap_survives_a_stalled_frame() -> void:
	var camera := IslandCamera.new()
	Session.add_child(camera)
	var point := camera.get_viewport().get_visible_rect().size / 2
	var farm := WorldTarget.new(WorldTarget.Kind.BUILDING, "farm", Vector3.ONE)
	camera.add_child(farm)
	camera.floating = func(_at: Vector2) -> WorldTarget: return farm
	var hits: PackedStringArray = []
	camera.target_tapped.connect(func(target: WorldTarget) -> void: hits.append(target.id))
	_touch(camera, point, true)
	camera._pressed_ms -= 900
	_touch(camera, point, false)
	equal(hits, PackedStringArray(["farm"]), "one long frame between down and up is the game being slow, not a hold")
	camera.free()


func test_distant_release_without_drag_does_not_tap() -> void:
	var camera := IslandCamera.new()
	Session.add_child(camera)
	var point := camera.get_viewport().get_visible_rect().size / 2
	var farm := WorldTarget.new(WorldTarget.Kind.BUILDING, "farm", Vector3.ONE)
	camera.add_child(farm)
	camera.floating = func(at: Vector2) -> WorldTarget: return farm if at == point else null
	var hits: PackedStringArray = []
	camera.target_tapped.connect(func(target: WorldTarget) -> void: hits.append(target.id))
	var cells: Array[Vector2i] = []
	camera.ground_tapped.connect(func(cell: Vector2i) -> void: cells.append(cell))
	# Có thể chỉ nhận được vị trí đầu và cuối, hoặc chỉ một bước nhỏ sát điểm đầu.
	_touch(camera, point + Vector2.RIGHT * 132.0, true)
	_touch(camera, point, false)
	check(hits.is_empty(), "a swipe ending on the farm must not harvest it")
	check(camera._hold_timer.is_stopped(), "release the long press")
	hits.clear()
	_touch(camera, point + Vector2.DOWN * (IslandCamera.TAP_SLOP - 1.0), true)
	_touch(camera, point, false)
	equal(hits.size(), 1, "slight finger movement still taps the farm")
	for mode: String in ["placing", "painting"]:
		camera.placing = mode == "placing"
		camera.painting = mode == "painting"
		var start := point - Vector2.UP * IslandCamera.TAP_SLOP
		_touch(camera, start, true)
		_move_finger(camera, 0, start + Vector2.UP * 2.0)
		_touch(camera, point, false)
		check(cells.is_empty(), mode + " must not select the release cell")
		cells.clear()
		_tap(camera, point)
		equal(cells.size(), 1, mode + " accepts the next real tap")
		cells.clear()
	camera.free()


func test_slow_ground_taps_stay_separate_and_the_last_can_start_a_double_tap() -> void:
	var camera := IslandCamera.new()
	Session.add_child(camera)
	var point := camera.get_viewport().get_visible_rect().size * 0.5
	var cells: Array[Vector2i] = []
	camera.ground_tapped.connect(func(cell: Vector2i) -> void: cells.append(cell))
	_tap(camera, point)
	# S20 §6. Sau 250 ms, lần chạm kế tiếp bắt đầu một cặp mới.
	camera._tapped_ms -= 251
	_tap(camera, point)
	_finish_glide(camera)
	equal(cells.size(), 2, "two separate ground taps")
	equal(camera.distance(), IslandCamera.START_DISTANCE, "slow taps keep the same zoom")
	_tap(camera, point)
	_finish_glide(camera)
	equal(cells.size(), 2, "a double tap consumes the last touch")
	equal(camera.distance(), IslandCamera.NEAR_DISTANCE, "the second and third taps zoom together")
	camera.free()


func test_only_consecutive_ground_taps_zoom() -> void:
	var point := Vector2(640, 360)
	for action: String in ["pan", "pinch", "wheel", "place", "paint", "swipe"]:
		var camera := IslandCamera.new()
		Session.add_child(camera)
		_tap(camera, point)
		match action:
			"pan":
				_drag(camera, false)
			"swipe":
				_touch(camera, point + Vector2(100, 0), true)
				_touch(camera, point, false)
				_finish_glide(camera)
				equal(camera.distance(), IslandCamera.START_DISTANCE, "a swipe cannot be the second tap")
			"pinch":
				_touch(camera, point, true)
				_touch(camera, point + Vector2(100, 0), true, false, 1)
				var drag := InputEventScreenDrag.new()
				drag.index = 1
				drag.position = point + Vector2(125, 0)
				camera._unhandled_input(drag)
				_touch(camera, drag.position, false, false, 1)
				_touch(camera, point, false)
			"wheel":
				var wheel := InputEventMouseButton.new()
				wheel.button_index = MOUSE_BUTTON_WHEEL_UP
				wheel.position = point
				wheel.pressed = true
				camera._unhandled_input(wheel)
			"place", "paint":
				camera.placing = action == "place"
				camera.painting = action == "paint"
				_tap(camera, point)
				camera.placing = false
				camera.painting = false
		var distance := camera.distance()
		if action in ["pinch", "wheel"]:
			check(distance < IslandCamera.START_DISTANCE, action + " zoomed in")
		_tap(camera, point)
		_finish_glide(camera)
		equal(camera.distance(), distance, "single tap after " + action)
		_tap(camera, point)
		_finish_glide(camera)
		equal(camera.distance(), IslandCamera.NEAR_DISTANCE, "new double tap after " + action)
		camera.free()


func test_canceled_drag_stops_without_momentum() -> void:
	var before: bool = Settings.reduced_motion
	Settings.reduced_motion = false
	var camera := IslandCamera.new()
	Session.add_child(camera)
	var start := camera.view()
	_drag(camera, true)
	var stopped := camera.view()
	check(not start.is_equal_approx(stopped), "drag moved the island")
	_finish_glide(camera)
	check(camera.view().is_equal_approx(stopped), "cancel must not coast")
	camera.restore(start)
	_drag(camera, false)
	var released := camera.view()
	_finish_glide(camera)
	check(not camera.view().is_equal_approx(released), "normal release still coasts")
	camera.free()
	Settings.reduced_motion = before


func test_leaving_app_stops_momentum_but_keeps_navigation() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	for reason: int in [Node.NOTIFICATION_APPLICATION_FOCUS_OUT, Node.NOTIFICATION_APPLICATION_PAUSED]:
		var camera := IslandCamera.new()
		Session.add_child(camera)
		var start := camera.view()
		_drag(camera, false)
		var released := camera.view()
		camera._glide.custom_step(0.1)
		var saved := camera.view()
		check(not saved.is_equal_approx(released), "swipe is still coasting")
		camera.notification(reason)
		_finish_glide(camera)
		equal(camera.view(), saved, "old swipe must not move the saved view after %d" % reason)

		camera.restore(start)
		_drag(camera, false)
		var goal := IslandCamera.CENTER + Vector3(6, 0, -4)
		camera.focus_on(goal, IslandCamera.NEAR_DISTANCE)
		camera._glide.custom_step(0.1)
		camera.notification(reason)
		_finish_glide(camera)
		equal(camera.view(), Vector3(goal.x, goal.z, IslandCamera.NEAR_DISTANCE), "navigation replaces inertia")
		camera.free()
	Settings.reduced_motion = before


func test_interruption_breaks_the_double_tap() -> void:
	var point := Vector2(640, 360)
	for reason: int in [0, Node.NOTIFICATION_APPLICATION_FOCUS_OUT, Node.NOTIFICATION_APPLICATION_PAUSED]:
		var camera := IslandCamera.new()
		Session.add_child(camera)
		var start := camera.distance()
		_touch(camera, point, true)
		_touch(camera, point, false)
		_touch(camera, point, true)
		if reason == 0:
			_touch(camera, point, false, true)
		else:
			camera.notification(reason)
		_touch(camera, point, true)
		_touch(camera, point, false)
		_finish_glide(camera)
		equal(camera.distance(), start, "first tap after interruption %d" % reason)
		_touch(camera, point, true)
		_touch(camera, point, false)
		_finish_glide(camera)
		equal(camera.distance(), IslandCamera.NEAR_DISTANCE, "fresh double tap %d" % reason)
		camera.free()


func test_manual_zoom_interrupts_a_double_tap_in_progress() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	for action: String in ["wheel", "magnify"]:
		var camera := IslandCamera.new()
		Session.add_child(camera)
		var center := camera.get_viewport().get_visible_rect().size / 2
		_tap(camera, center)
		_tap(camera, center)
		camera._glide.custom_step(0.15)
		var distance := camera.distance()
		var point := center + Vector2(115, -62)
		var ground := camera.ground_at(point)
		if action == "wheel":
			var wheel := InputEventMouseButton.new()
			wheel.button_index = MOUSE_BUTTON_WHEEL_DOWN
			wheel.position = point
			wheel.pressed = true
			camera._unhandled_input(wheel)
			check(camera.distance() > distance, "wheel zoomed out")
		else:
			var pinch := InputEventMagnifyGesture.new()
			pinch.factor = 1.17
			pinch.position = point
			camera._unhandled_input(pinch)
			check(camera.distance() < distance, "trackpad zoomed in")
		var applied := camera.view()
		_finish_glide(camera)
		check(camera.view().is_equal_approx(applied), action + " keeps the new zoom")
		check(camera.ground_at(point).distance_to(ground) < 0.001, action + " keeps the ground under the cursor")
		camera.free()
	Settings.reduced_motion = before


func _move_finger(camera: IslandCamera, finger: int, point: Vector2) -> void:
	var event := InputEventScreenDrag.new()
	event.index = finger
	event.position = point
	camera._unhandled_input(event)


func _parallel_drag(camera: IslandCamera, center: Vector2, shift: Vector2, first: int) -> void:
	var offset := Vector2(120, 0)
	var points: Array[Vector2] = [center - offset, center + offset]
	_touch(camera, points[0], true)
	_touch(camera, points[1], true, false, 1)
	_move_finger(camera, first, points[first] + shift)
	_move_finger(camera, 1 - first, points[1 - first] + shift)
	_touch(camera, points[0] + shift, false)
	_touch(camera, points[1] + shift, false, false, 1)


func test_pinch_starts_where_the_first_finger_is_now() -> void:
	var host := SubViewport.new()
	host.size = Vector2i(1280, 720)
	Session.add_child(host)
	var camera := IslandCamera.new()
	host.add_child(camera)
	var center := Vector2(host.size) * 0.5
	var points := [center - Vector2(64, 0), center + Vector2(64, 0)]
	var shift := Vector2(24, 14)
	# Ngón đầu xê dịch trong ngưỡng chạm, rồi cả hai ngón kéo cùng hướng.
	for first: int in [0, 1]:
		camera._set_view(IslandCamera.CENTER, IslandCamera.START_DISTANCE)
		var start := camera.view()
		var anchor := camera.ground_at(center)
		_touch(camera, points[0] - Vector2(12, 0), true)
		_move_finger(camera, 0, points[0])
		equal(camera.view(), start, "small motion before pinch keeps the island still")
		_touch(camera, points[1], true, false, 1)
		for finger: int in [first, 1 - first]:
			_move_finger(camera, finger, points[finger] + shift)
		_touch(camera, points[0] + shift, false)
		_touch(camera, points[1] + shift, false, false, 1)
		check(is_equal_approx(camera.distance(), start.z), "parallel fingers keep the zoom")
		check(camera.unproject_position(anchor).distance_to(center + shift) < 0.1, "pinch uses current midpoint")

	# Chỉ một ngón thì vẫn kéo đủ quãng đường kể từ lúc đặt tay.
	var ground := camera.ground_at(center)
	_touch(camera, center, true)
	_move_finger(camera, 0, center + Vector2(12, 0))
	_move_finger(camera, 0, center + shift)
	check(camera.unproject_position(ground).distance_to(center + shift) < 0.1, "one finger keeps the full pan")
	_touch(camera, center + shift, false, true)
	host.free()


func test_each_zoom_event_only_publishes_its_final_view() -> void:
	var camera := IslandCamera.new()
	Session.add_child(camera)
	var point := camera.get_viewport().get_visible_rect().size * Vector2(0.6, 0.4)
	var anchor := camera.ground_at(point)
	var views: Array[Vector3] = []
	camera.moved.connect(func() -> void: views.append(camera.view()))
	# Mỗi lần báo di chuyển đều xếp lại toàn bộ nhãn và bong bóng trên đảo.
	var wheel := InputEventMouseButton.new()
	wheel.button_index = MOUSE_BUTTON_WHEEL_UP
	wheel.pressed = true
	wheel.position = point
	camera._unhandled_input(wheel)
	equal(views, [camera.view()] as Array[Vector3], "one final view for the wheel")
	check(camera.unproject_position(anchor).distance_to(point) < 0.01, "wheel keeps its anchor")
	views.clear()
	var pinch := InputEventMagnifyGesture.new()
	pinch.factor = 3.0
	pinch.position = point
	camera._unhandled_input(pinch)
	equal(views, [camera.view()] as Array[Vector3], "one final view at the zoom limit")
	equal(camera.distance(), IslandCamera.NEAR_DISTANCE, "clamp before correcting the focus")
	check(camera.unproject_position(anchor).distance_to(point) < 0.01, "magnify keeps its anchor at the limit")
	views.clear()
	var shift := Vector2(36, 18)
	_parallel_drag(camera, point, shift, 0)
	equal(views.size(), 2, "one view per moving finger")
	check(camera.unproject_position(anchor).distance_to(point + shift) < 0.01, "two fingers carry the same point")
	camera.free()


func test_parallel_drag_preserves_overview_between_thresholds() -> void:
	var camera := IslandCamera.new()
	Session.add_child(camera)
	var center := camera.get_viewport().get_visible_rect().size * 0.5
	var band := (IslandCamera.OVERVIEW_FROM + IslandCamera.OVERVIEW_UNTIL) * 0.5
	for overview: bool in [false, true]:
		for first: int in [0, 1]:
			camera._set_view(IslandCamera.CENTER, IslandCamera.FAR_DISTANCE if overview else IslandCamera.START_DISTANCE)
			camera._set_view(IslandCamera.CENTER, band)
			_parallel_drag(camera, center, Vector2(24, 0), first)
			check(is_equal_approx(camera.distance(), band), "parallel drag keeps distance")
			equal(camera.is_overview(), overview, "keep overview %s, finger %d first" % [overview, first])
	camera.free()


func test_parallel_drags_keep_zoom_at_both_limits_in_either_event_order() -> void:
	var camera := IslandCamera.new()
	Session.add_child(camera)
	var center := camera.get_viewport().get_visible_rect().size * Vector2(0.5, 0.53)
	var shift := Vector2(48, 0)
	for start: float in [IslandCamera.NEAR_DISTANCE, IslandCamera.START_DISTANCE, IslandCamera.FAR_DISTANCE]:
		for first: int in [0, 1]:
			camera._set_view(IslandCamera.CENTER, start)
			var anchor := camera.ground_at(center)
			_parallel_drag(camera, center, shift, first)
			check(is_equal_approx(camera.distance(), start), "parallel drag at %s, finger %d first" % [start, first])
			check(camera.unproject_position(anchor).distance_to(center + shift) < 0.1, "pan follows the midpoint")
	camera.free()


func test_symmetric_pinch_at_island_edges_keeps_the_midpoint_in_either_event_order() -> void:
	var camera := IslandCamera.new()
	Session.add_child(camera)
	var center := camera.get_viewport().get_visible_rect().size * 0.5
	var offset := Vector2(120, 0)
	var spread := offset * 1.4
	for x: float in [-IslandCamera.REACH, IslandCamera.REACH]:
		for z: float in [-IslandCamera.REACH, IslandCamera.REACH]:
			for first: int in [0, 1]:
				camera._set_view(IslandCamera.CENTER + Vector3(x, 0, z), IslandCamera.START_DISTANCE)
				var anchor := camera.ground_at(center)
				_touch(camera, center - offset, true)
				_touch(camera, center + offset, true, false, 1)
				var ends: Array[Vector2] = [center - spread, center + spread]
				_move_finger(camera, first, ends[first])
				_move_finger(camera, 1 - first, ends[1 - first])
				_touch(camera, ends[0], false)
				_touch(camera, ends[1], false, false, 1)
				check(is_equal_approx(camera.distance(), IslandCamera.START_DISTANCE / 1.4), "zoom at edge")
				check(camera.unproject_position(anchor).distance_to(center) < 0.1,
						"pinch at (%s, %s), finger %d first" % [x, z, first])
	camera.free()


func test_pinch_recovers_after_fingers_meet_and_rebases_on_a_new_pair() -> void:
	var camera := IslandCamera.new()
	Session.add_child(camera)
	var center := camera.get_viewport().get_visible_rect().size * 0.5
	var left := center - Vector2(100, 0)
	var right := center + Vector2(100, 0)
	_touch(camera, left, true)
	_touch(camera, right, true, false, 1)
	_move_finger(camera, 1, left)
	equal(camera.distance(), IslandCamera.FAR_DISTANCE, "coincident fingers stop at the far limit")
	_move_finger(camera, 1, right)
	check(is_equal_approx(camera.distance(), IslandCamera.START_DISTANCE), "original span restores the view")
	_touch(camera, right, false, false, 1)
	_touch(camera, center, true, false, 2)
	_move_finger(camera, 2, center + Vector2(25, 0))
	check(is_equal_approx(camera.distance(), IslandCamera.START_DISTANCE / 1.25), "new pair starts at its own span")
	_touch(camera, left, false)
	_touch(camera, center + Vector2(25, 0), false, false, 2)
	camera.free()


func test_extra_finger_cannot_steer_a_pinch() -> void:
	var camera := IslandCamera.new()
	Session.add_child(camera)
	var center := camera.get_viewport().get_visible_rect().size / 2
	var left := center - Vector2(180, 0)
	var right := center + Vector2(180, 0)
	var extra := center + Vector2(400, 150)
	_touch(camera, left, true, false, 7)
	_touch(camera, right, true, false, 2)
	var start := camera.view()
	_touch(camera, extra, true, false, 4)
	_move_finger(camera, 4, extra - Vector2(120, 36))
	equal(camera.view(), start, "third finger cannot pan or zoom")
	right.x += 60
	_move_finger(camera, 2, right)
	check(camera.distance() < start.z, "original pair can still zoom")
	var zoomed := camera.view()
	_touch(camera, left, false, false, 7)
	_touch(camera, right, false, false, 2)
	_move_finger(camera, 4, extra - Vector2(240, 72))
	_touch(camera, extra - Vector2(240, 72), false, false, 4)
	equal(camera.view(), zoomed, "extra finger cannot take over after release")
	_touch(camera, center, true, false, 4)
	_move_finger(camera, 4, right)
	check(camera.view() != zoomed, "a new press with the same index can pan")
	_touch(camera, right, false, false, 4)
	camera.free()


func test_move_button_discards_the_finger_already_on_the_island() -> void:
	var camera := IslandCamera.new()
	Session.add_child(camera)
	var point := camera.get_viewport().get_visible_rect().size / 2
	var cells: Array[Vector2i] = []
	camera.ground_tapped.connect(func(cell: Vector2i) -> void: cells.append(cell))

	# Ngón đầu còn trên đảo khi người chơi chọn Dời chỗ từ thẻ công trình.
	_touch(camera, point, true)
	check(not camera._hold_timer.is_stopped(), "pending long press on the island")
	camera.placing = true
	check(camera._hold_timer.is_stopped(), "move button cancels the previous long press")
	_touch(camera, point, false)
	check(cells.is_empty(), "old release cannot move the preview")
	cells.clear()
	_tap(camera, point)
	equal(cells.size(), 1, "a new tap can position the preview")

	camera.placing = false
	var start := camera.view()
	_touch(camera, point, true)
	camera.placing = true
	_move_finger(camera, 0, point + Vector2(120, 0))
	_touch(camera, point + Vector2(120, 0), false)
	_finish_glide(camera)
	check(camera.view().is_equal_approx(start), "old drag cannot pan away from the preview")
	camera.free()


func test_closing_placement_or_paving_discards_the_old_touch() -> void:
	var camera := IslandCamera.new()
	Session.add_child(camera)
	var farm := WorldTarget.new(WorldTarget.Kind.BUILDING, "farm", Vector3.ONE)
	camera.add_child(farm)
	camera.floating = func(_at: Vector2) -> WorldTarget: return farm
	var hits: PackedStringArray = []
	camera.target_tapped.connect(func(target: WorldTarget) -> void: hits.append(target.id))
	var point := camera.get_viewport().get_visible_rect().size / 2
	for mode: String in ["place", "paint"]:
		camera.placing = mode == "place"
		camera.painting = mode == "paint"
		hits.clear()
		_touch(camera, point, true)
		# Ngón khác đóng thẻ khi ngón đầu vẫn trên bong bóng thu hoạch.
		camera.placing = false
		camera.painting = false
		_touch(camera, point, false)
		check(hits.is_empty(), mode + " must not collect on release")
		hits.clear()
		_tap(camera, point)
		equal(hits, PackedStringArray(["farm"]), mode + " accepts a new tap")

	# Giữ để nhấc nhà phải cho kéo tiếp, nhưng đóng thẻ thì dừng cả cuộn sát mép.
	camera.hold = func(_target: WorldTarget) -> bool:
		camera.placing = true
		return true
	_touch(camera, point, true)
	camera._on_held()
	_move_finger(camera, 0, Vector2(5, point.y))
	check(not camera._edge_timer.is_stopped(), "long press can still carry to the edge")
	camera.placing = false
	check(camera._edge_timer.is_stopped(), "cancel stops edge scrolling immediately")
	var canceled := camera.view()
	camera._push_edge()
	_move_finger(camera, 0, point)
	_touch(camera, point, false)
	equal(camera.view(), canceled, "the old finger cannot move the camera")
	camera.free()


func test_opening_a_screen_interrupts_island_touches() -> void:
	var old_host := Router._host
	var factories := Router._factories.duplicate()
	var host := Control.new()
	Session.add_child(host)
	Router.setup(host)
	Router.register("gesture_test", Control.new)
	var camera := IslandCamera.new()
	host.add_child(camera)
	var farm := WorldTarget.new(WorldTarget.Kind.BUILDING, "farm", Vector3.ONE)
	host.add_child(farm)
	camera.floating = func(_at: Vector2) -> WorldTarget: return farm
	var hits: PackedStringArray = []
	camera.target_tapped.connect(func(target: WorldTarget) -> void: hits.append(target.id))
	var point := camera.get_viewport().get_visible_rect().size / 2

	# Chạm bong bóng thu hoạch trên đảo rồi màn khác mở trước khi nhả.
	_touch(camera, point, true)
	Router.open("gesture_test")
	check(camera._hold_timer.is_stopped(), "cannot lift the farm behind the screen")
	_touch(camera, point, false)
	check(hits.is_empty(), "cannot harvest behind the screen")
	Router.clear()

	# Cuộn tới đầu danh sách có thể để lọt sự kiện xuống _unhandled_input.
	var saved := camera.view()
	var wheel := InputEventMouseButton.new()
	wheel.button_index = MOUSE_BUTTON_WHEEL_UP
	wheel.pressed = true
	wheel.position = point + Vector2(140, 60)
	var pinch := InputEventMagnifyGesture.new()
	pinch.factor = 1.25
	pinch.position = wheel.position
	Router.register("gesture_dialog", Control.new)
	Router.open("gesture_test")
	Router.open("gesture_dialog")
	camera._unhandled_input(wheel)
	equal(camera.view(), saved, "scrolling a dialog leaves the island alone")
	Router.back()
	camera._unhandled_input(pinch)
	equal(camera.view(), saved, "magnifying the remaining screen cannot zoom the island")
	_touch(camera, point, true)
	Router.back()
	_touch(camera, point, false)
	check(hits.is_empty(), "pressing inside a screen cannot harvest on release outside")
	camera._unhandled_input(wheel)
	check(camera.distance() < saved.z, "wheel works after closing the last screen")
	camera.restore(saved)

	# Màn đã đóng lúc trở về, nhưng cặp ngón cũ vẫn đang trên kính.
	var right := point + Vector2(200, 0)
	_touch(camera, point, true)
	_touch(camera, right, true, false, 1)
	var start := camera.view()
	Router.open("gesture_test")
	Router.clear()
	_move_finger(camera, 1, right + Vector2(80, 0))
	_touch(camera, right + Vector2(80, 0), false, false, 1)
	_touch(camera, point, false)
	equal(camera.view(), start, "old fingers cannot change zoom after returning")
	hits.clear()
	_tap(camera, point)
	equal(hits, PackedStringArray(["farm"]), "a fresh tap can still harvest")

	# StillIsland chụp nền lúc mở màn. Không để đảo trôi tiếp phía sau ảnh.
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	_drag(camera, false)
	camera._glide.custom_step(0.1)
	var captured := camera.view()
	check(camera._glide.is_running(), "the swipe is still coasting when the screen opens")
	Router.open("gesture_test")
	_finish_glide(camera)
	Router.back()
	equal(camera.view(), captured, "return to the same view as the captured background")

	var goal := IslandCamera.CENTER + Vector3(6, 0, -4)
	camera.focus_on(goal, IslandCamera.NEAR_DISTANCE)
	camera._glide.custom_step(0.1)
	Router.open("gesture_test")
	_finish_glide(camera)
	Router.back()
	equal(camera.view(), Vector3(goal.x, goal.z, IslandCamera.NEAR_DISTANCE), "keep deliberate navigation")
	Settings.reduced_motion = before
	host.free()
	Router._factories.assign(factories)
	Router.setup(old_host if is_instance_valid(old_host) else null)
