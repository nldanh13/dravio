class_name DecorModel
extends RefCounted
## Hình của 30 món trang trí: sáu loại, năm bộ, mỗi món một lưới để cả đảo vẽ ít lượt.
## Model của họa sĩ nằm trong assets/models/props, làm bằng tools/art/prepare_prop.py.

## Vị trí của đèn trong sáu loại: hoa, cây, đèn, tượng, cờ, đá.
const LANTERN: int = 2
const ICON: int = 192

static var _paint: StandardMaterial3D
static var _sheet: ImageTexture


static func paint() -> StandardMaterial3D:
	if _paint == null:
		_paint = StandardMaterial3D.new()
		_paint.vertex_color_use_as_albedo = true
		_paint.vertex_color_is_srgb = true
		_paint.roughness = 1.0
		_paint.specular_mode = BaseMaterial3D.SPECULAR_DISABLED
	return _paint


static func mesh(type_id: String) -> ArrayMesh:
	return load("%s%s.res" % [BuildingView.PROPS, type_id])


## Model của họa sĩ mang ảnh màu riêng; lưới dựng từ khối thì cần màu đỉnh của [method paint].
static func cover(shape: Mesh) -> Material:
	return paint() if shape.surface_get_material(0) == null else null


static func is_lantern(type_id: String) -> bool:
	return _index(type_id) % DecorRules.PER_SET == LANTERN


static func instance(type_id: String) -> MeshInstance3D:
	var node: MeshInstance3D = MeshInstance3D.new()
	node.mesh = mesh(type_id)
	node.material_override = cover(node.mesh)
	return node


## Ảnh nhỏ cho thẻ. Cả 30 món chụp một lần từ chính mô hình, nên ảnh luôn khớp với đảo.
static func icon(type_id: String) -> Texture2D:
	if _sheet == null:
		var size: Vector2i = Vector2i(DecorRules.PER_SET, DecorRules.SETS.size()) * ICON
		_sheet = ImageTexture.create_from_image(Image.create_empty(size.x, size.y, false, Image.FORMAT_RGBA8))
		_photograph(size)
	var at: int = _index(type_id)
	var out: AtlasTexture = AtlasTexture.new()
	out.atlas = _sheet
	out.region = Rect2(at % DecorRules.PER_SET * ICON, at / DecorRules.PER_SET * ICON, ICON, ICON)
	return out


static func _photograph(size: Vector2i) -> void:
	var view: SubViewport = SubViewport.new()
	view.size = size
	view.own_world_3d = true
	view.transparent_bg = true
	view.msaa_3d = Viewport.MSAA_DISABLED if Gpu.is_software() else Viewport.MSAA_4X
	view.render_target_update_mode = SubViewport.UPDATE_ONCE
	for kind: Catalog.DecorKind in Catalog.p1().decorations:
		var node: MeshInstance3D = instance(kind.id)
		var bounds: AABB = node.mesh.get_aabb()
		# Máy ảnh nhìn chếch 24 độ nên bề sâu của món cũng chiếm chiều cao của ô.
		var fit: float = 1.85 / maxf(bounds.size.y * 0.92 + bounds.size.z * 0.45, bounds.size.x * 1.2)
		var at: int = _index(kind.id)
		node.basis = (Basis(Vector3.RIGHT, deg_to_rad(24)) * Basis(Vector3.UP, deg_to_rad(-30))).scaled(Vector3.ONE * fit)
		node.position = Vector3(at % DecorRules.PER_SET * 2, -(at / DecorRules.PER_SET) * 2, 0) - node.basis * bounds.get_center()
		view.add_child(node)
	var sun: DirectionalLight3D = DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-45, 25, 0)
	sun.light_energy = 0.7
	view.add_child(sun)
	var camera: Camera3D = Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = DecorRules.SETS.size() * 2
	camera.position = Vector3(DecorRules.PER_SET - 1, 1 - DecorRules.SETS.size(), 10)
	camera.environment = Environment.new()
	camera.environment.background_mode = Environment.BG_COLOR
	camera.environment.background_color = Color.TRANSPARENT
	camera.environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	camera.environment.ambient_light_color = Color.WHITE
	camera.environment.ambient_light_energy = 0.55
	view.add_child(camera)
	var tree: SceneTree = Engine.get_main_loop()
	tree.root.add_child.call_deferred(view)
	await view.ready
	await RenderingServer.frame_post_draw
	await RenderingServer.frame_post_draw
	var shot: Image = view.get_texture().get_image()
	view.queue_free()
	if shot != null and not shot.is_empty():
		shot.convert(Image.FORMAT_RGBA8)
		_sheet.update(shot)


static func _index(type_id: String) -> int:
	return type_id.trim_prefix("DEC_").to_int() - 1


## Gộp mọi khối bên dưới [param parts] thành một lưới có màu đỉnh, vẽ bằng [method paint].
## Có [param bones] thì con thứ i của parts bám theo xương bones[i].
static func merge(parts: Node3D, bones: PackedInt32Array = []) -> ArrayMesh:
	var arrays: Array = []
	arrays.resize(Mesh.ARRAY_MAX)
	var spots: PackedVector3Array = []
	var normals: PackedVector3Array = []
	var colors: PackedColorArray = []
	var indices: PackedInt32Array = []
	var held: PackedInt32Array = []
	var weights: PackedFloat32Array = []
	for part: MeshInstance3D in parts.find_children("*", "MeshInstance3D", true, false):
		var place: Transform3D = part.transform
		var top: Node3D = part
		while top.get_parent() != parts:
			top = top.get_parent()
			place = top.transform * place
		var shape: Array = part.mesh.surface_get_arrays(0)
		var first: int = spots.size()
		var turn: Basis = place.basis.inverse().transposed()
		var color: Color = (part.material_override as StandardMaterial3D).albedo_color
		for spot: Vector3 in shape[Mesh.ARRAY_VERTEX] as PackedVector3Array:
			spots.append(place * spot)
			colors.append(color)
			if not bones.is_empty():
				held.append_array([bones[top.get_index()], 0, 0, 0])
				weights.append_array([1.0, 0.0, 0.0, 0.0])
		for normal: Vector3 in shape[Mesh.ARRAY_NORMAL] as PackedVector3Array:
			normals.append((turn * normal).normalized())
		for index: int in shape[Mesh.ARRAY_INDEX] as PackedInt32Array:
			indices.append(first + index)
	arrays[Mesh.ARRAY_VERTEX] = spots
	arrays[Mesh.ARRAY_NORMAL] = normals
	arrays[Mesh.ARRAY_COLOR] = colors
	arrays[Mesh.ARRAY_INDEX] = indices
	if not bones.is_empty():
		arrays[Mesh.ARRAY_BONES] = held
		arrays[Mesh.ARRAY_WEIGHTS] = weights
	# Kèm các mức ít mặt hơn để Godot tự chọn khi nhìn từ xa.
	var levels: ImporterMesh = ImporterMesh.new()
	levels.add_surface(Mesh.PRIMITIVE_TRIANGLES, arrays)
	levels.generate_lods(25, 60, [])
	return levels.get_mesh()


## Một lưới thay cho cả nhóm khối dựng bằng [MeshKit]; nhóm gốc được giải phóng.
static func fused(parts: Node3D) -> MeshInstance3D:
	var node: MeshInstance3D = MeshInstance3D.new()
	node.mesh = merge(parts)
	node.material_override = paint()
	node.transform = parts.transform
	parts.free()
	return node
