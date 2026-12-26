class_name WaterFx
extends Node3D
## Nước của một con rồng bị thả xuống biển: tia bắn, vòng sóng, giọt rơi và nước văng khi rũ mình.
## Sống cùng [DragonDip], tự dọn sau khi giọt cuối cùng tan.

const RINGS: int = 10
const DROP: Color = Color("bfe6ee")
const PULL: Vector3 = Vector3(0, -9.0, 0)
const LAST_DROP: float = 1.4

var _rings: MultiMeshInstance3D = MultiMeshInstance3D.new()
## Mỗi vòng: tuổi thọ, số giây đã qua, bán kính và chỗ nằm.
var _lives: PackedFloat32Array = []
var _ages: PackedFloat32Array = []
var _sizes: PackedFloat32Array = []
var _spots: PackedVector3Array = []
var _next: int = 0
var _splash: CPUParticles3D
var _small: CPUParticles3D
## Nước trên mình rồng: nhỏ giọt khi chạy, văng ra khi rũ.
var _drips: CPUParticles3D
var _spray: CPUParticles3D


func _init() -> void:
	name = "Water"
	_lives.resize(RINGS)
	_ages.resize(RINGS)
	_sizes.resize(RINGS)
	_spots.resize(RINGS)
	var plane: PlaneMesh = PlaneMesh.new()
	plane.size = Vector2.ONE * 2.0
	var paint: ShaderMaterial = ShaderMaterial.new()
	paint.shader = preload("res://shaders/water_ring.gdshader")
	plane.material = paint
	var many: MultiMesh = MultiMesh.new()
	many.transform_format = MultiMesh.TRANSFORM_3D
	many.use_colors = true
	many.mesh = plane
	many.instance_count = RINGS
	for i: int in RINGS:
		many.set_instance_transform(i, Transform3D(Basis.from_scale(Vector3.ZERO), Vector3.ZERO))
	_rings.multimesh = many
	_rings.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	_rings.custom_aabb = AABB(Vector3(-200, -2, -200), Vector3(400, 4, 400))
	add_child(_rings)
	_splash = _drops(34, 1.0, 1.0)
	_small = _drops(14, 0.7, 1.0)
	_drips = _drops(12, 0.45, 0.0)
	_drips.one_shot = false
	_spray = _drops(56, 0.6, 0.0)
	_spray.one_shot = false


static func _drops(amount: int, life: float, burst: float) -> CPUParticles3D:
	var out: CPUParticles3D = CPUParticles3D.new()
	var ball: SphereMesh = SphereMesh.new()
	ball.radius = 0.5
	ball.height = 1.0
	ball.radial_segments = 6
	ball.rings = 3
	var paint: StandardMaterial3D = StandardMaterial3D.new()
	paint.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	paint.albedo_color = DROP
	ball.material = paint
	out.mesh = ball
	out.amount = amount
	out.lifetime = life
	out.explosiveness = burst
	out.one_shot = true
	out.emitting = false
	out.local_coords = false
	out.gravity = PULL
	out.direction = Vector3.UP
	out.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	# Giọt nhỏ dần rồi mất, khỏi cần trong suốt.
	var fade: Curve = Curve.new()
	fade.add_point(Vector2(0, 0.7))
	fade.add_point(Vector2(0.3, 1.0))
	fade.add_point(Vector2(1, 0.0))
	out.scale_amount_curve = fade
	return out


func _enter_tree() -> void:
	for drops: CPUParticles3D in [_splash, _small, _drips, _spray] as Array[CPUParticles3D]:
		if drops.get_parent() == null:
			add_child(drops)


## Con rồng cao [param tall] rơi tõm xuống [param at] trên mặt nước.
func splash(at: Vector3, tall: float) -> void:
	_burst(_splash, at, tall, 3.4, 5.6, 26.0, 0.19)
	_ring(at, tall * 1.5, 1.3)
	_ring(at, tall * 0.9, 0.9)


## Đầu vừa trồi lên khỏi mặt nước.
func surface(at: Vector3, tall: float) -> void:
	_burst(_small, at, tall, 1.6, 2.8, 48.0, 0.15)
	_ring(at, tall, 1.0)


func ripple(at: Vector3, tall: float) -> void:
	_ring(at, tall * 0.62, 1.1)


## Nước nhỏ xuống từ mình rồng.
func drip(at: Vector3, tall: float, on: bool) -> void:
	_cling(_drips, at, tall)
	_drips.initial_velocity_max = 0.4
	_drips.spread = 180.0
	_drips.emitting = on


## Rũ mình: nước văng ngang ra mọi phía.
func shake(at: Vector3, tall: float, on: bool) -> void:
	_cling(_spray, at, tall)
	_spray.direction = Vector3.UP
	_spray.spread = 82.0
	_spray.initial_velocity_min = 1.3 * sqrt(tall)
	_spray.initial_velocity_max = 2.7 * sqrt(tall)
	_spray.emitting = on


func _cling(drops: CPUParticles3D, at: Vector3, tall: float) -> void:
	drops.position = at + Vector3.UP * tall * 0.45
	drops.emission_shape = CPUParticles3D.EMISSION_SHAPE_SPHERE
	drops.emission_sphere_radius = tall * 0.26
	drops.scale_amount_min = 0.07 * sqrt(tall)
	drops.scale_amount_max = 0.13 * sqrt(tall)


func _burst(drops: CPUParticles3D, at: Vector3, tall: float, slow: float, fast: float, spread: float, size: float) -> void:
	drops.position = at
	drops.emission_shape = CPUParticles3D.EMISSION_SHAPE_RING
	drops.emission_ring_axis = Vector3.UP
	drops.emission_ring_height = 0.05
	drops.emission_ring_radius = tall * 0.38
	drops.emission_ring_inner_radius = tall * 0.12
	drops.spread = spread
	drops.initial_velocity_min = slow * sqrt(tall)
	drops.initial_velocity_max = fast * sqrt(tall)
	drops.scale_amount_min = size * 0.35 * tall
	drops.scale_amount_max = size * tall
	drops.restart()
	drops.emitting = true


func _ring(at: Vector3, radius: float, seconds: float) -> void:
	_spots[_next] = Vector3(at.x, at.y + 0.02 + 0.002 * _next, at.z)
	_sizes[_next] = radius
	_lives[_next] = seconds
	_ages[_next] = 0.0
	_next = (_next + 1) % RINGS


func _process(delta: float) -> void:
	for i: int in RINGS:
		if _lives[i] <= 0.0:
			continue
		_ages[i] += delta
		var part: float = _ages[i] / _lives[i]
		if part >= 1.0:
			_lives[i] = 0.0
			_rings.multimesh.set_instance_transform(i, Transform3D(Basis.from_scale(Vector3.ZERO), Vector3.ZERO))
			continue
		_rings.multimesh.set_instance_transform(i, Transform3D(Basis.from_scale(Vector3.ONE * _sizes[i]), _spots[i]))
		_rings.multimesh.set_instance_color(i, Color(part, 0, 0))


## Không sinh thêm nước; dọn đi khi những giọt còn lại đã tan.
func finish() -> void:
	_drips.emitting = false
	_spray.emitting = false
	var last: Tween = create_tween()
	last.tween_interval(LAST_DROP)
	last.tween_callback(queue_free)
