class_name IslandCamera
extends Camera3D
## Camera nghiêng cố định. Một ngón kéo để di chuyển, hai ngón chụm để thu phóng, chạm nhanh để chọn.
## Chỉ chạy khi có sự kiện chạm; không có _process.

signal target_tapped(target: WorldTarget)
signal ground_tapped(cell: Vector2i)
signal moved
## Một ngón kéo trong lúc [member painting]; [param started] ở ô đầu tiên của nét.
signal painted(cell: Vector2i, started: bool)

const PITCH: float = -50.0
const YAW: float = -45.0
const NEAR_DISTANCE: float = 28.0
const START_DISTANCE: float = 52.0
const FAR_DISTANCE: float = 110.0
const TAP_SLOP: float = 17.0
const WHEEL_STEP: float = 0.88
const REACH: float = 18.0
const CENTER: Vector3 = Vector3(32, 0, -32)

var _reach: float = REACH
var _widest: float = FAR_DISTANCE
## Một ngón kéo để vẽ thay vì dời đảo; hai ngón vẫn dời và thu phóng.
var painting: bool = false
## Đang chọn chỗ đặt thì cú chạm nhắm vào ô đất, không vào vật đứng gần đó.
var placing: bool = false
## Nhận điểm chạm trên màn hình, trả về vật có biểu tượng nổi ở đó hoặc null. Hỏi trước khi bắn tia.
var floating: Callable
var _pinched: bool = false
var _focus: Vector3 = CENTER
var _distance: float = START_DISTANCE
var _fingers: Dictionary[int, Vector2] = {}
var _start: Vector2
var _dragging: bool = false
var _glide: Tween


func _ready() -> void:
	fov = 20.0
	near = 1.0
	far = 400.0
	rotation_degrees = Vector3(PITCH, YAW, 0)
	_apply()


## Đảo rộng hơn thì tâm nhìn đi được xa hơn và thu nhỏ được tới lúc thấy cả đảo.
func fit(grid: int) -> void:
	_reach = REACH + (grid - Catalog.UNLOCKED_GRID) / 2.0
	_widest = FAR_DISTANCE * grid / Catalog.UNLOCKED_GRID


func distance() -> float:
	return _distance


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
	var from: Vector3 = _focus
	var from_distance: float = _distance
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
		_fingers.clear()


func _on_touch(touch: InputEventScreenTouch) -> void:
	if touch.pressed:
		if _glide != null:
			_glide.kill()
		_fingers[touch.index] = touch.position
		_dragging = _fingers.size() > 1
		_pinched = _dragging
		_start = touch.position
		return
	if not _fingers.has(touch.index):
		return
	_fingers.erase(touch.index)
	if _fingers.is_empty() and not _dragging and not touch.canceled:
		_tap(touch.position)


func _on_drag(drag: InputEventScreenDrag) -> void:
	if not _fingers.has(drag.index):
		return
	var before: Vector2 = _fingers[drag.index]
	if _fingers.size() == 1:
		if not _dragging and drag.position.distance_to(_start) < TAP_SLOP:
			return
		if painting and not _pinched:
			if not _dragging:
				painted.emit(_cell_at(_start), true)
			painted.emit(_cell_at(drag.position), false)
			_dragging = true
			_fingers[drag.index] = drag.position
			return
		_dragging = true
		_fingers[drag.index] = drag.position
		_set_view(_focus + ground_at(before) - ground_at(drag.position), _distance)
		return
	var other: Vector2 = drag.position
	for index: int in _fingers:
		if index != drag.index:
			other = _fingers[index]
			break
	_fingers[drag.index] = drag.position
	var span: float = maxf(drag.position.distance_to(other), 1.0)
	var center_before: Vector2 = (before + other) / 2
	var center_after: Vector2 = (drag.position + other) / 2
	_set_view(_focus + ground_at(center_before) - ground_at(center_after), _distance)
	_zoom(before.distance_to(other) / span, center_after)


func _zoom(factor: float, screen: Vector2) -> void:
	var before: Vector3 = ground_at(screen)
	_set_view(_focus, _distance * factor)
	_set_view(_focus + before - ground_at(screen), _distance)


func _tap(screen: Vector2) -> void:
	var icon: WorldTarget = null if painting or placing or not floating.is_valid() else floating.call(screen)
	if icon != null:
		target_tapped.emit(icon)
		return
	var from: Vector3 = project_ray_origin(screen)
	var query: PhysicsRayQueryParameters3D = PhysicsRayQueryParameters3D.create(from, from + project_ray_normal(screen) * far, WorldTarget.LAYER)
	var hit: Dictionary = {} if painting or placing else get_world_3d().direct_space_state.intersect_ray(query)
	if not hit.is_empty() and hit["collider"] is WorldTarget:
		target_tapped.emit(hit["collider"] as WorldTarget)
		return
	ground_tapped.emit(_cell_at(screen))


func _cell_at(screen: Vector2) -> Vector2i:
	var ground: Vector3 = ground_at(screen)
	return Vector2i(floori(ground.x), floori(-ground.z))


func _clamp_focus(point: Vector3) -> Vector3:
	return Vector3(clampf(point.x, CENTER.x - _reach, CENTER.x + _reach), 0, clampf(point.z, CENTER.z - _reach, CENTER.z + _reach))


func _set_view(focus: Vector3, new_distance: float) -> void:
	_focus = _clamp_focus(focus)
	_distance = clampf(new_distance, NEAR_DISTANCE, _widest)
	_apply()
	moved.emit()


func _apply() -> void:
	position = _focus + basis.z * _distance
