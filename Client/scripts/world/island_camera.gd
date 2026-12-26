class_name IslandCamera
extends Camera3D
## Camera nghiêng cố định. Một ngón kéo để di chuyển, hai ngón chụm để thu phóng, chạm nhanh để chọn.
## Chỉ chạy khi có sự kiện chạm; không có _process.

signal target_tapped(target: WorldTarget)
signal ground_tapped(cell: Vector2i)
signal moved
## Một ngón kéo trong lúc [member painting]; [param started] ở ô đầu tiên của nét.
signal painted(cell: Vector2i, started: bool)
## Vật đang xếp chỗ đi theo ngón tay, trong lúc [member placing].
signal carried(cell: Vector2i)
## Điểm đất ngay dưới ngón tay đang kéo một vật, và lúc buông ngón ấy ra.
signal pulled(ground: Vector3)
signal let_go

const PITCH: float = -50.0
const YAW: float = -45.0
const NEAR_DISTANCE: float = 28.0
const START_DISTANCE: float = 58.0
## Ở góc nghiêng 50° và FOV dọc 20°, chừa hơn 2% chiều cao màn hình dưới bờ gần khi nhìn từ tâm đảo.
const FAR_DISTANCE: float = 128.0
## Xa hơn mốc đầu là đang nhìn cả đảo, gần hơn mốc sau mới thôi; hai mốc khác nhau để không đổi qua lại (UX10 §2).
const OVERVIEW_FROM: float = 84.0
const OVERVIEW_UNTIL: float = 74.0
const TAP_SLOP: float = 17.0
const TAP_LIMIT_MS: int = 250
## Đặt tay rồi nhấc tay trong chừng này khung hình thì đồng hồ chỉ đo được khung bị khựng, không đo được ngón tay.
const TAP_FRAMES: int = 2
const WHEEL_STEP: float = 0.88
## S20 §6. Từ tâm đảo tới mép đất xây, cộng bốn ô bãi biển ở mỗi phía.
const REACH: float = Catalog.UNLOCKED_GRID * 0.5 + 4.0
const HOLD_SECONDS: float = 0.5
## Vật đang kéo đứng cao hơn ngón tay chừng này để không bị che (48 dp).
const LIFT: Vector2 = Vector2(0, -80)
const EDGE: float = 54.0
const EDGE_SPEED: float = 330.0
const GLIDE_SECONDS: float = 0.3
const DOUBLE_TAP_MS: int = 250
const SAME_SPOT_MS: int = 1000
const CENTER: Vector3 = Vector3(32, 0, -32)

var _reach: float = REACH
var _widest: float = FAR_DISTANCE
## Một ngón kéo để vẽ thay vì dời đảo; hai ngón vẫn dời và thu phóng.
var painting: bool = false:
	set(value):
		if painting and not value:
			_interrupt_touches()
		painting = value
## Đang chọn chỗ đặt thì cú chạm nhắm vào ô đất, không vào vật đứng gần đó.
var placing: bool = false:
	set(value):
		# Nút Dời chỗ bắt đầu thao tác mới. Chỉ giữ ngón đã nhấc nhà bằng cách nhấn lâu.
		if placing != value and not (value and _lifting):
			_interrupt_touches()
		placing = value
