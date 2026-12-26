class_name PersonView
extends Node3D
## Một người trên đảo: đi theo đường vòng qua nhà cửa rồi làm việc hoặc cử chỉ của mình.
## Chỉ để nhìn: không chắn đường rồng, không có chỉ số. Không chạy mã mỗi khung hình.

const SPEED: float = 1.1
const TURN_TIME: float = 0.3
## Đường dài hơn chừng này giây thì mờ đi rồi hiện ở nơi tới, để người chơi khỏi chờ (AN06 §3).
const LONGEST: float = 6.0
const FADE: float = 0.35
## Thấp hơn cửa nhà và mái nhà, vẫn đủ to để thấy mặt.
const SIZE: Vector3 = Vector3.ONE * 0.7

var model: PersonModel
## Cấp công trình mà người thợ này đang xây tới.
var goal_level: int = 0
## Chỗ gõ búa được giao, kể cả khi thợ còn đang tới.
var work_spot: Vector3 = Vector3.INF
## Những đoạn còn đi bộ trước khi vào nền công trình hoặc chuyển chỗ.
var _delivery: Array[Vector3] = []
var _walk_limit: float = LONGEST / 2
var _paths: IslandPaths
var _walk: Tween
var _walking_seconds: float = 0.0
var _turn: Tween


func _init(look: PersonModel.Look, paths: IslandPaths, spot: Vector3, outfit: String = "") -> void:
	_paths = paths
	position = spot
	rotation_degrees.y = DragonView.REST_YAW
	model = PersonModel.new(look, outfit)
	model.scale = SIZE
	add_child(model)


func _ready() -> void:
	Settings.reduced_motion_changed.connect(_finish_motion)


## Khi màn Cài đặt che đảo, Tween đang tạm dừng. Đi hết chặng ngay để vẫn gọi
## đúng một lần việc khi tới nơi, kể cả lúc đang thu nhỏ để chuyển chỗ.
func _finish_motion() -> void:
	if not Settings.reduced_motion or is_queued_for_deletion():
		return
	if _turn != null and _turn.is_running():
		_turn.custom_step(TURN_TIME)
	if is_walking():
		# Dư 1 ms mô phỏng để sai số khi trừ từng chặng không giữ lại
		# callback tới nơi trong lúc màn Cài đặt đang tạm dừng đảo.
		_walk.custom_step(_walking_seconds + 2.0 * FADE + 0.001)


func is_walking() -> bool:
	return _walk != null and _walk.is_running()


func delivery_blocked() -> bool:
	var from := position
	for point: Vector3 in _delivery:
		if not _paths.clear_segment(from, point):
			return true
		from = point
	return false


func stop() -> void:
	_delivery.clear()
	if _walk != null:
		_walk.kill()
		_walk = null
	model.set_loaded(false)
	model.scale = SIZE


## Tới [param goal] rồi gọi [param then]. [param hurry] thì đường dài chỉ đi một đoạn, chỗ không có đường thì khỏi đi, rồi hiện ở nơi tới.
## [param loaded] thì vác bó gỗ trên vai.
## [param entry] là tâm ô kề chỗ làm, chỉ thợ mới bước từ đó vào mép nền.
func travel(goal: Vector3, then: Callable, hurry: bool = false, loaded: bool = false, entry: Vector3 = Vector3.INF) -> void:
	# Đổi lối giữa chặng không đặt bó gỗ xuống hay tính lại ba giây từ đầu.
	var rerouting := entry != Vector3.INF and not _delivery.is_empty() and is_walking() and not Settings.reduced_motion
	if rerouting:
		_walk_limit = maxf(0.0, _walk_limit - _walk.get_total_elapsed_time())
		_walk.kill()
		_delivery.clear()
	else:
		stop()
		_walk_limit = LONGEST / 2
	# Nhà mới phủ lên người thợ thì không còn chỗ để đi hoặc thu nhỏ tại chỗ.
	var covered := rerouting and not _paths.is_free(IslandPaths.cell_of(position))
	var way := PackedVector3Array() if covered else _paths.route(position, goal if entry == Vector3.INF else entry)
	if entry != Vector3.INF and not way.is_empty():
		way.append(goal)
	if Settings.reduced_motion or not is_inside_tree() or way.is_empty() and not hurry:
		position = goal
		then.call()
		return
	_walking_seconds = 0.0
	if way.is_empty():
		_walk = create_tween()
		_hop(goal, covered)
		_walk.tween_callback(_arrive.bind(then))
		return
	if not rerouting:
		var gait: StringName = &"carry" if loaded else &"walk"
		model.set_loaded(loaded)
		model.rest = gait
		model.play(gait, SPEED / SIZE.x)
	_walk = create_tween()
	var from: Vector3 = position
	var yaw: float = rotation.y
	var spent: float = 0.0
	for stop_at: Vector3 in way:
		var step: Vector3 = stop_at - from
		if step.length() < 0.05:
			continue
		var facing: float = yaw + angle_difference(yaw, atan2(step.x, step.z))
		var seconds: float = step.length() / SPEED
		# A* gộp các ô thẳng hàng. Chặng đầu đã có thể dài hơn ba giây.
		var fade := hurry and spent + seconds > _walk_limit
		if fade:
			seconds = _walk_limit - spent
		var end := from.move_toward(stop_at, SPEED * seconds) if fade else stop_at
		_walk.tween_property(self, "position", end, seconds)
		_walk.parallel().tween_property(self, "rotation:y", facing, minf(TURN_TIME, seconds))
		# Bước cuối từ ô kề vào chỗ gõ búa được phép đi trên nền nhà.
		if entry != Vector3.INF and stop_at != goal:
			_delivery.append(end)
			_walk.tween_callback(func() -> void: _delivery.pop_front())
		from = stop_at
		yaw = facing
		spent += seconds
		if fade:
			_hop(goal)
			break
	_walking_seconds = spent
	_walk.tween_callback(_arrive.bind(then))


## Thu nhỏ rồi hiện ra ở nơi tới.
func _hop(goal: Vector3, covered: bool = false) -> void:
	if covered:
		model.scale = SIZE * 0.01
		position = goal
	else:
		_walk.tween_property(model, "scale", SIZE * 0.01, FADE)
		_walk.tween_callback(func() -> void: position = goal)
	_walk.tween_property(model, "scale", SIZE, FADE)


func _arrive(then: Callable) -> void:
	_walk = null
	model.set_loaded(false)
	model.rest = &"idle"
	then.call()


func face(yaw: float) -> void:
	if _turn != null:
		_turn.kill()
	if Settings.reduced_motion or not is_inside_tree():
		rotation.y = yaw
		return
	_turn = create_tween()
	_turn.tween_property(self, "rotation:y", rotation.y + angle_difference(rotation.y, yaw), TURN_TIME)


func look_at_point(point: Vector3) -> void:
	face(atan2(point.x - position.x, point.z - position.z))
