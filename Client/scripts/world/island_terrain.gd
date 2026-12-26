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
var _shore: ShoreLife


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


func sea() -> ShaderMaterial:
	return _sea


func set_placing(on: bool) -> void:
	_ground.set_shader_parameter("grid_strength", GRID_PLACING if on else GRID_CALM)


## Đảo rộng ra quanh tâm: kéo giãn mặt đất và bãi biển, dời cây đá ra mép mới mà không phóng to chúng.
func grow(grid: int) -> void:
	var factor: float = float(grid) / Catalog.UNLOCKED_GRID
	var change: float = factor / _factor
	if is_equal_approx(change, 1.0):
		return
	_factor = factor
	_shore.grow(factor)
	var low: float = (Catalog.ISLAND_SIZE - grid) / 2.0
	_ground.set_shader_parameter("unlocked", Vector4(low, low, grid, grid))
	_sea.set_shader_parameter("shore_radius", waterline_radius() * factor)
	var spread: Transform3D = Transform3D(Basis.from_scale(Vector3(change, 1, change)), Vector3(CENTER.x, 0, -CENTER.y) * (1.0 - change))
	for child: Node in get_children():
		if child is MultiMeshInstance3D:
			var many: MultiMesh = (child as MultiMeshInstance3D).multimesh
			for i: int in many.instance_count:
				var place: Transform3D = many.get_instance_transform(i)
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


## Khoảng cách tới tâm đảo đo theo hình bờ biển, tính bằng mét của đảo lúc chưa mở rộng.
func ring(point: Vector3) -> float:
	var x := absf(point.x - CENTER.x)
	var z := absf(point.z + CENTER.y)
	return pow(pow(x, 3.0) + pow(z, 3.0), 1.0 / 3.0) / _factor


## Điểm ở hướng [param angle], cách tâm [param radius] mét theo cùng thước đo với [method ring].
func at_ring(angle: float, radius: float) -> Vector3:
	var far := radius * _factor * reach(angle)
	return Vector3(CENTER.x + cos(angle) * far, 0, -CENTER.y + sin(angle) * far)


## Độ cao của cỏ, bãi cát hoặc đáy biển ở đây. Ngoài rìa lưới cát thì đáy cứ dốc tiếp, mặt biển che nên không cần vẽ.
func height_at(point: Vector3) -> float:
	var away := ring(point)
	if away <= HALF:
		return BEACH_START_Y * clampf((away - HALF + 2.0) / 2.0, 0.0, 1.0)
	return lerpf(BEACH_START_Y, -DEPTH, (away - HALF) / SHORE)


## Cây, đá, bến và thuyền quanh bờ: x, z và bán kính cần tránh.
func shore_things() -> PackedVector3Array:
	var out: PackedVector3Array = []
	for child: Node in get_children():
		if child is MultiMeshInstance3D:
			var many: MultiMesh = (child as MultiMeshInstance3D).multimesh
			for i: int in many.instance_count:
				var place := many.get_instance_transform(i).origin
				out.append(Vector3(place.x, place.z, 0.8))
	return out + _shore.things()


## Mép đảo xa gấp mấy lần bán kính theo hướng này (hình vuông bo tròn).
static func reach(angle: float) -> float:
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
				var radius: float = point.x * reach(angle)
				tool.set_uv(Vector2(point.z, 0))
				tool.add_vertex(Vector3(CENTER.x + cos(angle) * radius, point.y, -CENTER.y + sin(angle) * radius))
	tool.generate_normals()
	return tool.commit()


## Cây và đá chỉ nằm ngoài vùng xây, vị trí cố định theo hạt giống.
func _scatter() -> void:
	var random: RandomNumberGenerator = RandomNumberGenerator.new()
	random.seed = 20261223
	var spots: Array[Vector3] = []
	for i: int in 52:
		var angle: float = random.randf() * TAU
		var radius: float = random.randf_range(HALF - 2.0, HALF + 0.2) * reach(angle)
		var spot: Vector3 = Vector3(CENTER.x + cos(angle) * radius, 0, -CENTER.y + sin(angle) * radius)
		if maxf(absf(spot.x - CENTER.x), absf(spot.z + CENTER.y)) > Catalog.UNLOCKED_GRID / 2.0 + 0.7:
			spots.append(spot)
	for wood: MultiMeshInstance3D in ShoreLife.plant(spots, random):
		add_child(wood)
	_shore = ShoreLife.new()
	add_child(_shore)
