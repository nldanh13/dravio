extends RefCounted
## Gom các khối tròn cạnh thành một lưới duy nhất, màu nằm ở đỉnh. Chỉ dùng khi dựng model, không chạy trong game.
## Mặt trước của model nhìn về +Z, đáy ở y = 0.

const AO_RAYS: int = 28
const AO_DARK: Color = Color(0.56, 0.50, 0.56)

var points: PackedVector3Array = []
var normals: PackedVector3Array = []
var colors: PackedColorArray = []
var bones: PackedInt32Array = []
var weights: PackedFloat32Array = []
var indices: PackedInt32Array = []
## Phép đặt áp cho mọi khối thêm sau đó.
var at: Transform3D = Transform3D.IDENTITY
## Xương mà khối cứng thêm sau đó bám theo.
var bone: int = 0
## Độ sáng thấp nhất khi bị che, cho mảng tường lớn chỉ có vài đỉnh ở góc khuất.
var least_light: float = 0.0
## Vùng màu của khối thêm sau đó, để game đổi màu theo gen: 0 giữ nguyên, 0,25 mắt, từ 0,5 (bụng) tới 1 (da). Ghi vào kênh alpha.
var zone: float = 0.0
var zones: PackedFloat32Array = []
## Chỗ trên thân: dọc sống lưng 0..1 (đầu là số âm) và từ sống lưng 0 xuống bụng 1. Ghi vào UV để vẽ hoa văn.
var guides: PackedVector2Array = []
var _floors: PackedFloat32Array = []


func add_vertex(point: Vector3, normal: Vector3, color: Color) -> int:
	points.append(at * point)
	normals.append((at.basis.inverse().transposed() * normal).normalized())
	colors.append(color)
	_floors.append(least_light)
	zones.append(zone)
	guides.append(Vector2(-1, 0.5))
	bones.append_array([bone, 0, 0, 0])
	weights.append_array([1.0, 0.0, 0.0, 0.0])
	return points.size() - 1


## Tự xoay chiều tam giác theo pháp tuyến của đỉnh, Godot lấy chiều kim đồng hồ làm mặt trước.
func add_face(i: int, j: int, k: int) -> void:
	var facing: Vector3 = (points[j] - points[i]).cross(points[k] - points[i])
	if facing.length_squared() < 1e-14:
		return
	if facing.dot(normals[i] + normals[j] + normals[k]) > 0:
		indices.append_array([i, k, j])
	else:
		indices.append_array([i, j, k])


func triangles() -> int:
	return indices.size() / 3


## Hộp vát cạnh, [param base] là giữa đáy. [param top] thu nhỏ mặt trên.
func box(color: Color, size: Vector3, base: Vector3, turn: Vector3 = Vector3.ZERO, bevel: float = 0.03, top: Vector2 = Vector2.ONE) -> void:
	var before: Transform3D = at
	at = at * Transform3D(Basis.from_euler(turn * (PI / 180.0)), base)
	var half: Vector3 = Vector3(size.x / 2, size.y / 2, size.z / 2)
	var cut: float = minf(bevel, minf(half.x, minf(half.y, half.z)) * 0.9)
	var ids: Dictionary[Vector4i, int] = {}
	for axis: int in 3:
		for sign_a: int in [-1, 1]:
			for sign_b: int in [-1, 1]:
				for sign_c: int in [-1, 1]:
					var signs: Vector3i = Vector3i(sign_a, sign_b, sign_c)
					var corner: Vector3 = Vector3.ZERO
					var normal: Vector3 = Vector3.ZERO
					for k: int in 3:
						corner[k] = signs[k] * (half[k] if k == axis else half[k] - cut)
					normal[axis] = signs[axis]
					var up: float = (corner.y + half.y) / size.y
					corner.x *= lerpf(1.0, top.x, up)
					corner.z *= lerpf(1.0, top.y, up)
					ids[Vector4i(signs.x, signs.y, signs.z, axis)] = add_vertex(corner + Vector3(0, half.y, 0), normal, color)
	for axis: int in 3:
		var u: int = (axis + 1) % 3
		var v: int = (axis + 2) % 3
		for side: int in [-1, 1]:
			var ring: PackedInt32Array = []
			for pair: Vector2i in [Vector2i(-1, -1), Vector2i(1, -1), Vector2i(1, 1), Vector2i(-1, 1)]:
				ring.append(ids[_corner_key(axis, side, u, pair.x, v, pair.y, axis)])
			_quad(ring[0], ring[1], ring[2], ring[3])
			# Cạnh vát song song với trục axis.
			for other: int in [-1, 1]:
				_quad(ids[_corner_key(axis, -1, u, side, v, other, u)], ids[_corner_key(axis, 1, u, side, v, other, u)],
					ids[_corner_key(axis, 1, u, side, v, other, v)], ids[_corner_key(axis, -1, u, side, v, other, v)])
	for x: int in [-1, 1]:
		for y: int in [-1, 1]:
			for z: int in [-1, 1]:
				add_face(ids[Vector4i(x, y, z, 0)], ids[Vector4i(x, y, z, 1)], ids[Vector4i(x, y, z, 2)])
	at = before


