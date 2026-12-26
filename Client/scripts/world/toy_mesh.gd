class_name ToyMesh
extends RefCounted
## Gộp nhiều vật nhỏ tô màu theo đỉnh vào một lưới, để cả khung cảnh chỉ tốn một lượt vẽ.

static var _paint: StandardMaterial3D

var _points: PackedVector3Array = []
var _normals: PackedVector3Array = []
var _colors: PackedColorArray = []


static func paint() -> StandardMaterial3D:
	if _paint == null:
		_paint = StandardMaterial3D.new()
		_paint.vertex_color_use_as_albedo = true
		_paint.vertex_color_is_srgb = true
		_paint.roughness = 1.0
		_paint.specular_mode = BaseMaterial3D.SPECULAR_DISABLED
		_paint.cull_mode = BaseMaterial3D.CULL_DISABLED
	return _paint


func build() -> MeshInstance3D:
	var arrays: Array = []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = _points
	arrays[Mesh.ARRAY_NORMAL] = _normals
	arrays[Mesh.ARRAY_COLOR] = _colors
	var mesh: ArrayMesh = ArrayMesh.new()
	mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
	mesh.surface_set_material(0, paint())
	var node: MeshInstance3D = MeshInstance3D.new()
	node.mesh = mesh
	return node


## Ba đỉnh kèm pháp tuyến; tự xếp chiều để mặt trước quay theo pháp tuyến.
func triangle(points: PackedVector3Array, normals: PackedVector3Array, color: Color) -> void:
	var flip: bool = (points[1] - points[0]).cross(points[2] - points[0]).dot(normals[0] + normals[1] + normals[2]) > 0.0
	for i: int in [0, 2, 1] if flip else [0, 1, 2]:
		_points.append(points[i])
		_normals.append(normals[i])
		_colors.append(color)


func quad(a: Vector3, b: Vector3, c: Vector3, d: Vector3, normals: PackedVector3Array, color: Color) -> void:
	triangle([a, b, c], [normals[0], normals[1], normals[2]], color)
	triangle([a, c, d], [normals[0], normals[2], normals[3]], color)


## Khối tròn méo được: [param rough] > 0 thì thành tảng đá có cạnh.
func ball(at: Vector3, size: Vector3, color: Color, sides: int = 10, rough: float = 0.0, random: RandomNumberGenerator = null) -> void:
	var rings: int = maxi(4, sides / 2)
	var dots: Array[PackedVector3Array] = []
	for ring: int in rings + 1:
		var line: PackedVector3Array = []
		for side: int in sides:
			var way: Vector3 = Vector3.UP.rotated(Vector3.RIGHT, PI * ring / rings).rotated(Vector3.UP, TAU * side / sides)
			line.append(way * (1.0 + random.randf_range(-rough, rough) if rough > 0.0 and ring > 0 and ring < rings else 1.0))
		dots.append(line)
	for ring: int in rings:
		for side: int in sides:
			var next: int = (side + 1) % sides
			var ways: PackedVector3Array = [dots[ring][side], dots[ring][next], dots[ring + 1][next], dots[ring + 1][side]]
			var normals: PackedVector3Array = []
			var middle: Vector3 = ((ways[0] + ways[1] + ways[2] + ways[3]) / size).normalized()
			for way: Vector3 in ways:
				normals.append(middle if rough > 0.0 else (way / size).normalized())
			quad(at + ways[0] * size / 2, at + ways[1] * size / 2, at + ways[2] * size / 2, at + ways[3] * size / 2, normals, color)


## Đoạn ống thuôn nối hai điểm, có nắp ở đầu trên.
func limb(from: Vector3, to: Vector3, wide: float, narrow: float, color: Color, sides: int = 7) -> void:
	var axis: Vector3 = (to - from).normalized()
	var across: Vector3 = axis.cross(Vector3.RIGHT if absf(axis.x) < 0.9 else Vector3.UP).normalized()
	for side: int in sides:
		var a: Vector3 = across.rotated(axis, TAU * side / sides)
		var b: Vector3 = across.rotated(axis, TAU * (side + 1) / sides)
		quad(from + a * wide, from + b * wide, to + b * narrow, to + a * narrow, [a, b, b, a], color)
		triangle([to, to + a * narrow, to + b * narrow], [axis, axis, axis], color.lightened(0.1))


## Miếng phẳng nằm trên đất, viền theo [param edge] (x là ngang, y là sâu).
func patch(at: Vector3, edge: PackedVector2Array, color: Color) -> void:
	for i: int in edge.size():
		var a: Vector2 = edge[i]
		var b: Vector2 = edge[(i + 1) % edge.size()]
		triangle([at, at + Vector3(a.x, 0, a.y), at + Vector3(b.x, 0, b.y)], [Vector3.UP, Vector3.UP, Vector3.UP], color)