## Nhận điểm chạm trên màn hình, trả về vật có biểu tượng nổi ở đó hoặc null. Hỏi trước khi bắn tia.
var floating: Callable
## Nhận vật dưới ngón tay giữ yên đủ lâu, trả về đã nhấc nó lên chưa.
var hold: Callable
## Nhận điểm chạm trên màn hình, trả về ngón tay có đặt lên vật đang xếp chỗ không.
var grab: Callable
var _lifting: bool = false
var _carrying: bool = false
var _hold_timer: Timer = Timer.new()
var _edge_timer: Timer = Timer.new()
## Vận tốc kéo gần nhất, mét mỗi giây, để đảo trôi thêm một chút khi nhả tay.
var _speed: Vector3 = Vector3.ZERO
var _dragged_ms: int = 0
var _tapped_ms: int = -SAME_SPOT_MS
var _tapped_at: Vector2
var _tapped_ground: bool = false
## Những vật đã chọn ở cùng một chỗ, để chạm lần nữa thì tới vật phía sau.
var _passed: Array[RID] = []
var _pinched: bool = false
## Bề rộng giữa hai ngón trong mặt phẳng ảnh tại tâm nhìn, đo lúc đặt ngón thứ hai.
var _pinch_width: float = 0.0
var _pinch_frame: int = -1
var _pinch_overview: bool = false
var _pinch_anchor: Vector3
var _focus: Vector3 = CENTER
var _distance: float = START_DISTANCE
var _overview: bool = false
var _fingers: Dictionary[int, Vector2] = {}
var _start: Vector2
var _pressed_ms: int
var _pressed_frame: int
var _dragging: bool = false
var _glide: Tween
var _glide_is_inertia: bool = false


func _ready() -> void:
	fov = 20.0
	near = 1.0
	far = 400.0
	rotation_degrees = Vector3(PITCH, YAW, 0)
	_hold_timer.one_shot = true
	_hold_timer.timeout.connect(_on_held)
	add_child(_hold_timer)
	_edge_timer.wait_time = 1.0 / 30
	_edge_timer.timeout.connect(_push_edge)
	add_child(_edge_timer)
	Router.opened.connect(_on_screen_opened)
	# Khi đổi khung hình, cùng vị trí ngón tay có thể trỏ sang công trình khác.
	get_viewport().size_changed.connect(_reset_touches)
	_apply()


## Đảo rộng hơn thì tâm nhìn đi được xa hơn và thu nhỏ được tới lúc thấy cả đảo.
func fit(grid: int) -> void:
	_reach = REACH + (grid - Catalog.UNLOCKED_GRID) / 2.0
	_widest = FAR_DISTANCE * grid / Catalog.UNLOCKED_GRID


func distance() -> float:
	return _distance


## Đang nhìn cả đảo: rồng quá nhỏ để chạm, cú chạm thuộc về công trình và nền.
func is_overview() -> bool:
	return _overview


## Góc nhìn để lần sau mở lại: x, z của tâm và khoảng cách.
func view() -> Vector3:
	return Vector3(_focus.x, _focus.z, _distance)


func restore(saved: Vector3) -> void:
	_set_view(Vector3(saved.x, 0, saved.y), saved.z)


## Cạnh một px màn hình, đo ở khoảng cách 1 trước camera.
func pixel_unit() -> float:
	return 2.0 * tan(deg_to_rad(fov) / 2) / get_viewport().get_visible_rect().size.y


func focus_on(point: Vector3, new_distance: float = -1.0) -> void:
	if _glide != null:
		_glide.kill()
	var goal: Vector3 = _clamp_focus(point)
	var goal_distance: float = clampf(new_distance, NEAR_DISTANCE, _widest) if new_distance > 0 else _distance
	if Settings.reduced_motion:
		_set_view(goal, goal_distance)
		return
	_speed = Vector3.ZERO
	var from: Vector3 = _focus
	var from_distance: float = _distance
	_glide_is_inertia = false
	_glide = create_tween().set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
	_glide.tween_method(func(t: float) -> void: _set_view(from.lerp(goal, t), lerpf(from_distance, goal_distance, t)), 0.0, 1.0, 0.45)


## Điểm trên mặt đất dưới một điểm màn hình.
func ground_at(screen: Vector2) -> Vector3:
	var hit: Variant = Plane(Vector3.UP, 0).intersects_ray(project_ray_origin(screen), project_ray_normal(screen))
	if hit is Vector3:
		var point: Vector3 = hit
		return point
	return _focus