static func _corner_key(a: int, sa: int, b: int, sb: int, c: int, sc: int, face: int) -> Vector4i:
	var key: Vector4i = Vector4i(0, 0, 0, face)
	key[a] = sa
	key[b] = sb
	key[c] = sc
	return key


func _quad(a: int, b: int, c: int, d: int) -> void:
	add_face(a, b, c)
	add_face(a, c, d)


## Ống theo đường gấp khúc, bán kính và màu đổi dần. Đầu ống bo tròn khi bán kính cuối lớn hơn 0.
func tube(path: PackedVector3Array, radii: PackedFloat32Array, color: Color, tip: Color = Color.TRANSPARENT, sides: int = 8, flat: float = 1.0) -> void:
	var end_color: Color = color if tip.a == 0.0 else tip
	var last: int = path.size() - 1
	var direction: Vector3 = (path[1] - path[0]).normalized()
	var side: Vector3 = direction.cross(Vector3.UP if absf(direction.y) < 0.9 else Vector3.BACK).normalized()
	var rings: Array[PackedInt32Array] = []
	for i: int in path.size():
		var along: Vector3 = (path[mini(i + 1, last)] - path[maxi(i - 1, 0)]).normalized()
		side = (side - along * side.dot(along)).normalized()
		var up: Vector3 = side.cross(along)
		var slope: float = (radii[mini(i + 1, last)] - radii[maxi(i - 1, 0)]) / maxf(path[mini(i + 1, last)].distance_to(path[maxi(i - 1, 0)]), 0.001)
		var ring: PackedInt32Array = []
		for s: int in sides:
			var angle: float = TAU * s / sides
			var out: Vector3 = side * cos(angle) + up * sin(angle) * flat
			var normal: Vector3 = (side * cos(angle) * flat + up * sin(angle)).normalized() - along * slope
			ring.append(add_vertex(path[i] + out * radii[i], normal, color.lerp(end_color, float(i) / last)))
		rings.append(ring)
		if i > 0:
			for s: int in sides:
				_quad(rings[i - 1][s], rings[i - 1][(s + 1) % sides], ring[(s + 1) % sides], ring[s])
	for end: int in [0, last]:
		if radii[end] < 0.004:
			continue
		var out: Vector3 = (path[end] - path[1 if end == 0 else last - 1]).normalized()
		var center: int = add_vertex(path[end] + out * radii[end] * 0.35, out, color if end == 0 else end_color)
		for s: int in sides:
			add_face(center, rings[end][s], rings[end][(s + 1) % sides])


## Trụ thẳng hai đầu phẳng, mặt đầu có màu riêng (khúc gỗ, thùng).
func log_piece(bark: Color, cut_color: Color, from: Vector3, to: Vector3, radius: float, sides: int = 10, end_radius: float = -1.0) -> void:
	var along: Vector3 = (to - from).normalized()
	var side: Vector3 = along.cross(Vector3.UP if absf(along.y) < 0.9 else Vector3.BACK).normalized()
	var up: Vector3 = side.cross(along)
	var far: float = radius if end_radius < 0 else end_radius
	var ends: Array[Vector3] = [from, to]
	var ring: Array[PackedInt32Array] = [[], []]
	for e: int in 2:
		var size: float = radius if e == 0 else far
		var out: Vector3 = -along if e == 0 else along
		var middle: int = add_vertex(ends[e], out, cut_color)
		var rim: PackedInt32Array = []
		for s: int in sides:
			var spoke: Vector3 = side * cos(TAU * s / sides) + up * sin(TAU * s / sides)
			ring[e].append(add_vertex(ends[e] + spoke * size, spoke, bark))
			rim.append(add_vertex(ends[e] + spoke * size, out, cut_color.darkened(0.12)))
		for s: int in sides:
			add_face(middle, rim[s], rim[(s + 1) % sides])
	for s: int in sides:
		_quad(ring[0][s], ring[0][(s + 1) % sides], ring[1][(s + 1) % sides], ring[1][s])


