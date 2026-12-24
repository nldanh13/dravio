class_name IslandTerrain
extends Node3D
## Mặt đảo, bờ cát, biển và cây quanh vùng đã mở. Dựng một lần lúc vào đảo.

const HALF: float = 19.0
const SHORE: float = 4.0
const DEPTH: float = 1.4
const WATER_DEPTH: float = DEPTH * 0.62
const BEACH_START_Y: float = -0.05
const SEGMENTS: int = 96
const CENTER: Vector2 = Vector2(32, 32)
const GRID_CALM: float = 0.0
const GRID_PLACING: float = 0.55

var _ground: ShaderMaterial
var _sea: ShaderMaterial
## Đảo đang rộng gấp mấy lần lúc đầu.
var _factor: float = 1.0


func _ready() -> void:
	_ground = ShaderMaterial.new()
	_ground.shader = preload("res://shaders/ground.gdshader")
	var low: float = (Catalog.ISLAND_SIZE - Catalog.UNLOCKED_GRID) / 2.0
	_ground.set_shader_parameter("unlocked", Vector4(low, low, Catalog.UNLOCKED_GRID, Catalog.UNLOCKED_GRID))
	set_placing(false)
	var land: MeshInstance3D = MeshInstance3D.new()
	land.mesh = _land_mesh()
	land.material_override = _ground
	add_child(land)

	_sea = ShaderMaterial.new()
	_sea.shader = preload("res://shaders/sea.gdshader")
	_sea.set_shader_parameter("shore_radius", waterline_radius())
	var plane: PlaneMesh = PlaneMesh.new()
	plane.size = Vector2(400, 400)
	var water: MeshInstance3D = MeshInstance3D.new()
	water.mesh = plane
	water.material_override = _sea
	water.position = Vector3(CENTER.x, -WATER_DEPTH, -CENTER.y)
	water.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(water)
	_scatter()
	Settings.changed.connect(_apply_motion)
	_apply_motion()


func set_placing(on: bool) -> void:
	_ground.set_shader_parameter("grid_strength", GRID_PLACING if on else GRID_CALM)


## Đảo rộng ra quanh tâm: kéo giãn mặt đất và bãi biển, dời cây đá ra mép mới mà không phóng to chúng.
func grow(grid: int) -> void:
	var factor: float = float(grid) / Catalog.UNLOCKED_GRID
	var change: float = factor / _factor
	if is_equal_approx(change, 1.0):
		return
	_factor = factor
	var low: float = (Catalog.ISLAND_SIZE - grid) / 2.0
	_ground.set_shader_parameter("unlocked", Vector4(low, low, grid, grid))
	_sea.set_shader_parameter("shore_radius", float(_sea.get_shader_parameter("shore_radius")) * change)
	var spread: Transform3D = Transform3D(Basis.from_scale(Vector3(change, 1, change)), Vector3(CENTER.x, 0, -CENTER.y) * (1.0 - change))
	for child: Node in get_children():
		if child is MultiMeshInstance3D:
			var many: MultiMesh = (child as MultiMeshInstance3D).multimesh
			for i: int in many.instance_count:
				var place: Transform3D = many.get_instance_transform(i)
				# Phần nhô lệch của tán so với gốc cây cũng giãn theo, vài phân thôi nên không thấy.
				place.origin = spread * place.origin
				many.set_instance_transform(i, place)
		elif child is MeshInstance3D and (child as MeshInstance3D).mesh is ArrayMesh:
			# Shader đất đọc tọa độ đỉnh làm tọa độ ô, nên đổi đỉnh chứ không đổi tỉ lệ của node.
			var land: MeshInstance3D = child
			var tool: SurfaceTool = SurfaceTool.new()
			tool.append_from(land.mesh, 0, spread)
			land.mesh = tool.commit()


func _apply_motion() -> void:
	_sea.set_shader_parameter("motion", 0.0 if Settings.reduced_motion else 1.0)


## Bờ nước đúng giao điểm của mặt phẳng biển và dốc cát; dùng cùng hình superellipse.
static func waterline_radius() -> float:
	return HALF + SHORE * ((WATER_DEPTH + BEACH_START_Y) / (DEPTH + BEACH_START_Y))


static func _reach(angle: float) -> float:
	return 1.0 / pow(pow(absf(cos(angle)), 3.0) + pow(absf(sin(angle)), 3.0), 1.0 / 3.0)


## Quạt tròn phẳng tới mép cỏ, rồi dốc cát xuống dưới mặt nước. UV.x là độ gần bờ.
static func _land_mesh() -> ArrayMesh:
	var tool: SurfaceTool = SurfaceTool.new()
	tool.begin(Mesh.PRIMITIVE_TRIANGLES)
	var rings: Array[Vector3] = [Vector3(0, 0, 0), Vector3(HALF - 2.0, 0, 0), Vector3(HALF, BEACH_START_Y, 0.4), Vector3(HALF + SHORE, -DEPTH, 1.0)]
	for ring: int in rings.size() - 1:
		for i: int in SEGMENTS:
			var a: float = TAU * i / SEGMENTS
			var b: float = TAU * (i + 1) / SEGMENTS
			var inner: Vector3 = rings[ring]
			var outer: Vector3 = rings[ring + 1]
			for corner: Array[Variant] in [[inner, a], [outer, a], [outer, b], [inner, a], [outer, b], [inner, b]] as Array[Array]:
				var point: Vector3 = corner[0]
				var angle: float = corner[1]
				var radius: float = point.x * _reach(angle)
				tool.set_uv(Vector2(point.z, 0))
				tool.add_vertex(Vector3(CENTER.x + cos(angle) * radius, point.y, -CENTER.y + sin(angle) * radius))
	tool.generate_normals()
	return tool.commit()