func _unhandled_input(event: InputEvent) -> void:
	# Màn con có thể để lọt thao tác cuộn hoặc thu phóng khi đã tới mép danh sách.
	if Router.depth() > 0:
		return
	if event is InputEventScreenTouch:
		_on_touch(event as InputEventScreenTouch)
	elif event is InputEventScreenDrag:
		_on_drag(event as InputEventScreenDrag)
	elif event is InputEventMouseButton:
		var button: InputEventMouseButton = event
		if button.pressed and button.button_index == MOUSE_BUTTON_WHEEL_UP:
			_zoom(WHEEL_STEP, button.position)
		elif button.pressed and button.button_index == MOUSE_BUTTON_WHEEL_DOWN:
			_zoom(1.0 / WHEEL_STEP, button.position)
	elif event is InputEventMagnifyGesture:
		var pinch: InputEventMagnifyGesture = event
		_zoom(1.0 / maxf(pinch.factor, 0.1), pinch.position)


func _notification(what: int) -> void:
	# Nhả ngón ngoài app thì không có sự kiện nhả.
	if what == NOTIFICATION_APPLICATION_FOCUS_OUT or what == NOTIFICATION_APPLICATION_PAUSED:
		_stop_inertia()
		_reset_touches()


func _on_screen_opened(_screen: Control) -> void:
	# Dừng đà vuốt trước khi StillIsland chụp nền để khi đóng màn không bị lệch hình.
	_stop_inertia()
	_interrupt_touches()


func _stop_inertia() -> void:
	# Vẫn để camera đi tới mục tiêu người chơi đã chọn.
	if _glide_is_inertia and _glide != null:
		_glide.kill()


## Nhả ngón sau khi mở màn con hoặc đóng thẻ xây không được tính là chạm mới.
## Cú chạm đã xong và tự mở màn thì giữ thứ tự chọn các vật cùng chỗ.
func _interrupt_touches() -> void:
	if not _fingers.is_empty():
		_reset_touches()


func _reset_touches() -> void:
	_fingers.clear()
	_cancel_gesture()


## Cử chỉ bị ngắt. Lần chạm sau bắt đầu lại cả chuỗi chọn vật cùng chỗ.
func _cancel_gesture() -> void:
	_drop()
	_speed = Vector3.ZERO
	_forget_taps()


## Cử chỉ khác xen giữa thì hai lần chạm cùng điểm không còn là chạm đúp.
func _forget_taps() -> void:
	_tapped_ms = -SAME_SPOT_MS
	_tapped_ground = false
	_passed.clear()


func _on_touch(touch: InputEventScreenTouch) -> void:
	if touch.pressed:
		# Giữ đúng cặp ngón đang thu phóng. Ngón chạm thêm phải nhấc lên rồi chạm lại mới được kéo.
		if _fingers.size() >= 2:
			return
		if _glide != null:
			_glide.kill()
		_fingers[touch.index] = touch.position
		_dragging = _fingers.size() > 1
		_pinched = _dragging
		if _pinched:
			_pinch_frame = -1
			var first: Vector2 = _fingers.values()[0]
			_pinch_width = maxf(first.distance_to(touch.position), 1.0) * _distance * pixel_unit()
		_start = touch.position
		_pressed_ms = Time.get_ticks_msec()
		_pressed_frame = Engine.get_process_frames()
		_drop()
		_speed = Vector3.ZERO
		if not _dragging and not painting:
			if placing:
				_carrying = grab.is_valid() and grab.call(touch.position)
			else:
				_hold_timer.start(HOLD_SECONDS)
		return
	if not _fingers.has(touch.index):
		return
	_fingers.erase(touch.index)
	# S20 §6. Giữ yên quá lâu hoặc nhả ở xa trước khi nhận sự kiện kéo đều không phải chạm.
	# Máy khựng một khung dài thì cú chạm nhanh vẫn là chạm.
	var held := Time.get_ticks_msec() - _pressed_ms >= TAP_LIMIT_MS and Engine.get_process_frames() - _pressed_frame > TAP_FRAMES
	var missed_tap := held or touch.position.distance_to(_start) >= TAP_SLOP
	if touch.canceled or (not _dragging and missed_tap):
		_cancel_gesture()
		return
	var carried_here: bool = _carrying
	_drop()
	if not _fingers.is_empty():
		return
	if _dragging or painting or placing:
		_forget_taps()
	if not _dragging:
		_tap(touch.position)
	elif not _pinched and not painting and not carried_here:
		_coast()


