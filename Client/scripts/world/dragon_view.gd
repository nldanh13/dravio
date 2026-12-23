class_name DragonView
extends Node3D
## Rồng dựng tạm: đầu to, mắt to, màu theo loài. Thở và đi dạo bằng tween, không chạy mã mỗi khung hình.

const SIZES: Array[float] = [0.85, 1.15, 1.45]

var dragon_id: String
var home: Vector3
## Đứng yên trong lúc hướng dẫn để ngón tay chỉ đúng chỗ.
var roaming: bool = false
var _body: Node3D
var _breath: Tween
var _walk: Tween
var _rest: Timer
var _random: RandomNumberGenerator = RandomNumberGenerator.new()


func _init(state: DragonState, p_home: Vector3) -> void:
	dragon_id = state.id
	home = p_home
	position = p_home
	_random.seed = state.id.hash()
	var species: Catalog.Species = Catalog.p1().species(state.species_id)
	var color: Color = species.color if species != null else Color("6fae55")
	var accent: Color = species.accent if species != null else Color("cfe3a0")
	_body = Node3D.new()
	_body.scale = Vector3.ONE * SIZES[state.age]
	add_child(_body)
	build(_body, color, accent)
	add_child(WorldTarget.new(WorldTarget.Kind.DRAGON, dragon_id, Vector3(1.5, 2.0, 1.5) * _body.scale.x))


func _ready() -> void:
	# Mặt quay về phía camera lúc đứng yên.
	rotation_degrees.y = -45.0
	_rest = Timer.new()
	_rest.one_shot = true
	_rest.timeout.connect(_stroll)
	add_child(_rest)
	Settings.changed.connect(_apply_motion)
	_apply_motion()


## Nhảy mừng sau khi máy chủ xác nhận cho ăn hoặc chào.
func cheer() -> void:
	if Settings.reduced_motion:
		return
	var hop: Tween = create_tween()
	for i: int in 2:
		hop.tween_property(_body, "position:y", 0.55, 0.16).set_ease(Tween.EASE_OUT).set_trans(Tween.TRANS_QUAD)
		hop.tween_property(_body, "position:y", 0.0, 0.16).set_ease(Tween.EASE_IN).set_trans(Tween.TRANS_QUAD)


func _apply_motion() -> void:
	if _breath != null:
		_breath.kill()
		_breath = null
	if Settings.reduced_motion:
		_rest.stop()
		if _walk != null:
			_walk.kill()
		return
	var size: Vector3 = Vector3.ONE * _body.scale.x
	_breath = create_tween().set_loops().set_trans(Tween.TRANS_SINE)
	_breath.tween_property(_body, "scale", size * Vector3(1.02, 0.97, 1.02), 0.9)
	_breath.tween_property(_body, "scale", size, 0.9)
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
	_walk = create_tween()
	_walk.tween_property(self, "rotation:y", rotation.y + angle_difference(rotation.y, facing), 0.35)
	_walk.tween_property(self, "position", goal, way.length() / 0.9)
	_walk.tween_property(self, "rotation:y", facing + angle_difference(facing, deg_to_rad(-45.0)), 0.4)
	_walk.tween_callback(func() -> void: _rest.start(_random.randf_range(5.0, 11.0)))


static func build(body: Node3D, color: Color, accent: Color) -> void:
	var belly: Color = accent.lightened(0.35)
	var horn: Color = Color("9a6f4a")
	MeshKit.ball(body, color, Vector3(0.85, 0.95, 0.8), Vector3(0, 0.55, 0))
	MeshKit.ball(body, belly, Vector3(0.6, 0.72, 0.5), Vector3(0, 0.5, 0.2))
	MeshKit.ball(body, color, Vector3(1.05, 0.92, 0.95), Vector3(0, 1.32, 0.08))
	MeshKit.ball(body, color.lightened(0.12), Vector3(0.62, 0.4, 0.45), Vector3(0, 1.16, 0.46))
	for side: float in [-1.0, 1.0]:
		MeshKit.ball(body, Color("fffdf5"), Vector3(0.3, 0.36, 0.16), Vector3(side * 0.27, 1.42, 0.46))
		MeshKit.ball(body, Color("2b1d12"), Vector3(0.2, 0.26, 0.12), Vector3(side * 0.27, 1.4, 0.52))
		MeshKit.ball(body, Color("ffffff"), Vector3(0.08, 0.09, 0.06), Vector3(side * 0.27 + 0.04, 1.47, 0.57))
		MeshKit.ball(body, color.darkened(0.15), Vector3(0.05, 0.05, 0.04), Vector3(side * 0.1, 1.24, 0.67))
		MeshKit.cylinder(body, horn, 0.08, 0.04, 0.5, Vector3(side * 0.28, 1.68, -0.02), Vector3(-10, 0, side * -22))
		MeshKit.cylinder(body, horn, 0.05, 0.02, 0.25, Vector3(side * 0.42, 1.9, -0.02), Vector3(0, 0, side * -65))
		MeshKit.ball(body, color, Vector3(0.42, 0.2, 0.12), Vector3(side * 0.6, 1.36, 0.0), Vector3(0, 0, side * 18))
		MeshKit.ball(body, accent, Vector3(0.62, 0.42, 0.07), Vector3(side * 0.56, 0.86, -0.26), Vector3(0, side * 25, side * 32))
		MeshKit.ball(body, color, Vector3(0.32, 0.3, 0.42), Vector3(side * 0.25, 0.13, 0.12))
		MeshKit.ball(body, color, Vector3(0.2, 0.34, 0.2), Vector3(side * 0.4, 0.68, 0.24), Vector3(-25, 0, side * 25))
	for i: int in 4:
		MeshKit.ball(body, color, Vector3.ONE * (0.42 - i * 0.07), Vector3(0.05 * i * i, 0.24 + 0.05 * i * i, -0.42 - i * 0.18))
	MeshKit.ball(body, accent, Vector3(0.3, 0.42, 0.1), Vector3(0.48, 0.85, -1.02), Vector3(0, 0, -25))
	for i: int in 3:
		MeshKit.ball(body, accent, Vector3(0.1, 0.24, 0.2), Vector3(0, 1.8 - i * 0.32, -0.16 - i * 0.14))
