class_name FxDusk
extends MeshInstance3D
## Ánh sáng của chiêu trên mặt sân: nền tối nhẹ để màu nổi lên, và vài vũng sáng màu nguyên tố. Cả sân chỉ tốn một lượt vẽ, lúc không có chiêu thì không vẽ.

const LAMPS: int = 3
## Tối nhất chừng này, vẫn nhìn rõ ô sân.
const DEPTH: float = 0.62
const HEIGHT: float = 0.035

class Lamp extends RefCounted:
	var at: Vector2
	var radius: float = 1.0
	var power: float = 0.0
	var tint: Color = Color.WHITE

var _paint: ShaderMaterial = ShaderMaterial.new()
var _lamps: Array[Lamp] = []
var _next: int = 0
var _veil: float = 0.0
var _fade: Tween


func _init() -> void:
	var ground: PlaneMesh = PlaneMesh.new()
	ground.size = Vector2(20, 15)
	mesh = ground
	position.y = HEIGHT
	cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	_paint.shader = preload("res://shaders/battle_dusk.gdshader")
	# Dưới bóng chân, vùng cảnh báo và mọi hiệu ứng trên đất.
	_paint.render_priority = -2
	material_override = _paint
	for i: int in LAMPS:
		_lamps.append(Lamp.new())
	_show()


## Tối dần trong [param rise] giây, giữ [param hold] giây rồi sáng lại. Chiêu sau nối vào thì giữ tối, không nhấp nháy.
func fall(rise: float, hold: float) -> void:
	if _fade != null:
		_fade.kill()
	_fade = create_tween()
	_fade.tween_method(_set_veil, _veil, DEPTH, rise)
	_fade.tween_interval(hold)
	_fade.tween_method(_set_veil, DEPTH, 0.0, 0.45)


## Vũng sáng bùng nhanh rồi tắt dần quanh [param at].
func spill(at: Vector3, radius: float, tint: Color, power: float, seconds: float, delay: float = 0.0) -> void:
	var lamp: Lamp = Lamp.new()
	lamp.at = Vector2(at.x, at.z)
	lamp.radius = radius
	# Nhân vào cát nên màu phải sáng, nếu không thành vết bẩn.
	lamp.tint = tint.lerp(Color.WHITE, 0.42)
	_lamps[_next] = lamp
	_next = (_next + 1) % LAMPS
	var run: Tween = create_tween()
	run.tween_interval(delay)
	run.tween_method(func(t: float) -> void:
		lamp.power = power * smoothstep(0.0, 0.12, t) * (1.0 - smoothstep(0.25, 1.0, t))
		_show(), 0.0, 1.0, seconds)


func _set_veil(value: float) -> void:
	_veil = value
	_show()


func _show() -> void:
	var places: PackedVector4Array = []
	var tints: PackedColorArray = []
	var lit: bool = _veil > 0.001
	for lamp: Lamp in _lamps:
		places.append(Vector4(lamp.at.x, lamp.at.y, lamp.radius, lamp.power))
		tints.append(lamp.tint)
		lit = lit or lamp.power > 0.001
	visible = lit
	_paint.set_shader_parameter(&"amount", _veil)
	_paint.set_shader_parameter(&"lamps", places)
	_paint.set_shader_parameter(&"tints", tints)