func _drop() -> void:
	var held := _carrying
	_carrying = false
	_hold_timer.stop()
	_edge_timer.stop()
	if held:
		let_go.emit()


## Đảo trôi thêm một chút theo đà rồi dừng.
func _coast() -> void:
	if Settings.reduced_motion or Time.get_ticks_msec() - _dragged_ms > 60 or _speed.length() < _distance * 0.1:
		return
	var from: Vector3 = _focus
	var goal: Vector3 = _clamp_focus(_focus + _speed * GLIDE_SECONDS / 2)
	_glide_is_inertia = true
	_glide = create_tween().set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)
	_glide.tween_method(func(t: float) -> void: _set_view(from.lerp(goal, t), _distance), 0.0, 1.0, GLIDE_SECONDS)


func _on_held() -> void:
	# Nhấn giữ cần trúng biểu tượng hoặc vật thật. Vùng chạm rộng chỉ dành cho cú chạm ngắn.
	var target := _icon_at(_start, [])
	if target == null:
		target = _ray_target(_start, [])
	if target == null or not hold.is_valid():
		return
	_lifting = true
	var lifted: bool = hold.call(target) == true
	_lifting = false
	if lifted:
		_dragging = true
		_carrying = true


func _carry(finger: Vector2) -> void:
	carried.emit(_cell_at(finger + LIFT))
	pulled.emit(ground_at(finger))
	if _edge_push(finger) == Vector2.ZERO:
		_edge_timer.stop()
	elif _edge_timer.is_stopped():
		_edge_timer.start()


## Hướng đẩy màn khi ngón tay ở sát mép.
func _edge_push(finger: Vector2) -> Vector2:
	var area: Vector2 = get_viewport().get_visible_rect().size
	return Vector2(float(finger.x > area.x - EDGE) - float(finger.x < EDGE), float(finger.y > area.y - EDGE) - float(finger.y < EDGE))


func _push_edge() -> void:
	if not _carrying or _fingers.size() != 1:
		_edge_timer.stop()
		return
	var finger: Vector2 = _fingers.values()[0]
	var middle: Vector2 = get_viewport().get_visible_rect().size / 2
	var step: Vector2 = _edge_push(finger) * EDGE_SPEED * _edge_timer.wait_time
	_set_view(_focus + ground_at(middle + step) - ground_at(middle), _distance)
	carried.emit(_cell_at(finger + LIFT))
	pulled.emit(ground_at(finger))


func _on_drag(drag: InputEventScreenDrag) -> void:
	if not _fingers.has(drag.index):
		return
	var before: Vector2 = _fingers[drag.index]
	if _fingers.size() == 1:
		# Khi ngón thứ hai chạm xuống, đo khoảng cách từ vị trí mới nhất của ngón đầu.
		_fingers[drag.index] = drag.position
		if not _dragging:
			if drag.position.distance_to(_start) < TAP_SLOP:
				return
			# Một ngón vượt ngưỡng thì kéo cả quãng tính từ lúc đặt tay.
			before = _start
		_hold_timer.stop()
		if _carrying:
			_dragging = true
			_carry(drag.position)
			return
		if painting and not _pinched:
			if not _dragging:
				painted.emit(_cell_at(_start), true)
			painted.emit(_cell_at(drag.position), false)
			_dragging = true
			return
		_dragging = true
		var shift: Vector3 = ground_at(before) - ground_at(drag.position)
		var now: int = Time.get_ticks_msec()
		_speed = _speed.lerp(shift * 1000.0 / clampi(now - _dragged_ms, 4, 100), 0.5)
		_dragged_ms = now
		_set_view(_focus + shift, _distance)
		return
	var other: Vector2 = drag.position
	for index: int in _fingers:
		if index != drag.index:
			other = _fingers[index]
			break
	_fingers[drag.index] = drag.position
	var span: float = maxf(drag.position.distance_to(other), 1.0)
	# Hai ngón gửi hai sự kiện riêng. Ở mép đảo, tâm nhìn tạm của ngón đầu có thể
	# bị chặn. Giữ điểm đất dưới trung điểm lúc đầu khung hình cho cả hai ngón.
	var frame := Engine.get_process_frames()
	if frame != _pinch_frame:
		_pinch_frame = frame
		_pinch_overview = _overview
		_pinch_anchor = ground_at((before + other) / 2)
	var center_after: Vector2 = (drag.position + other) / 2
	_zoom(_pinch_width / (span * _distance * pixel_unit()), center_after)


