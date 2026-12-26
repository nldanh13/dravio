class_name DecorModel
extends RefCounted
## Hình của 30 món trang trí: sáu loại, năm bộ, mỗi món một lưới để cả đảo vẽ ít lượt.
## Món nào có model của họa sĩ trong assets/models/props thì dùng model đó; bộ Sương chưa có nên dựng từ khối.

enum Shape { FLOWER, TREE, LANTERN, STATUE, FLAG, STONE }

const BARK: Color = Color("8a6240")
const GLOW: Color = Color("ffe3a1")
const ICON: int = 192

const MAIN: Color = Color("9d8fc4")
const ACCENT: Color = Color("e7a3bf")
const ROCK: Color = Color("a7a6c0")

static var _meshes: Dictionary[String, ArrayMesh] = {}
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
	if not _meshes.has(type_id):
		var path: String = "%s%s.res" % [BuildingView.PROPS, type_id]
		if ResourceLoader.exists(path):
			_meshes[type_id] = load(path)
		else:
			var parts: Node3D = Node3D.new()
			_build(parts, _index(type_id) % DecorRules.PER_SET as Shape)
			_meshes[type_id] = merge(parts)
			parts.free()
	return _meshes[type_id]


## Model của họa sĩ mang ảnh màu riêng; lưới dựng từ khối thì cần màu đỉnh của [method paint].
static func cover(shape: Mesh) -> Material:
	return paint() if shape.surface_get_material(0) == null else null


static func is_lantern(type_id: String) -> bool:
	return _index(type_id) % DecorRules.PER_SET == Shape.LANTERN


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


static func _build(to: Node3D, shape: Shape) -> void:
	match shape:
		Shape.FLOWER:
			_flower(to)
		Shape.TREE:
			_tree(to)
		Shape.LANTERN:
			_lantern(to)
		Shape.STATUE:
			_statue(to)
		Shape.FLAG:
			_flag(to)
		Shape.STONE:
			_stone(to)


## Một luống đất nhỏ với bốn bông.
static func _flower(to: Node3D) -> void:
	const COUNT: int = 4
	const PETALS: int = 5
	_round(to, Color("7a5a3c"), Vector3(0.8, 0.14, 0.8), Vector3(0, 0.03, 0))
	for i: int in COUNT:
		var angle: float = TAU * i / COUNT + 0.4
		var foot: Vector3 = Vector3(cos(angle) * 0.24, 0, sin(angle) * 0.24)
		var tall: float = 0.36 + 0.12 * ((i + 1) % 3)
		MeshKit.cylinder(to, Color("6b9148"), 0.025, 0.02, tall, foot)
		_round(to, MAIN.lerp(Color("6b9148"), 0.5), Vector3(0.24, 0.05, 0.12), foot + Vector3(0.08, 0.13, 0), Vector3(0, i * 70, 18))
		var head: Vector3 = foot + Vector3(0, tall, 0.02)
		for petal: int in PETALS:
			var way: float = TAU * petal / PETALS
			var out: Vector3 = Vector3(cos(way) * 0.09, sin(way) * 0.09, 0).rotated(Vector3.RIGHT, -0.9)
			_round(to, ACCENT if i % 2 == 0 else ACCENT.lightened(0.35), Vector3(0.13, 0.1, 0.13), head + out)
		_round(to, GLOW.darkened(0.12), Vector3.ONE * 0.1, head + Vector3(0, 0.05, 0.03))


## Cây hoa nhạt màu, cánh rơi quanh gốc.
static func _tree(to: Node3D) -> void:
	MeshKit.cylinder(to, Color("7d6a78"), 0.12, 0.07, 0.8, Vector3.ZERO, Vector3(0, 0, 5))
	for spot: Vector3 in [Vector3(-0.24, 0.98, 0), Vector3(0.18, 1.05, 0.08), Vector3(-0.02, 1.24, -0.05)]:
		_round(to, ACCENT.lightened(0.15), Vector3(0.54, 0.4, 0.5), spot)
	_round(to, MAIN, Vector3(0.36, 0.26, 0.36), Vector3(0.0, 0.92, 0.22))
	for spot: Vector3 in [Vector3(0.32, 0.02, 0.2), Vector3(-0.28, 0.02, 0.28), Vector3(0.1, 0.02, 0.38)]:
		_round(to, ACCENT, Vector3(0.1, 0.03, 0.08), spot)


## Đèn đá thấp có mái.
static func _lantern(to: Node3D) -> void:
	MeshKit.box(to, ROCK.darkened(0.08), Vector3(0.5, 0.1, 0.5), Vector3.ZERO)
	MeshKit.cylinder(to, ROCK, 0.13, 0.1, 0.4, Vector3(0, 0.1, 0))
	MeshKit.box(to, ROCK, Vector3(0.42, 0.07, 0.42), Vector3(0, 0.5, 0))
	MeshKit.box(to, GLOW, Vector3(0.26, 0.24, 0.26), Vector3(0, 0.57, 0))
	for side: Vector3 in [Vector3(-0.15, 0.57, -0.15), Vector3(0.15, 0.57, -0.15), Vector3(-0.15, 0.57, 0.15), Vector3(0.15, 0.57, 0.15)]:
		MeshKit.box(to, ROCK, Vector3(0.06, 0.24, 0.06), side)
	_cone(to, ACCENT, 0.4, 0.24, Vector3(0, 0.81, 0), 8)


