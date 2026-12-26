class_name PrankBolt
extends MeshInstance3D
## Tia điện gãy khúc từ mũi rồng sấm sang con bị giật, nháy vài lần rồi tắt.

const FLICKERS: int = 6
const BEAT: float = 0.08
const JOINTS: int = 7

var _from: Vector3
var _to: Vector3
var _lines: ImmediateMesh = ImmediateMesh.new()


static func strike(parent: Node, from: Vector3, to: Vector3) -> PrankBolt:
	var bolt: PrankBolt = PrankBolt.new()
	bolt._from = from
	bolt._to = to
	parent.add_child(bolt)
	return bolt


func _ready() -> void:
	mesh = _lines
	cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var paint: StandardMaterial3D = StandardMaterial3D.new()
	paint.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	paint.cull_mode = BaseMaterial3D.CULL_DISABLED
	paint.vertex_color_use_as_albedo = true
	material_override = paint
	var beat: Tween = create_tween()
	for i: int in FLICKERS:
		beat.tween_callback(_draw_line)
		beat.tween_interval(BEAT)
	beat.tween_callback(queue_free)


func _draw_line() -> void:
	_lines.clear_surfaces()
	var camera: Camera3D = get_viewport().get_camera_3d()
	var toward: Vector3 = global_basis.inverse() * camera.global_basis.z if camera != null else Vector3.UP
	var way: Vector3 = _to - _from
	var side: Vector3 = way.cross(toward).normalized()
	var joints: PackedVector3Array = []
	for i: int in JOINTS + 1:
		var bend: float = 0.0 if i == 0 or i == JOINTS else randf_range(-0.17, 0.17)
		joints.append(_from + way * i / JOINTS + side * bend)
	_ribbon(joints, side * 0.055, Color(1.0, 0.95, 0.5))


func _ribbon(joints: PackedVector3Array, half: Vector3, tint: Color) -> void:
	_lines.surface_begin(Mesh.PRIMITIVE_TRIANGLE_STRIP)
	for i: int in joints.size():
		var thin: float = 0.35 if i == joints.size() - 1 else 1.0
		_lines.surface_set_color(tint)
		_lines.surface_add_vertex(joints[i] - half * thin)
		_lines.surface_set_color(tint)
		_lines.surface_add_vertex(joints[i] + half * thin)
	_lines.surface_end()
