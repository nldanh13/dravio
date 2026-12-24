class_name DragonView
extends Node3D
## Rồng trên đảo: đi dạo quanh chỗ ở, ăn và nhảy mừng khi máy chủ xác nhận. Không chạy mã mỗi khung hình.

## Nửa quay về phía camera để thấy cả mặt lẫn lưng.
const REST_YAW: float = -27.0

var dragon_id: String
var home: Vector3
## Đứng yên trong lúc hướng dẫn để ngón tay chỉ đúng chỗ.
var roaming: bool = false
var _age: DragonState.Age
var _form: String = ""
var _look: String = ""
var _model: DragonModel
var _target: WorldTarget
var _walk: Tween
var _rest: Timer
var _random: RandomNumberGenerator = RandomNumberGenerator.new()


func _init(state: DragonState, p_home: Vector3) -> void:
	dragon_id = state.id
	home = p_home
	position = p_home
	_random.seed = state.id.hash()
	_dress(state)


func _ready() -> void:
	rotation_degrees.y = REST_YAW
	_rest = Timer.new()
	_rest.one_shot = true
	_rest.timeout.connect(_stroll)
	add_child(_rest)
	Settings.changed.connect(_apply_motion)
	_apply_motion()


## Rồng lớn lên thì đổi hình theo tuổi mới.
func refresh(state: DragonState) -> void:
	if state.age == _age and state.form == _form and GeneLook.key(state.known_genes) == _look:
		return
	_model.queue_free()
	_target.queue_free()
	_dress(state)


func _dress(state: DragonState) -> void:
	_age = state.age
	_form = state.form
	_look = GeneLook.key(state.known_genes)
	_model = DragonModel.new(state.species_id, state.age, state.form, state.known_genes)
	add_child(_model)
	_target = WorldTarget.new(WorldTarget.Kind.DRAGON, dragon_id, Vector3(1.3, _model.height * 0.9, 1.3))
	add_child(_target)


func cheer() -> void:
	_stand()
	_model.play(&"happy")


func eat() -> void:
	_stand()
	_model.play(&"eat")


func _stand() -> void:
	if _walk != null and _walk.is_running():
		_walk.kill()
		_rest.start(3.0)


func _apply_motion() -> void:
	if Settings.reduced_motion:
		_rest.stop()
		if _walk != null:
			_walk.kill()
	elif _walk == null or not _walk.is_running():
		_rest.start(_random.randf_range(4.0, 9.0))


func _stroll() -> void:
	if not roaming:
		_rest.start(2.0)
		return
	var goal: Vector3 = home + Vector3(_random.randf_range(-1.6, 1.6), 0, _random.randf_range(-1.6, 1.6))
	var way: Vector3 = goal - position
	if way.length() < 0.4:
		_rest.start(3.0)
		return
	var facing: float = atan2(way.x, way.z)
	_model.play(&"walk")
	_walk = create_tween()
	_walk.tween_property(self, "rotation:y", rotation.y + angle_difference(rotation.y, facing), 0.35)
	_walk.tween_property(self, "position", goal, way.length() / 0.9)
	_walk.tween_property(self, "rotation:y", facing + angle_difference(facing, deg_to_rad(REST_YAW)), 0.4)
	_walk.tween_callback(func() -> void:
		_model.play(&"idle")
		_rest.start(_random.randf_range(5.0, 11.0)))
