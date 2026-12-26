class_name IceBlock
extends MeshInstance3D
## Khối băng bọc quanh rồng bị rồng băng phà trúng: thân đẽo vát, chân mọc mấy mũi băng.

const SIDES: int = 8
## Nửa bề ngang và độ cao của từng vành, theo cỡ khối.
const RINGS: Array[Vector2] = [Vector2(0.94, 0.0), Vector2(1.0, 0.5), Vector2(0.86, 0.86), Vector2(0.55, 1.0)]
const SHARDS: int = 7


## [param half] là nửa bề ngang và nửa bề dài, [param tall] là chiều cao.
func _init(half: Vector2, tall: float) -> void:
	var random: RandomNumberGenerator = RandomNumberGenerator.new()
	random.seed = 7
	var tool: SurfaceTool = SurfaceTool.new()
	tool.begin(Mesh.PRIMITIVE_TRIANGLES)
	# Không gộp pháp tuyến để từng mặt băng bắt sáng riêng.
	tool.set_smooth_group(-1)
	var points: Array[PackedVector3Array] = []
	for ring: Vector2 in RINGS:
		var row: PackedVector3Array = []
		for i: int in SIDES:
			var turn: float = TAU * (i + 0.5) / SIDES + random.randf_range(-0.09, 0.09)
			var wide: float = ring.x * random.randf_range(0.93, 1.05)
			row.append(Vector3(cos(turn) * half.x * wide, ring.y * tall * (1.0 if ring.y == 0.0 else random.randf_range(0.95, 1.03)), sin(turn) * half.y * wide))
		points.append(row)
	for r: int in RINGS.size() - 1:
		for i: int in SIDES:
			var j: int = (i + 1) % SIDES
			_face(tool, points[r][i], points[r + 1][i], points[r + 1][j])
			_face(tool, points[r][i], points[r + 1][j], points[r][j])
	var top: Vector3 = Vector3.UP * tall * 1.02
	for i: int in SIDES:
		_face(tool, points[-1][i], top, points[-1][(i + 1) % SIDES])
	for i: int in SHARDS:
		var turn: float = TAU * (i + random.randf_range(-0.25, 0.25)) / SHARDS
		var out: Vector3 = Vector3(cos(turn), 0, sin(turn))
		var foot: Vector3 = Vector3(out.x * half.x, 0, out.z * half.y)
		_shard(tool, foot, foot + out * tall * 0.2 + Vector3.UP * tall * random.randf_range(0.22, 0.42), tall * 0.1)
	tool.generate_normals()
	var paint: StandardMaterial3D = StandardMaterial3D.new()
	paint.albedo_color = Color(0.7, 0.9, 1.0, 0.46)
	paint.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	paint.roughness = 0.15
	paint.rim_enabled = true
	paint.rim = 0.9
	paint.rim_tint = 0.2
	tool.set_material(paint)
	mesh = tool.commit()


static func _shard(tool: SurfaceTool, foot: Vector3, tip: Vector3, wide: float) -> void:
	for i: int in 4:
		var a: float = TAU * i / 4.0
		var b: float = TAU * (i + 1) / 4.0
		_face(tool, foot + Vector3(cos(a), 0, sin(a)) * wide, tip, foot + Vector3(cos(b), 0, sin(b)) * wide)


static func _face(tool: SurfaceTool, a: Vector3, b: Vector3, c: Vector3) -> void:
	for point: Vector3 in [a, c, b]:
		tool.add_vertex(point)
