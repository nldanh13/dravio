class_name Cocoon
extends MeshInstance3D
## Kén ánh sáng quanh rồng đang tiến hóa, màu theo nguyên tố. Đổi hình xong thì kén vỡ thành mảnh sáng (AN12 §2).

const SPEED: float = 0.5
## Đã tới giờ nhận hình mới thì kén nhấp nháy nhanh hơn.
const READY_SPEED: float = 1.0
const APPEAR: float = 0.4
const SHARDS: int = 24
const SHARD_TIME: float = 0.8

static var _egg: SphereMesh

var ready_to_open: bool = false:
	set(value):
		ready_to_open = value
		_follow_settings()
var _paint: ShaderMaterial = ShaderMaterial.new()
var _color: Color


func _init(model: DragonModel, element: String) -> void:
	if _egg == null:
		_egg = SphereMesh.new()
		_egg.radial_segments = 36
		_egg.rings = 18
	mesh = _egg
	_color = Palette.ELEMENTS.get(element, Palette.HONEY).lightened(0.3)
	_paint.shader = preload("res://shaders/cocoon.gdshader")
	_paint.set_shader_parameter(&"tint", _color)
	# Tween chỉ chạy được trên tham số đã có giá trị.
	_paint.set_shader_parameter(&"strength", 1.0)
	_paint.set_shader_parameter(&"flash", 0.0)
	material_override = _paint
	cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	fit(model)


## Lưới gốc là quả cầu đường kính 1; kén chờm quá thân rồng một chút.
func fit(model: DragonModel) -> void:
	var side: float = maxf(model.reach * 2.45, model.height * 1.2)
	scale = Vector3(side, maxf(side * 1.15, model.height * 1.3), side)
	position.y = scale.y * 0.5 - model.height * 0.08


func _ready() -> void:
	Settings.changed.connect(_follow_settings)
	_follow_settings()


func _follow_settings() -> void:
	_paint.set_shader_parameter(&"speed", 0.0 if Settings.reduced_motion else READY_SPEED if ready_to_open else SPEED)


func appear() -> void:
	if Settings.reduced_motion:
		return
	_paint.set_shader_parameter(&"strength", 0.0)
	create_tween().tween_property(_paint, "shader_parameter/strength", 1.0, APPEAR)


## Trắng dần tới khi che hẳn rồng bên trong.
func whiten(tween: Tween, time: float) -> void:
	tween.tween_property(_paint, "shader_parameter/flash", 1.0, time)


## Kén biến mất, chỉ còn mảnh sáng văng ra rồi tự dọn.
func burst() -> void:
	hide()
	if Settings.reduced_motion:
		return
	var shard: BoxMesh = BoxMesh.new()
	shard.size = Vector3(0.09, 0.15, 0.02) * scale.y
	var light: StandardMaterial3D = StandardMaterial3D.new()
	light.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	light.albedo_color = _color.lightened(0.3)
	shard.material = light
	var flying: CPUParticles3D = CPUParticles3D.new()
	flying.mesh = shard
	flying.amount = SHARDS
	flying.lifetime = SHARD_TIME
	flying.one_shot = true
	flying.explosiveness = 1.0
	flying.emission_shape = CPUParticles3D.EMISSION_SHAPE_SPHERE_SURFACE
	flying.emission_sphere_radius = scale.y * 0.4
	flying.direction = Vector3.UP
	flying.spread = 180.0
	flying.initial_velocity_min = scale.y * 1.2
	flying.initial_velocity_max = scale.y * 2.4
	flying.gravity = Vector3.DOWN * scale.y * 1.5
	flying.angular_velocity_min = -360.0
	flying.angular_velocity_max = 360.0
	flying.angle_max = 180.0
	var fade: Curve = Curve.new()
	fade.add_point(Vector2(0, 1))
	fade.add_point(Vector2(1, 0))
	flying.scale_amount_curve = fade
	flying.position = position
	flying.finished.connect(flying.queue_free)
	get_parent().add_child(flying)
	flying.emitting = true
