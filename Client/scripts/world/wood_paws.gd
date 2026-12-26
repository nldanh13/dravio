extends RefCounted
## Bóng dưới bàn chân và dưới thân. Phần đặt bàn chân xuống đất nằm ở tools/models/dragon_feet.gd.

static var _shadows: Dictionary[String, ArrayMesh] = {}
static var _short_fade: ShaderMaterial


## Một lưới nhỏ dùng chung theo loài. GPU ép bóng xuống sàn sau khi biến dạng
## theo xương, không cần đọc lại tư thế từng chân mỗi khung hình.
static func shadow(skeleton: Skeleton3D, body: MeshInstance3D, id: String) -> MeshInstance3D:
	if not _shadows.has(id):
		var tool := SurfaceTool.new()
		tool.begin(Mesh.PRIMITIVE_TRIANGLES)
		var coil := skeleton.find_bone("spine_04") >= 0
		var core := "spine_04" if coil else "pelvis"
		var size := Vector2(1.28, 1.25) if coil else Vector2(0.82, 1.08)
		_spot(tool, body.skin, skeleton.find_bone(core), Vector2(0, -0.18 if coil else 0.02), size, false)
		if id == "DRG_001":
			# Tâm đế tiếp đất ở LOD0. Đầu gối nằm lùi sau các ngón chân.
			_spot(tool, body.skin, skeleton.find_bone("leg_fl_lower"), Vector2(0.318, 0.546))
			_spot(tool, body.skin, skeleton.find_bone("leg_fr_lower"), Vector2(-0.349, 0.502))
			_spot(tool, body.skin, skeleton.find_bone("leg_hl_lower"), Vector2(0.314, -0.329))
			_spot(tool, body.skin, skeleton.find_bone("leg_hr_lower"), Vector2(-0.345, -0.338))
		var material := ShaderMaterial.new()
		material.shader = preload("res://assets/shaders/dragon_ground.gdshader")
		tool.set_material(material)
		_shadows[id] = tool.commit()
	var contact := MeshInstance3D.new()
	contact.name = "Contact"
	contact.mesh = _shadows[id]
	contact.skin = body.skin
	contact.skeleton = ^".."
	contact.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	shadow_range(contact, false)
	skeleton.add_child(contact)
	return contact


## Bộ mào tiến hóa đã thêm một lượt vẽ. Trên máy yếu chỉ giữ bóng của
## những con này khi nhìn gần, mờ hết trước cả ngưỡng cắt khi zoom vào.
static func shadow_range(contact: MeshInstance3D, near_only: bool) -> void:
	contact.visibility_range_end = 28.0 if near_only else 68.0
	contact.visibility_range_end_margin = 1.0 if near_only else 2.0
	if near_only and _short_fade == null:
		_short_fade = ShaderMaterial.new()
		_short_fade.shader = preload("res://assets/shaders/dragon_ground.gdshader")
		_short_fade.set_shader_parameter(&"fade_range", Vector2(22.0, 27.0))
	contact.material_override = _short_fade if near_only else null


static func _spot(tool: SurfaceTool, skin: Skin, bone: int, center: Vector2, radius: Vector2 = Vector2(0.235, 0.27), paw: bool = true) -> void:
	for bind: int in skin.get_bind_count():
		if skin.get_bind_bone(bind) != bone:
			continue
		for uv: Vector2 in [Vector2.ZERO, Vector2.RIGHT, Vector2.ONE, Vector2.ONE, Vector2.DOWN, Vector2.ZERO]:
			tool.set_bones(PackedInt32Array([bind, 0, 0, 0]))
			tool.set_weights(PackedFloat32Array([1, 0, 0, 0]))
			tool.set_color(Color.WHITE if paw else Color.BLACK)
			tool.set_uv(uv)
			var point := center + radius * (uv * 2.0 - Vector2.ONE)
			tool.add_vertex(Vector3(point.x, 0.0, point.y))
		return