func ellipsoid(color: Color, center: Vector3, radius: Vector3, basis: Basis = Basis.IDENTITY, sides: int = 10, rings: int = 6, wobble: float = 0.0, seed_value: int = 0) -> void:
	var random: RandomNumberGenerator = RandomNumberGenerator.new()
	random.seed = seed_value
	var rows: Array[PackedInt32Array] = []
	for r: int in rings + 1:
		var polar: float = PI * r / rings
		var row: PackedInt32Array = []
		for s: int in (1 if r == 0 or r == rings else sides):
			var angle: float = TAU * (s + 0.5 * (r % 2)) / sides
			var unit: Vector3 = Vector3(sin(polar) * cos(angle), cos(polar), sin(polar) * sin(angle))
			var normal: Vector3 = (basis * (unit / radius)).normalized()
			row.append(add_vertex(center + basis * (unit * radius * (1.0 + random.randf_range(-wobble, wobble))), normal, color))
		rows.append(row)
	for r: int in rings:
		for s: int in sides:
			var a: int = rows[r][s % rows[r].size()]
			var b: int = rows[r][(s + 1) % rows[r].size()]
			var c: int = rows[r + 1][s % rows[r + 1].size()]
			var d: int = rows[r + 1][(s + 1) % rows[r + 1].size()]
			if r % 2 == 0:
				add_face(a, c, b)
				add_face(b, c, d)
			else:
				add_face(a, c, d)
				add_face(a, d, b)


## Nửa bầu dục lồi về phía trục Z của [param basis]: mắt, đốm, miệng.
func dome(color: Color, center: Vector3, radius: Vector3, basis: Basis, sides: int = 12, rings: int = 2) -> void:
	var before: PackedInt32Array = []
	for r: int in rings + 1:
		var polar: float = PI / 2 * r / rings
		var row: PackedInt32Array = []
		for s: int in (1 if r == 0 else sides):
			var angle: float = TAU * s / sides
			var unit: Vector3 = Vector3(sin(polar) * cos(angle), sin(polar) * sin(angle), cos(polar))
			row.append(add_vertex(center + basis * (unit * radius), basis * Vector3(unit.x * 0.7, unit.y * 0.7, maxf(unit.z, 0.35)), color))
		for s: int in (sides if r > 0 else 0):
			if r == 1:
				add_face(before[0], row[s], row[(s + 1) % sides])
			else:
				_quad(before[s], before[(s + 1) % sides], row[(s + 1) % sides], row[s])
		before = row


## Tảng đá nhiều mặt phẳng, cạnh rõ.
func rock(color: Color, center: Vector3, radius: Vector3, seed_value: int, turn: float = 0.0) -> void:
	var made: RefCounted = (get_script() as GDScript).new()
	made.ellipsoid(color, Vector3.ZERO, radius, Basis(Vector3.UP, turn), 7, 4, 0.13, seed_value)
	var shape: PackedVector3Array = made.points
	var faces: PackedInt32Array = made.indices
	var random: RandomNumberGenerator = RandomNumberGenerator.new()
	random.seed = seed_value + 7
	for i: int in range(0, faces.size(), 3):
		var tri: Array[Vector3] = [shape[faces[i]], shape[faces[i + 1]], shape[faces[i + 2]]]
		if center.y + maxf(tri[0].y, maxf(tri[1].y, tri[2].y)) < 0.0:
			continue
		var normal: Vector3 = (tri[2] - tri[0]).cross(tri[1] - tri[0]).normalized()
		var shade: Color = color.lightened(maxf(normal.y, 0) * 0.13).darkened(random.randf() * 0.07)
		var ids: PackedInt32Array = []
		for corner: Vector3 in tri:
			# Trộn pháp tuyến mặt với pháp tuyến cầu để cạnh mềm.
			ids.append(add_vertex(center + corner, (normal + (corner / radius).normalized() * 0.45), shade))
		add_face(ids[0], ids[1], ids[2])