## Hai nhân hai ô: quả cầu sương trên giá ba chân.
static func _statue(to: Node3D) -> void:
	MeshKit.cylinder(to, ROCK.darkened(0.12), 0.9, 0.86, 0.16, Vector3.ZERO)
	MeshKit.cylinder(to, ROCK, 0.66, 0.6, 0.3, Vector3(0, 0.16, 0))
	MeshKit.cylinder(to, ACCENT.lerp(ROCK, 0.45), 0.63, 0.63, 0.06, Vector3(0, 0.44, 0))
	for i: int in 3:
		var way: float = TAU * i / 3 + 0.5
		MeshKit.cylinder(to, ROCK.darkened(0.15), 0.07, 0.05, 0.62, Vector3(cos(way) * 0.3, 0.48, sin(way) * 0.3))
	_round(to, ACCENT.lightened(0.4), Vector3.ONE * 0.86, Vector3(0, 1.36, 0))
	_ring(to, MAIN, 0.5, 0.6, Vector3(0, 1.36, 0), Vector3(18, 0, 14))


## Lá cờ gồm các dải so le như đang bay.
static func _flag(to: Node3D) -> void:
	MeshKit.cylinder(to, Color("9b9487"), 0.18, 0.14, 0.1, Vector3.ZERO)
	MeshKit.cylinder(to, BARK, 0.04, 0.03, 1.5, Vector3(0, 0.05, 0))
	_round(to, GLOW.darkened(0.1), Vector3.ONE * 0.12, Vector3(0, 1.58, 0))
	for i: int in 5:
		var tall: float = 0.5 - 0.11 * maxi(0, i - 2)
		var wave: float = sin(i * 1.3) * 0.05
		MeshKit.box(to, MAIN if i % 2 == 0 else MAIN.lightened(0.08), Vector3(0.13, tall, 0.035), Vector3(0.09 + 0.12 * i, 1.0 + (0.5 - tall) / 2.0, wave))
		if i == 1 or i == 2:
			_round(to, ACCENT, Vector3(0.17, 0.2, 0.07), Vector3(0.15 + 0.12 * (i - 1), 1.25, wave + 0.01))


## Cụm tinh thể mờ.
static func _stone(to: Node3D) -> void:
	for crystal: Array in [[Vector3(0, 0, 0), 0.9, 0.0], [Vector3(-0.2, 0, 0.08), 0.6, 16.0], [Vector3(0.2, 0, 0.1), 0.52, -18.0]] as Array[Array]:
		var foot: Vector3 = crystal[0]
		var tall: float = crystal[1]
		var tilt: float = crystal[2]
		MeshKit.cylinder(to, ACCENT.lerp(MAIN, 0.5).lightened(0.2), 0.12, 0.14, tall * 0.7, foot, Vector3(0, 0, tilt))
		var top: Vector3 = foot + Vector3(0, tall * 0.35, 0) + Vector3(0, tall * 0.35, 0).rotated(Vector3.BACK, deg_to_rad(tilt))
		_cone(to, ACCENT.lightened(0.35), 0.14, tall * 0.3, top, 16, Vector3(0, 0, tilt))
	_round(to, ROCK, Vector3(0.75, 0.2, 0.6), Vector3(0, 0.04, 0.02))


## Cầu ít mặt hơn MeshKit.ball vì một đảo có thể có hàng trăm món.
static func _round(to: Node3D, color: Color, size: Vector3, at: Vector3, turn: Vector3 = Vector3.ZERO) -> void:
	# Chấm nhỏ như quả, nhụy hoa chỉ vài px trên màn hình.
	var small: bool = maxf(size.x, maxf(size.y, size.z)) < 0.2
	_sphere(to, color, size, at, turn, 6 if small else 10, 3 if small else 5)


static func _sphere(to: Node3D, color: Color, size: Vector3, at: Vector3, turn: Vector3, sides: int, rings: int) -> void:
	var shape: SphereMesh = SphereMesh.new()
	shape.radial_segments = sides
	shape.rings = rings
	MeshKit.add(to, shape, color, at, turn).scale = size


static func _cone(to: Node3D, color: Color, radius: float, tall: float, foot: Vector3, sides: int = 12, turn: Vector3 = Vector3.ZERO) -> void:
	var shape: CylinderMesh = CylinderMesh.new()
	shape.bottom_radius = radius
	shape.top_radius = 0.0
	shape.height = tall
	shape.radial_segments = sides
	shape.rings = 1
	MeshKit.add(to, shape, color, foot + Vector3(0, tall / 2, 0).rotated(Vector3.BACK, deg_to_rad(turn.z)), turn)


static func _ring(to: Node3D, color: Color, inner: float, outer: float, at: Vector3, turn: Vector3) -> void:
	var shape: TorusMesh = TorusMesh.new()
	shape.inner_radius = inner
	shape.outer_radius = outer
	shape.rings = 24
	shape.ring_segments = 6
	MeshKit.add(to, shape, color, at, turn)
