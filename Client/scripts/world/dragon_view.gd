class_name DragonView
extends Node3D
## Rồng trên đảo: tới chỗ làm, đi dạo, chào bạn, nằm ngủ, ăn và nhảy mừng khi máy chủ xác nhận.
## Chỗ đứng chỉ để nhìn, mỗi máy có thể khác nhau. Không chạy mã mỗi khung hình.

## Nửa quay về phía camera để thấy cả mặt lẫn lưng.
const REST_YAW: float = -27.0
const SPEED: PackedFloat32Array = [0.8, 0.95, 1.1]
const TURN_TIME: float = 0.3
## Đi dạo cách chỗ ở tối đa chừng này ô.
const WANDER: int = 5
const TALK_DISTANCE: float = 2.2
## Khoảng trống quanh chỗ định tới.
const ROOM: float = 2.6

var dragon_id: String
var home: Vector3
## Đứng yên trong lúc hướng dẫn để ngón tay chỉ đúng chỗ.
var roaming: bool = false
var mood: MoodRules.Mood = MoodRules.Mood.FREE
var _age: DragonState.Age
var _form: String = ""
var _look: String = ""
var _model: DragonModel
var _target: WorldTarget
var _walk: Tween
var _rest: Timer
var _random: RandomNumberGenerator = RandomNumberGenerator.new()
var _paths: IslandPaths
var _herd: Dictionary[String, DragonView]
## Công trình đang làm và chỗ đứng cạnh nó; rỗng khi rảnh.
var _job: String = ""
var _post: Vector3


func _init(state: DragonState, p_home: Vector3, paths: IslandPaths, herd: Dictionary[String, DragonView]) -> void:
	dragon_id = state.id
	home = p_home
	position = p_home
	_paths = paths
	_herd = herd
	_random.seed = state.id.hash()
	_dress(state)


func _ready() -> void:
	rotation_degrees.y = REST_YAW
	_rest = Timer.new()
	_rest.one_shot = true
	_rest.timeout.connect(_next)
	add_child(_rest)
	Settings.changed.connect(_next)
	# Mở đảo ra thì ai đang làm đã ở sẵn chỗ làm.
	position = _place()
	_arrive()


## Rồng lớn lên, tiến hóa hoặc lộ gen thì đổi hình. [param post] là chỗ làm ở công trình [param job], bỏ trống khi rảnh.
func refresh(state: DragonState, p_mood: MoodRules.Mood, job: String = "", post: Vector3 = Vector3.ZERO) -> void:
	if state.age != _age or state.form != _form or GeneLook.key(state.known_genes) != _look:
		_model.queue_free()
		_target.queue_free()
		_dress(state)
	if p_mood == mood and job == _job and post == _post:
		return
	mood = p_mood
	_job = job
	_post = post
	if is_node_ready():
		_halt()
		_next()


func _dress(state: DragonState) -> void:
	_age = state.age
	_form = state.form
	_look = GeneLook.key(state.known_genes)
	var pose: StringName = _model.rest if _model != null else &"idle"
	_model = DragonModel.new(state.species_id, state.age, state.form, state.known_genes)
	_model.rest = pose
	add_child(_model)
	_target = WorldTarget.new(WorldTarget.Kind.DRAGON, dragon_id, Vector3(1.3, _model.height * 0.9, 1.3))
	add_child(_target)


func cheer() -> void:
	_stand()
	_model.play(&"happy")


func eat() -> void:
	_stand()
	_model.play(&"eat")


## Bạn vừa tới nơi: quay lại nhìn và mừng.
func greet(friend: DragonView) -> void:
	if not is_idle():
		return
	_model.rest = &"idle"
	_face(friend.position)
	cheer()
	_rest.start(_random.randf_range(4.0, 7.0))


## Đang rảnh và đứng yên, có thể chào.
func is_idle() -> bool:
	return mood == MoodRules.Mood.FREE and roaming and _model.rest == &"idle" and not _is_walking()


## Công trình hoặc cây cối vừa đổi chỗ: đường cũ có thể đã bị chắn.
func reroute() -> void:
	if _is_walking():
		_halt()
		_next()


func _is_walking() -> bool:
	return _walk != null and _walk.is_running()


func _halt() -> void:
	if _walk != null:
		_walk.kill()
	_rest.stop()


func _stand() -> void:
	if _is_walking():
		_halt()
		_rest.start(3.0)


func _place() -> Vector3:
	return home if _job.is_empty() else _post