## Tinh thể lục giác chóp nhọn, mỗi mặt một sắc độ.
func gem(color: Color, base: Vector3, direction: Vector3, radius: float, length: float, sides: int = 6) -> void:
	var along: Vector3 = direction.normalized()
	var side: Vector3 = along.cross(Vector3.BACK if absf(along.z) < 0.9 else Vector3.RIGHT).normalized()
	var up: Vector3 = side.cross(along)
	var tip: Vector3 = base + along * length
	for s: int in sides:
		var corners: Array[Vector3] = []
		for step: int in 2:
			var angle: float = TAU * (s + step) / sides
			var spoke: Vector3 = side * cos(angle) + up * sin(angle)
			corners.append(base + spoke * radius * 0.75)
			corners.append(base + along * length * 0.68 + spoke * radius)
		var middle: float = TAU * (s + 0.5) / sides
		var out: Vector3 = side * cos(middle) + up * sin(middle)
		var shade: Color = color.lightened(0.28) if s % 3 == 0 else (color if s % 3 == 1 else color.darkened(0.12))
		var ids: PackedInt32Array = []
		for corner: Vector3 in corners:
			ids.append(add_vertex(corner, out, shade))
		_quad(ids[0], ids[2], ids[3], ids[1])
		var slant: Vector3 = (out + along * 0.7).normalized()
		add_face(add_vertex(corners[1], slant, shade.lightened(0.1)), add_vertex(corners[3], slant, shade.lightened(0.1)), add_vertex(tip, slant, shade.lightened(0.3)))


## Phiến dày kéo dài theo Z từ đa giác trong mặt phẳng XY (đầu hồi, cửa vòm). [param base] là gốc của đa giác.
func slab(color: Color, outline: PackedVector2Array, depth: float, base: Vector3, turn: Vector3 = Vector3.ZERO, edge: Color = Color.TRANSPARENT) -> void:
	var before: Transform3D = at
	at = at * Transform3D(Basis.from_euler(turn * (PI / 180.0)), base)
	var rim: Color = color if edge.a == 0.0 else edge
	var faces: PackedInt32Array = Geometry2D.triangulate_polygon(outline)
	for side: float in [-1.0, 1.0]:
		var first: int = points.size()
		for corner: Vector2 in outline:
			add_vertex(Vector3(corner.x, corner.y, side * depth / 2), Vector3(0, 0, side), color)
		for i: int in range(0, faces.size(), 3):
			add_face(first + faces[i], first + faces[i + 1], first + faces[i + 2])
	var clockwise: float = -1.0 if Geometry2D.is_polygon_clockwise(outline) else 1.0
	for i: int in outline.size():
		var a: Vector2 = outline[i]
		var b: Vector2 = outline[(i + 1) % outline.size()]
		var out: Vector2 = Vector2(b.y - a.y, a.x - b.x).normalized() * clockwise
		var ids: PackedInt32Array = []
		for corner: Vector3 in [Vector3(a.x, a.y, -depth / 2), Vector3(b.x, b.y, -depth / 2), Vector3(b.x, b.y, depth / 2), Vector3(a.x, a.y, depth / 2)]:
			ids.append(add_vertex(corner, Vector3(out.x, out.y, 0), rim))
		_quad(ids[0], ids[1], ids[2], ids[3])
	at = before


## Lá, vảy, vây: viền mỏng, gân giữa dày. Gốc ở [param base], mọc theo [param along], mặt lá hướng [param face].
## [param outline] là (dọc 0..1, nửa rộng 0..1).
func blade(color: Color, tip: Color, base: Vector3, along: Vector3, face: Vector3, length: float, width: float,
		outline: Array[Vector2] = [Vector2(0, 0.15), Vector2(0.35, 1.0), Vector2(0.7, 0.72), Vector2(1, 0)], thick: float = 0.12, bend: float = 0.0) -> void:
	var grow: Vector3 = along.normalized()
	var out: Vector3 = (face - grow * face.dot(grow)).normalized()
	var side: Vector3 = grow.cross(out)
	for back: float in [1.0, -1.0]:
		var before: PackedInt32Array = []
		for step: Vector2 in outline:
			var spot: Vector3 = base + grow * step.x * length + out * bend * length * step.x * step.x
			var shade: Color = color.lerp(tip, step.x)
			var ridge: Vector3 = out * back * width * thick * step.y
			var row: PackedInt32Array = []
			row.append(add_vertex(spot - side * step.y * width, out * back - side * 0.5, shade.darkened(0.04)))
			row.append(add_vertex(spot + ridge, out * back, shade.lightened(0.06)))
			row.append(add_vertex(spot + side * step.y * width, out * back + side * 0.5, shade.darkened(0.04)))
			if not before.is_empty():
				_quad(before[0], before[1], row[1], row[0])
				_quad(before[1], before[2], row[2], row[1])
			before = row


