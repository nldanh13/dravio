class_name TailFire
extends MeshInstance3D
## Ngọn lửa nhỏ ở chót đuôi, bám theo đuôi mà luôn quay về máy quay: một tấm phẳng, một lần vẽ.
## Khối lửa trong .glb của rồng lửa đã được tools/art/cut_flame.py bỏ đi.

const FIRE: Shader = preload("res://shaders/tail_fire.gdshader")
const NOISE: Texture2D = preload("res://assets/models/fire_noise.tres")
## Loài có lửa đuôi.
const SPECIES: Array[String] = ["DRG_006"]
## Chiều cao ngọn lửa theo tuổi, so với thân cỡ gốc. Con non chưa có lửa.
const HEIGHT: PackedFloat32Array = [0.0, 0.32, 0.62]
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
	sheet.size = Vector2(0.9, 1.15)
	sheet.center_offset = Vector3(0, 0.34, 0)
	mesh = sheet
	scale = Vector3.ONE * tall
	cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	# Tấm được xoay trong shader nên khung bao phải phủ mọi hướng.
	custom_aabb = AABB(Vector3.ONE * -1.2, Vector3.ONE * 2.4)
	var paint: ShaderMaterial = ShaderMaterial.new()
	paint.shader = FIRE
	paint.set_shader_parameter(&"noise", NOISE)
	paint.set_shader_parameter(&"seed", randf() * 10.0)
	material_override = paint


func set_moving(moving: bool) -> void:
	(material_override as ShaderMaterial).set_shader_parameter(&"speed", 1.0 if moving else 0.0)
