class_name TailFire
extends MeshInstance3D
## Lửa cháy ở chót đuôi, bám theo đuôi mà ngọn luôn hướng lên. Khối lửa trong .glb đã được tools/art/cut_flame.py bỏ đi.

const SHADER: Shader = preload("res://shaders/tail_fire.gdshader")
## Loài có lửa đuôi.
const SPECIES: Array[String] = ["DRG_006"]
## Chiều cao ngọn lửa theo tuổi, so với thân cỡ gốc. Con non chưa có lửa.
const HEIGHT: PackedFloat32Array = [0.0, 0.36, 0.85]
const SOCKET: NodePath = ^"sk_tail_tip/sk_tail_tip"


static func light(skeleton: Skeleton3D, species_id: String, age: DragonState.Age) -> TailFire:
	if not SPECIES.has(species_id) or HEIGHT[age] <= 0.0:
		return null
	var fire: TailFire = TailFire.new(HEIGHT[age])
	skeleton.get_node(SOCKET).add_child(fire)
	return fire


func _init(tall: float) -> void:
	name = "TailFire"
	var sheet: QuadMesh = QuadMesh.new()
	sheet.size = Vector2(0.8, 1.0)
	sheet.center_offset = Vector3(0, 0.4, 0)
	mesh = sheet
	scale = Vector3.ONE * tall
	cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	# Tấm được xoay trong shader nên khung bao phải phủ mọi hướng.
	custom_aabb = AABB(Vector3.ONE * -1.0, Vector3.ONE * 2.0)
	var paint: ShaderMaterial = ShaderMaterial.new()
	paint.shader = SHADER
	paint.set_shader_parameter(&"seed", randf() * 10.0)
	material_override = paint


func set_moving(moving: bool) -> void:
	(material_override as ShaderMaterial).set_shader_parameter(&"speed", 1.0 if moving else 0.0)