## Camera mặc định giữ góc cố định. Camera theo khung điện thoại có thể đổi góc theo cự ly.
func _angle_at(_depth: float) -> float:
	return fov


func _zoom(factor: float, screen: Vector2) -> void:
	# Lăn chuột và thu phóng trên bàn rê không qua _on_touch để ngắt đà cũ.
	if _glide != null:
		_glide.kill()
	_forget_taps()
	var anchor := _pinch_anchor if _fingers.size() == 2 and _pinch_frame == Engine.get_process_frames() else ground_at(screen)
	# Đặt góc nhìn mới trước khi đo độ lệch trên mặt đất. Ở cùng góc, độ lệch tỉ lệ với cự ly.
	var next_distance := clampf(_distance * factor, NEAR_DISTANCE, _widest)
	var angle := _angle_at(next_distance)
	if angle != fov:
		fov = angle
	var offset := (ground_at(screen) - _focus) * (next_distance / _distance)
	# Chỉ báo cho đảo xếp lại nhãn và bong bóng sau khi đã giữ đúng điểm dưới tay.
	_set_view(anchor - offset, next_distance)


func _tap(screen: Vector2) -> void:
	if painting or placing:
		ground_tapped.emit(_cell_at(screen))
		return
	var now: int = Time.get_ticks_msec()
	var since: int = now - _tapped_ms if screen.distance_to(_tapped_at) <= TAP_SLOP * 2 else SAME_SPOT_MS
	_tapped_ms = now
	_tapped_at = screen
	if since >= SAME_SPOT_MS:
		_passed.clear()
	var target: WorldTarget = _target_at(screen, _passed)
	if target == null and not _passed.is_empty():
		_passed.clear()
		target = _target_at(screen, _passed)
	if target != null:
		_passed.append(target.get_rid())
		_tapped_ground = false
		target_tapped.emit(target)
		return
	if _tapped_ground and since <= DOUBLE_TAP_MS:
		_tapped_ground = false
		focus_on(ground_at(screen), next_stop(_distance, _widest))
		return
	_tapped_ground = true
	ground_tapped.emit(_cell_at(screen))


## Vật vừa dỡ vẫn còn va chạm đến cuối khung hình. Khi dọn cây thì chính
## vùng chạm bị gỡ, khi hủy xây thì cả công trình chứa nó bị gỡ.
func _can_pick(target: WorldTarget) -> bool:
	if _overview and target.kind == WorldTarget.Kind.DRAGON:
		return false
	if not target.is_visible_in_tree() or target.get_viewport() != get_viewport():
		return false
	if target.is_queued_for_deletion() or target.get_parent().is_queued_for_deletion():
		return false
	return (target.collision_layer & WorldTarget.LAYER) != 0


