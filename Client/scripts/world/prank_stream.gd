class_name PrankStream
extends MeshInstance3D
## Luồng phun của rồng chọc phá trên đảo: cùng hình và cùng màu với hơi thở trong trận (shaders/fx/breath, data/battle_fx.json).
## Gốc luồng bám theo miệng đang cử động, đầu luồng dừng ngay sau chỗ trúng, rồi tự dọn.

## Chỗ trúng nằm ở phần này của tấm hình; xem breath.gdshader.
const CONTACT: float = 0.72
## Hình đứt đuôi ở phần cuối, nên sống lâu hơn thời gian phun một chút.
const FADE: float = 0.35

## Hai con đứng sát nhau nên luồng ngắn: vẽ dày hơn trong trận một chút cho dễ thấy.
const THICK: float = 0.3

var _view: DragonView
var _to: Vector3
var _age: float = 0.0
var _seconds: float
var _paint: ShaderMaterial = ShaderMaterial.new()


## [param view] phun về [param to], cùng hệ tọa độ với [param parent], trong [param seconds] giây.
static func pour(parent: Node3D, view: DragonView, to: Vector3, seconds: float) -> PrankStream:
	var stream: PrankStream = PrankStream.new()
	stream._view = view
	stream._to = to
	stream._seconds = seconds + FADE
	parent.add_child(stream)
	return stream


func _ready() -> void:
	var quad: QuadMesh = QuadMesh.new()
	quad.size = Vector2.ONE * 2.0
	mesh = quad
	cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var library: FxLibrary = FxLibrary.main()
	var kind: FxLibrary.Style = library.style(_view.model().element())
	_paint.shader = FxPool.shader("breath")
	_paint.set_shader_parameter(&"color", kind.color)
	_paint.set_shader_parameter(&"core", kind.core)
	for knob: String in kind.knobs:
		_paint.set_shader_parameter(knob, kind.knobs[knob])
	_paint.set_shader_parameter(&"rough", kind.rough)
	_paint.set_shader_parameter(&"form", kind.form)
	_paint.set_shader_parameter(&"grain", FxPool.GRAIN)
	_paint.set_shader_parameter(&"seed", randf())
	material_override = _paint
	_process(0.0)


func _process(delta: float) -> void:
	_age += delta
	if _age >= _seconds or not is_instance_valid(_view):
		queue_free()
		return
	_paint.set_shader_parameter(&"t", _age / _seconds)
	var camera: Camera3D = get_viewport().get_camera_3d()
	var from: Vector3 = DragonPranks.mouth(_view)
	var way: Vector3 = (_to - from) / CONTACT
	var long: float = way.length()
	if camera == null or long < 0.2:
		hide()
		return
	show()
	var ahead: Vector3 = way / long
	var toward: Vector3 = (get_parent() as Node3D).global_basis.inverse() * camera.global_basis.z
	var up: Vector3 = toward.cross(ahead).normalized()
	transform = Transform3D(Basis(ahead, up, ahead.cross(up)) * Basis.from_scale(Vector3(long / 2.0, long * THICK, 1)), from + way / 2.0)