## Việc kế tiếp: về đúng chỗ nếu đang ở xa, không thì đi dạo.
func _next() -> void:
	if _is_walking() and not Settings.reduced_motion:
		return
	var free: bool = mood == MoodRules.Mood.FREE and roaming and not Settings.reduced_motion
	var reach: float = WANDER * 1.5 if free else 0.2
	if position.distance_to(_place()) > reach:
		_travel(_place(), _arrive)
	elif free:
		_amble()
	else:
		_halt()
		_arrive()


func _arrive() -> void:
	match mood:
		MoodRules.Mood.WORKING: _model.rest = &"work"
		MoodRules.Mood.ASLEEP: _model.rest = &"sleep"
		_: _model.rest = &"idle"
	if not _job.is_empty():
		# Quay nửa về công trình, nửa về camera để còn thấy mặt.
		_turn_to(lerp_angle(_paths.facing(_job, _post), deg_to_rad(REST_YAW), 0.45))
	if mood == MoodRules.Mood.FREE and not Settings.reduced_motion:
		_rest.start(_random.randf_range(4.0, 9.0))


## Rảnh thì phần lớn đi dạo, thỉnh thoảng nằm nghỉ, nhảy chơi hoặc sang chào một con đang rảnh.
func _amble() -> void:
	var roll: float = _random.randf()
	if _model.rest == &"idle" and roll < 0.12:
		_model.rest = &"sleep"
		_rest.start(_random.randf_range(12.0, 24.0))
		return
	_model.rest = &"idle"
	if roll < 0.2:
		_model.play(&"happy")
		_rest.start(_random.randf_range(4.0, 8.0))
		return
	if roll < 0.45:
		for id: String in _herd:
			var friend: DragonView = _herd[id]
			if friend != self and friend.is_idle() and position.distance_to(friend.position) < WANDER * 2.0:
				var gap: Vector3 = (position - friend.position).normalized() * TALK_DISTANCE
				_travel(friend.position + (gap if gap != Vector3.ZERO else Vector3(TALK_DISTANCE, 0, 0)), _meet.bind(friend))
				return
	var near: Vector2i = IslandPaths.cell_of(home) + Vector2i(_random.randi_range(-WANDER, WANDER), _random.randi_range(-WANDER, WANDER))
	if not _paths.is_free(near) or _is_crowded(RoadView.middle(near)):
		_rest.start(1.5)
		return
	_travel(RoadView.middle(near), _pause)


## Có bạn đứng ngay đó thì chọn chỗ khác, khỏi chồng lên nhau.
func _is_crowded(spot: Vector3) -> bool:
	for id: String in _herd:
		if _herd[id] != self and _herd[id].position.distance_to(spot) < ROOM:
			return true
	return false


func _pause() -> void:
	_turn_to(deg_to_rad(REST_YAW))
	_rest.start(_random.randf_range(5.0, 11.0))


func _meet(friend: DragonView) -> void:
	if is_instance_valid(friend) and friend.is_idle() and position.distance_to(friend.position) < TALK_DISTANCE * 1.6:
		_face(friend.position)
		_model.play(&"happy")
		friend.greet(self)
	_rest.start(_random.randf_range(4.0, 7.0))


## Đi theo đường vòng qua nhà cửa rồi gọi [param then]. Khi giảm chuyển động thì hiện thẳng ở nơi đến.
func _travel(goal: Vector3, then: Callable) -> void:
	_halt()
	_model.rest = &"idle"
	if Settings.reduced_motion:
		position = goal
		then.call()
		return
	var way: PackedVector3Array = _paths.route(position, goal)
	if way.is_empty():
		# Bị quây kín: việc và chỗ ngủ thì vẫn phải tới, đi dạo thì thôi.
		if goal != _place():
			_rest.start(3.0)
			return
		way = PackedVector3Array([goal])
	_model.play(&"walk", SPEED[_age])
	_walk = create_tween()
	var from: Vector3 = position
	var yaw: float = rotation.y
	for stop: Vector3 in way:
		var step: Vector3 = stop - from
		if step.length() < 0.05:
			continue
		var facing: float = yaw + angle_difference(yaw, atan2(step.x, step.z))
		var seconds: float = step.length() / SPEED[_age]
		_walk.tween_property(self, "position", stop, seconds)
		_walk.parallel().tween_property(self, "rotation:y", facing, minf(TURN_TIME, seconds))
		from = stop
		yaw = facing
	_walk.tween_callback(_finish.bind(then))


func _finish(then: Callable) -> void:
	_walk = null
	_model.play(&"idle")
	then.call()


func _face(point: Vector3) -> void:
	_turn_to(atan2(point.x - position.x, point.z - position.z))


func _turn_to(yaw: float) -> void:
	if Settings.reduced_motion or not is_inside_tree():
		rotation.y = yaw
		return
	create_tween().tween_property(self, "rotation:y", rotation.y + angle_difference(rotation.y, yaw), TURN_TIME)