## Cây và đá chỉ nằm ngoài vùng xây, vị trí cố định theo hạt giống.
func _scatter() -> void:
	var random: RandomNumberGenerator = RandomNumberGenerator.new()
	random.seed = 20261223
	var spots: Array[Vector3] = []
	for i: int in 70:
		var angle: float = random.randf() * TAU
		var radius: float = random.randf_range(HALF - 2.0, HALF + 0.2) * _reach(angle)
		var spot: Vector3 = Vector3(CENTER.x + cos(angle) * radius, 0, -CENTER.y + sin(angle) * radius)
		if maxf(absf(spot.x - CENTER.x), absf(spot.z + CENTER.y)) > Catalog.UNLOCKED_GRID / 2.0 + 0.7:
			spots.append(spot)
	var trunk: CylinderMesh = CylinderMesh.new()
	trunk.bottom_radius = 0.16
	trunk.top_radius = 0.11
	trunk.height = 0.9
	trunk.radial_segments = 8
	var leaf: SphereMesh = SphereMesh.new()
	leaf.radial_segments = 12
	leaf.rings = 6
	var rock: SphereMesh = SphereMesh.new()
	rock.radial_segments = 7
	rock.rings = 3
	var trees: Array[Transform3D] = []
	var crowns: Array[Transform3D] = []
	var rocks: Array[Transform3D] = []
	for i: int in spots.size():
		var size: float = random.randf_range(0.8, 1.35)
		if i % 5 == 0:
			rocks.append(Transform3D(Basis.from_euler(Vector3(0, random.randf() * TAU, 0)).scaled(Vector3(0.9, 0.6, 0.8) * size), spots[i]))
			continue
		trees.append(Transform3D(Basis.IDENTITY.scaled(Vector3.ONE * size), spots[i] + Vector3(0, 0.42 * size, 0)))
		crowns.append(Transform3D(Basis.IDENTITY.scaled(crown_scale(i, false) * size), spots[i] + Vector3(0, 1.35 * size, 0)))
		crowns.append(Transform3D(Basis.IDENTITY.scaled(crown_scale(i, true) * size), spots[i] + Vector3(0.25, 2.0, 0.1) * size))
	_batch(trunk, Color("956b48"), trees)
	_batch(leaf, Color("779b4c"), crowns, true)
	_batch(rock, Color("b0a28c"), rocks)


## Biến sắc cố định theo index; không gọi RNG thêm nên vị trí/hình cây giữ nguyên.
static func scatter_color(base: Color, index: int) -> Color:
	match index % 4:
		1:
			return base.lightened(0.13)
		2:
			return base.darkened(0.10)
		3:
			return base.lerp(Color("c4a76e"), 0.18)
	return base


## Ba silhouette tán, cùng mesh và hai instance/cây; chiều ngang không vượt kích thước cũ.
static func crown_scale(index: int, upper: bool) -> Vector3:
	match index % 3:
		1:
			return Vector3(0.78, 1.15, 0.82) if upper else Vector3(1.18, 1.55, 1.22)
		2:
			return Vector3(0.95, 0.78, 0.90) if upper else Vector3(1.50, 1.15, 1.35)
	return Vector3(1.0, 0.95, 1.0) if upper else Vector3(1.5, 1.35, 1.5)


## Hai tán của một cây cùng tông; tán trên nhận sắc sáng hơn một chút.
static func crown_color(base: Color, index: int) -> Color:
	var tint: Color = scatter_color(base, index / 2)
	return tint.lightened(0.06) if index % 2 == 1 else tint


func _batch(mesh: Mesh, color: Color, places: Array[Transform3D], paired_crowns: bool = false) -> void:
	var many: MultiMesh = MultiMesh.new()
	many.transform_format = MultiMesh.TRANSFORM_3D
	many.use_colors = true
	many.mesh = mesh
	many.instance_count = places.size()
	for i: int in places.size():
		many.set_instance_transform(i, places[i])
		many.set_instance_color(i, crown_color(color, i) if paired_crowns else scatter_color(color, i))
	var node: MultiMeshInstance3D = MultiMeshInstance3D.new()
	node.multimesh = many
	var material: StandardMaterial3D = StandardMaterial3D.new()
	material.vertex_color_use_as_albedo = true
	material.roughness = 1.0
	material.specular_mode = BaseMaterial3D.SPECULAR_DISABLED
	node.material_override = material
	add_child(node)