## Màng mỏng hai mặt từ quạt đỉnh: [param hub] nối với từng cặp điểm mép.
func membrane(color: Color, rim_color: Color, hub: Vector3, rim: PackedVector3Array, face: Vector3) -> void:
	for back: float in [1.0, -1.0]:
		var normal: Vector3 = face.normalized() * back
		var lift: Vector3 = normal * 0.006
		var center: int = add_vertex(hub + lift, normal, color)
		var before: int = -1
		for spot: Vector3 in rim:
			var next: int = add_vertex(spot + lift, normal, rim_color)
			if before >= 0:
				add_face(center, before, next)
			before = next


## Tối dần ở khe và sát đất, để khối đọc được khi nhìn từ xa mà không cần thêm đèn.
## Phần gắn vào xương [param hidden] không đổ bóng: mắt mở sẽ để lại quầng đen trên da lúc rồng nhắm mắt.
func shade_corners(reach: float, strength: float = 1.0, ground: float = 0.0, hidden: int = -1) -> void:
	var soup: PackedVector3Array = []
	for index: int in indices:
		if hidden < 0 or bones[index * 4] != hidden:
			soup.append(points[index])
	var solid: TriangleMesh = TriangleMesh.new()
	solid.create_from_faces(soup)
	var rays: PackedVector3Array = []
	for i: int in AO_RAYS:
		var high: float = 1.0 - (i + 0.5) / AO_RAYS * 2.0
		var angle: float = i * PI * (3.0 - sqrt(5.0))
		rays.append(Vector3(cos(angle) * sqrt(1 - high * high), high, sin(angle) * sqrt(1 - high * high)))
	var cache: Dictionary[Vector3i, float] = {}
	for i: int in points.size():
		var normal: Vector3 = normals[i]
		var key: Vector3i = Vector3i(((points[i] + normal * 0.11) * 211.0).round())
		if not cache.has(key):
			var from: Vector3 = points[i] + normal * 0.02
			var open: float = 0.0
			var total: float = 0.0
			for ray: Vector3 in rays:
				var weight: float = ray.dot(normal)
				if weight <= 0.05:
					continue
				total += weight
				var hit: Dictionary = solid.intersect_segment(from, from + ray * reach)
				var gap: float = 1.0
				if not hit.is_empty():
					gap = from.distance_to(hit["position"] as Vector3) / reach
				if ray.y < 0:
					gap = minf(gap, 0.35 + 0.65 * clampf((from.y - ground) / -ray.y / reach, 0, 1))
				open += weight * gap
			cache[key] = open / maxf(total, 0.001)
		var light: float = maxf(lerpf(1.0, smoothstep(0.1, 0.85, cache[key]), strength), _floors[i])
		var base: Color = colors[i]
		colors[i] = Color(base.r * lerpf(AO_DARK.r, 1, light), base.g * lerpf(AO_DARK.g, 1, light), base.b * lerpf(AO_DARK.b, 1, light))


## Lưới có sẵn các mức chi tiết; Godot tự chọn mức theo cỡ trên màn hình.
func build(skinned: bool) -> ArrayMesh:
	var arrays: Array = []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = points
	arrays[Mesh.ARRAY_NORMAL] = normals
	if skinned:
		for i: int in colors.size():
			colors[i].a = zones[i]
		arrays[Mesh.ARRAY_TEX_UV] = guides
		arrays[Mesh.ARRAY_BONES] = bones
		arrays[Mesh.ARRAY_WEIGHTS] = weights
	arrays[Mesh.ARRAY_COLOR] = colors
	arrays[Mesh.ARRAY_INDEX] = indices
	var importer: ImporterMesh = ImporterMesh.new()
	importer.add_surface(Mesh.PRIMITIVE_TRIANGLES, arrays)
	importer.generate_lods(25.0, 60.0, [])
	return importer.get_mesh()
