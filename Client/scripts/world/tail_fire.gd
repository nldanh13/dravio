class_name TailFire
extends MeshInstance3D
## Lửa cháy hoặc tia điện ở chót đuôi, bám theo đuôi mà luôn quay về máy quay.
## Khối lửa trong .glb của rồng lửa đã được tools/art/cut_flame.py bỏ đi.

const FIRE: Shader = preload("res://shaders/tail_fire.gdshader")
const SPARK: Shader = preload("res://shaders/tail_spark.gdshader")
## Loài có lửa đuôi.
const SPECIES: Array[String] = ["DRG_006"]
## Chiều cao ngọn lửa theo tuổi, so với thân cỡ gốc. Con non chưa có lửa.
const HEIGHT: PackedFloat32Array = [0.0, 0.36, 0.85]
## Loài có tia điện quanh chót đuôi.
const SPARKS: Array[String] = ["DRG_008"]
const SPARK_SIZE: PackedFloat32Array = [0.0, 0.5, 0.85]
const SOCKET: NodePath = ^"sk_tail_tip/sk_tail_tip"


static func light(skeleton: Skeleton3D, species_id: String, age: DragonState.Age) -> TailFire:
	var sparks: bool = SPARKS.has(species_id)
	var size: float = SPARK_SIZE[age] if sparks else HEIGHT[age]
	if not (sparks or SPECIES.has(species_id)) or size <= 0.0:
		return null
	var fire: TailFire = TailFire.new(size, sparks)
	skeleton.get_node(SOCKET).add_child(fire)
	return fire


func _init(tall: float, sparks: bool) -> void:
	name = "TailFire"
	var sheet: QuadMesh = QuadMesh.new()
	sheet.size = Vector2(1.0, 1.0) if sparks else Vector2(1.1, 1.15)
	sheet.center_offset = Vector3(0, -0.3 if sparks else 0.3, 0)
	mesh = sheet
	scale = Vector3.ONE * tall
	cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	# Tấm được xoay trong shader nên khung bao phải phủ mọi hướng.
	custom_aabb = AABB(Vector3.ONE * -1.3, Vector3.ONE * 2.6)
	var paint: ShaderMaterial = ShaderMaterial.new()
	paint.shader = SPARK if sparks else FIRE
	paint.set_shader_parameter(&"seed", randf() * 10.0)
	material_override = paint


func set_moving(moving: bool) -> void:
	(material_override as ShaderMaterial).set_shader_parameter(&"speed", 1.0 if moving else 0.0)