## Dò đất trống và xử lý cú chạm ngắn dùng cùng vùng chọn, kể cả phần quanh rồng nhỏ.
## Chỉ truyền [param passed] khi đang lần lượt chọn các vật cùng chỗ.
func _target_at(screen: Vector2, passed: Array[RID] = []) -> WorldTarget:
	# Hai dấu cạnh nhau có thể gần hơn ngưỡng chạm lặp. Đổi dấu thì bắt đầu lại từ dấu mới.
	var icon := _icon_at(screen, passed)
	if icon != null:
		passed.clear()
		return icon
	var hit := _ray_target(screen, passed)
	if hit != null or _overview:
		return hit
	# UX10 §7. Đường kính 48 dp trên khung điện thoại cao 360 dp.
	var radius: float = get_viewport().get_visible_rect().size.y * 24.0 / 360.0
	var best: float = radius * radius
	for shape: CollisionShape3D in get_tree().get_nodes_in_group(WorldTarget.DRAGON_SHAPES):
		var dragon := shape.get_parent() as WorldTarget
		if shape.disabled or not shape.visible or not _can_pick(dragon) or passed.has(dragon.get_rid()):
			continue
		var point := shape.global_position
		if not is_position_in_frustum(point):
			continue
		var away := unproject_position(point).distance_squared_to(screen)
		if away <= best:
			best = away
			hit = dragon
	return hit


func _icon_at(screen: Vector2, passed: Array[RID]) -> WorldTarget:
	var icon: WorldTarget = floating.call(screen) if floating.is_valid() else null
	return icon if icon != null and _can_pick(icon) and not passed.has(icon.get_rid()) else null


func _ray_target(screen: Vector2, passed: Array[RID]) -> WorldTarget:
	var from: Vector3 = project_ray_origin(screen)
	var hit: Dictionary = get_world_3d().direct_space_state.intersect_ray(
		PhysicsRayQueryParameters3D.create(from, from + project_ray_normal(screen) * far, WorldTarget.LAYER, passed))
	var found: WorldTarget = hit["collider"] as WorldTarget if not hit.is_empty() else null
	if found == null:
		return null
	var skip := not _can_pick(found)
	if not skip and found.kind != WorldTarget.Kind.LEADER:
		return found
	# Bỏ qua vật không chọn được. Thủ lĩnh nhường cú chạm cho công trình hoặc rồng phía sau.
	var behind: WorldTarget = _ray_target(screen, passed + ([found.get_rid()] as Array[RID]))
	if skip:
		return behind
	if behind != null and behind.kind == WorldTarget.Kind.LEADER:
		# Hai người đứng chồng nhau thì người đứng trước nhận.
		return found
	return behind if behind != null or _overview else found


## Mức gần hơn kế tiếp khi chạm đúp: cả đảo, một khu, sát mặt đất; đang sát thì lùi ra cả đảo.
static func next_stop(now: float, widest: float) -> float:
	for stop: float in [START_DISTANCE, NEAR_DISTANCE] as Array[float]:
		if now > stop * 1.1:
			return stop
	return widest


func _cell_at(screen: Vector2) -> Vector2i:
	var ground: Vector3 = ground_at(screen)
	return Vector2i(floori(ground.x), floori(-ground.z))


func _clamp_focus(point: Vector3) -> Vector3:
	return Vector3(clampf(point.x, CENTER.x - _reach, CENTER.x + _reach), 0, clampf(point.z, CENTER.z - _reach, CENTER.z + _reach))


func _set_view(focus: Vector3, new_distance: float) -> void:
	_focus = _clamp_focus(focus)
	_distance = clampf(new_distance, NEAR_DISTANCE, _widest)
	# Cự ly tạm sau ngón thứ nhất không được đổi cách chọn rồng khi kéo song song.
	var was_overview := _overview
	if _fingers.size() == 2 and _pinch_frame == Engine.get_process_frames():
		was_overview = _pinch_overview
	_overview = _distance > (OVERVIEW_UNTIL if was_overview else OVERVIEW_FROM)
	_apply()
	moved.emit()


func _apply() -> void:
	position = _focus + basis.z * _distance
