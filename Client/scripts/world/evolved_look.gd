class_name EvolvedLook
extends RefCounted
## Hình rồng đã tiến hóa: vẫn là model của loài, thân ngả nhẹ theo màu nhánh, mọc thêm nét riêng của nhánh
## (evolution_visuals.json, design_motif) trên đầu, hai vai và chót đuôi. Bậc hai nét lớn hơn và có ở gáy; bậc ba có thêm hàng dọc lưng, chân viền vàng.
## Nét được đặt đúng trên mặt da của từng loài. Kích thước thân không đổi (D08.13).
## Có model riêng cho một hình thì bỏ lời gọi [method dress] trong DragonModel với hình đó.

enum Shape { THORN, FLOWER, PUFF, FERN, CURL, SPIKE_CAP, CAP, TWIG, CORAL, FLAME, PETAL, RIBBON, BOLT, STUD, RAY, HALO, SLAB, PLATE, CRYSTAL, STAR, CRESCENT, DISC, FEATHER, FIN }

## Nét của nhánh Chiến đấu và nhánh Hộ vệ, theo thứ tự loài.
const MOTIFS: Array[Vector2i] = [
	Vector2i(Shape.THORN, Shape.FLOWER), Vector2i(Shape.THORN, Shape.PUFF), Vector2i(Shape.FERN, Shape.CURL), Vector2i(Shape.SPIKE_CAP, Shape.CAP), Vector2i(Shape.TWIG, Shape.PUFF),
	Vector2i(Shape.FLAME, Shape.PETAL), Vector2i(Shape.RIBBON, Shape.PUFF), Vector2i(Shape.BOLT, Shape.STUD), Vector2i(Shape.RAY, Shape.HALO), Vector2i(Shape.THORN, Shape.PETAL),
	Vector2i(Shape.SLAB, Shape.PLATE), Vector2i(Shape.CRYSTAL, Shape.STUD), Vector2i(Shape.SLAB, Shape.PLATE), Vector2i(Shape.SLAB, Shape.PLATE), Vector2i(Shape.CRYSTAL, Shape.PLATE),
	Vector2i(Shape.FIN, Shape.HALO), Vector2i(Shape.RIBBON, Shape.CURL), Vector2i(Shape.STAR, Shape.STUD), Vector2i(Shape.CRESCENT, Shape.DISC), Vector2i(Shape.THORN, Shape.PETAL),
	Vector2i(Shape.FEATHER, Shape.PETAL), Vector2i(Shape.FEATHER, Shape.PUFF), Vector2i(Shape.BOLT, Shape.PETAL), Vector2i(Shape.RAY, Shape.PETAL), Vector2i(Shape.FEATHER, Shape.PUFF),
	Vector2i(Shape.FIN, Shape.PETAL), Vector2i(Shape.TWIG, Shape.CORAL), Vector2i(Shape.FIN, Shape.CURL), Vector2i(Shape.CRYSTAL, Shape.PETAL), Vector2i(Shape.FIN, Shape.PETAL),
]
## Nét nằm áp vào da; các nét khác dựng lên và ngả về sau.
const FLAT: Array[Shape] = [Shape.FLOWER, Shape.PUFF, Shape.CURL, Shape.SPIKE_CAP, Shape.CAP, Shape.STUD, Shape.PLATE, Shape.STAR, Shape.DISC]
## Theo bậc, từ bậc một: độ ngả màu của da và cỡ của nét.
const TINTS: Array[float] = [0.12, 0.2, 0.28]
const SIZES: Array[float] = [1.0, 1.3, 1.45]
const GOLD: Color = Color("f2c14e")
## Hướng mọc quanh đầu, từ giữa đầu ra.
const CROWN: Array[Vector3] = [Vector3(0, 1, -0.75), Vector3(0.62, 0.8, -0.7), Vector3(-0.62, 0.8, -0.7), Vector3(0.9, 0.25, -0.75), Vector3(-0.9, 0.25, -0.75)]
const FLANKS: Array[Vector3] = [Vector3(1, 0.75, 0), Vector3(-1, 0.75, 0), Vector3(1, 0.3, -0.35), Vector3(-1, 0.3, -0.35)]
## Chim có cánh che vai nên nét nằm ở ngực.
const BREAST: Array[Vector3] = [Vector3(0.75, 0.1, 1), Vector3(-0.75, 0.1, 1), Vector3(0.35, -0.35, 1), Vector3(-0.35, -0.35, 1)]
## Da xa hơn chừng này là đã dò trúng sừng hay mào chứ không phải thân.
const REACH: float = 0.6

## Theo màu, độ ngả nằm ở kênh alpha.
static var _skins: Dictionary[Color, StandardMaterial3D] = {}
## Đồ gắn thêm của mỗi hình, gộp một lưới bám nhiều xương để mỗi con rồng chỉ thêm một lượt vẽ.
static var _extras: Dictionary[String, ArrayMesh] = {}


static func dress(skeleton: Skeleton3D, body: MeshInstance3D, node: Catalog.Evolution) -> void:
	if node == null:
		return
	body.material_override = _skin(body.material_override as StandardMaterial3D, node.accent, TINTS[node.tier - 1])
	if not _extras.has(node.id):
		_extras[node.id] = _extra(skeleton, body.mesh, node)
	var worn: MeshInstance3D = MeshInstance3D.new()
	worn.name = "Evolved"
	worn.mesh = _extras[node.id]
	worn.material_override = DecorModel.paint()
	worn.skin = body.skin
	# Bóng của thân đã đủ; bóng riêng của nét không thấy rõ mà tốn thêm một lượt vẽ mỗi con.
	worn.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	skeleton.add_child(worn)
	worn.skeleton = NodePath("..")


static func _extra(skeleton: Skeleton3D, body: Mesh, node: Catalog.Evolution) -> ArrayMesh:
	var parts: Node3D = Node3D.new()
	var bones: PackedInt32Array = []
	var species: int = node.species_id.trim_prefix("DRG_").to_int() - 1
	var shape: Shape = (MOTIFS[species].x if node.branch == "assault" else MOTIFS[species].y) as Shape
	var skin: TriangleMesh = body.generate_triangle_mesh()
	var size: float = SIZES[node.tier - 1]
	var snake: bool = skeleton.find_bone("pelvis") < 0
	var bird: bool = skeleton.find_bone("wing_l_lower") >= 0
	var grow: Callable = func(bone: String, from: Vector3, way: Vector3, scale: float) -> void:
		_grow(_hold(parts, bones, skeleton, bone), skin, from, way, shape, scale * size, node)

	var head: Vector3 = _middle(skeleton, "head").lerp(_middle(skeleton, "horns"), 0.35)
	for i: int in 3 if node.tier == 1 else 5:
		grow.call("head", head, CROWN[i], 0.3 if i == 0 else 0.25 if i < 3 else 0.19)
	var chest: String = "spine_02" if snake else "chest"
	for i: int in 2 if node.tier == 1 else 4:
		grow.call(chest, _middle(skeleton, chest), (BREAST if bird else FLANKS)[i], 0.23 if i < 2 else 0.18)
	# Hai bên chót đuôi, hướng ra ngoài.
	var end: Vector3 = _middle(skeleton, "tip")
	var along: Vector3 = (end - _middle(skeleton, _last_tail(skeleton))).normalized()
	var side: Vector3 = along.cross(Vector3.UP if absf(along.y) < 0.9 else Vector3.RIGHT).normalized()
	for turn: float in [-1.0, 1.0]:
		grow.call("tip", end, along * 0.5 + side * turn + Vector3(0, 0.35, 0), 0.22)
	if node.tier > 1:
		var nape: String = "spine_01" if snake else "neck_01"
		grow.call(nape, _middle(skeleton, nape), Vector3(0, 0.8, -1), 0.24)
	if node.tier > 2:
		var rump: String = "spine_03" if snake else "pelvis"
		for i: int in 3:
			var from: Vector3 = _middle(skeleton, chest).lerp(_middle(skeleton, rump), 0.35 + 0.4 * i)
			grow.call(rump, from, Vector3(0, 0.3, -1) if snake else Vector3(0, 1, -0.1), 0.23 - 0.02 * i)
	var made: ArrayMesh = DecorModel.merge(parts, bones)
	parts.free()
	return made


## Dò từ trong thân ra: chạm da trước, nên không vướng cánh hay sừng của loài.
static func _grow(holder: Node3D, skin: TriangleMesh, from: Vector3, way: Vector3, shape: Shape, size: float, node: Catalog.Evolution) -> void:
	var out: Vector3 = way.normalized()
	var hit: Dictionary = skin.intersect_ray(from, out)
	if shape in [Shape.SPIKE_CAP, Shape.CAP] and holder.get_index() < CROWN.size():
		# Rồng Nấm đội mũ kín đầu: nấm nhỏ phải mọc trên mũ.
		hit = skin.intersect_ray(from + out * 2.0, -out)
	var spot: Vector3 = hit.get("position", Vector3.INF)
	if hit.is_empty() or (spot.distance_to(from) > REACH and shape not in [Shape.SPIKE_CAP, Shape.CAP]):
		spot = _nearest(skin, from + out * 0.12)
	var up: Vector3 = out if FLAT.has(shape) else (out + Vector3(0, 0.15, -0.55)).normalized()
	_place(holder, spot - out * 0.045, up, shape, size, node)


## Xương chót đuôi có khi nằm ngoài thân nên tia dò trượt: lấy điểm da gần nhất để nét không lơ lửng.
static func _nearest(skin: TriangleMesh, from: Vector3) -> Vector3:
	var best: Vector3 = Vector3.INF
	for point: Vector3 in skin.get_faces():
		if point.distance_squared_to(from) < best.distance_squared_to(from):
			best = point
	return best


static func _place(holder: Node3D, spot: Vector3, up: Vector3, shape: Shape, size: float, node: Catalog.Evolution) -> void:
	var front: Vector3 = Vector3.BACK if absf(up.z) < 0.95 else Vector3.UP
	var side: Vector3 = up.cross(front).normalized()
	var at: Node3D = Node3D.new()
	at.transform = holder.transform.affine_inverse() * Transform3D(Basis(side, up, side.cross(up)).scaled(Vector3.ONE * size), spot)
	holder.add_child(at)
	_draw(at, shape, node.accent, node.tint)
	if node.tier > 2:
		_ring(at, GOLD, 0.12, 0.22, Vector3(0, 0.12, 0))


## Vẽ một nét trong khối cao chừng một đơn vị: mọc theo +Y, mặt trước là +Z.
static func _draw(to: Node3D, shape: Shape, main: Color, base: Color) -> void:
	var light: Color = main.lightened(0.4)
	var deep: Color = main.lerp(base, 0.55)
	match shape:
		Shape.THORN:
			_leaf(to, main, 1.0, 0.3, Vector3.ZERO, 0)
			_leaf(to, deep, 0.62, 0.24, Vector3(0.16, 0, 0.02), -34)
			_leaf(to, deep, 0.62, 0.24, Vector3(-0.16, 0, 0.02), 34)
		Shape.FLOWER:
			for i: int in 5:
				var way: float = TAU * i / 5
				_ball(to, Color("f6b3bd") if i % 2 == 0 else Color("fbd0cf"), Vector3(0.5, 0.16, 0.5), Vector3(cos(way) * 0.32, 0.16, sin(way) * 0.32))
			_ball(to, GOLD, Vector3(0.3, 0.26, 0.3), Vector3(0, 0.2, 0))
			_leaf(to, main, 0.7, 0.26, Vector3(0.2, 0.02, 0), -78)
			_leaf(to, main, 0.7, 0.26, Vector3(-0.2, 0.02, 0), 78)
		Shape.PUFF:
			_ball(to, main, Vector3(0.75, 0.62, 0.7), Vector3(0, 0.18, 0))
			_ball(to, light, Vector3(0.5, 0.44, 0.5), Vector3(0.32, 0.1, 0.12))
			_ball(to, deep.lerp(main, 0.5), Vector3(0.52, 0.42, 0.5), Vector3(-0.3, 0.1, -0.1))
		Shape.FERN:
			_leaf(to, main, 1.05, 0.2, Vector3.ZERO, 0)
			for i: int in 3:
				for side: float in [-1.0, 1.0]:
					_leaf(to, deep if i % 2 == 0 else main, 0.42 - 0.07 * i, 0.15, Vector3(0.03 * side, 0.12 + 0.24 * i, 0), -52 * side)
		Shape.CURL:
			var coil: PackedVector3Array = [Vector3(0.18, 0, 0)]
			var widths: PackedFloat32Array = [0.17]
			for i: int in 8:
				var way: float = i * 0.85 - 0.6
				var far: float = 0.44 - 0.045 * i
				coil.append(Vector3(cos(way) * far, 0.45 + sin(way) * far, 0))
				widths.append(0.15 - 0.009 * i)
			_sweep(to, main, coil, widths)
			_ball(to, light, Vector3.ONE * 0.24, coil[8])
		Shape.SPIKE_CAP, Shape.CAP:
			_cone(to, Color("f3e7d3"), 0.12, 0.1, 0.45, Vector3.ZERO)
			if shape == Shape.CAP:
				_ball(to, main, Vector3(0.85, 0.55, 0.85), Vector3(0, 0.45, 0))
			else:
				_cone(to, main, 0.45, 0.0, 0.75, Vector3(0, 0.36, 0), Vector3.ZERO, 8)
			for i: int in 3:
				var way: float = TAU * i / 3 + 0.5
				_ball(to, Color("fff6e8"), Vector3.ONE * 0.15, Vector3(cos(way) * 0.3, 0.6, sin(way) * 0.3))
		Shape.TWIG, Shape.CORAL:
			var wood: Color = main if shape == Shape.CORAL else main.lerp(Color("7a5636"), 0.75 if main.g > main.b * 1.2 else 0.0)
			var blunt: float = 0.09 if shape == Shape.CORAL else 0.0
			for fork: Vector3 in [Vector3(0, 1.0, 0), Vector3(0.05, 0.55, -42), Vector3(-0.04, 0.6, 38)]:
				var foot: Vector3 = Vector3(fork.x, 0.0 if fork.z == 0 else 0.3, 0)
				_cone(to, wood, 0.12, blunt, fork.y, foot, Vector3(0, 0, fork.z))
				if shape == Shape.CORAL:
					_ball(to, light, Vector3.ONE * 0.26, foot + Vector3(0, fork.y, 0).rotated(Vector3.BACK, deg_to_rad(fork.z)))
		Shape.FLAME:
			_leaf(to, base.lerp(main, 0.25), 1.05, 0.38, Vector3(0, 0, -0.03), 0)
			_leaf(to, main, 0.72, 0.3, Vector3(0.17, 0, 0), -26)
			_leaf(to, main, 0.72, 0.3, Vector3(-0.17, 0, 0), 26)
			_leaf(to, Color("ffe59a"), 0.6, 0.24, Vector3(0, 0, 0.07), 0)
		Shape.PETAL:
			for turn: float in [-34.0, 34.0, 0.0]:
				var reach: float = 0.5 if turn == 0 else 0.38
				_ball(to, main if turn == 0 else deep, Vector3(0.38, reach * 1.7, 0.16), Vector3(0, reach, 0.03 if turn == 0 else 0.0).rotated(Vector3.BACK, deg_to_rad(turn)), Vector3(0, 0, turn))
			_ball(to, light, Vector3(0.18, 0.5, 0.12), Vector3(0, 0.5, 0.1))
		Shape.RIBBON:
			for side: float in [-1.0, 1.0]:
				var path: PackedVector3Array = []
				var widths: PackedFloat32Array = []
				for i: int in 7:
					path.append(Vector3(side * (0.08 + 0.05 * i + 0.1 * sin(i * 1.1)), 0.18 * i, -0.02 * i * i))
					widths.append(0.17 * (1.0 - i / 6.0))
				_sweep(to, main if side > 0 else light, path, widths)
		Shape.BOLT:
			_box(to, main, Vector3(0.24, 0.5, 0.14), Vector3(0.05, 0.2, 0), -24)
			_box(to, light, Vector3(0.36, 0.14, 0.14), Vector3(0.0, 0.46, 0), 12)
			_cone(to, main, 0.15, 0.0, 0.62, Vector3(-0.08, 0.45, 0), Vector3(0, 0, -24), 4)
		Shape.STUD:
			_ring(to, deep, 0.3, 0.42, Vector3(0, 0.08, 0))
			_ball(to, main, Vector3(0.58, 0.44, 0.58), Vector3(0, 0.14, 0))
			_ball(to, light, Vector3(0.2, 0.14, 0.2), Vector3(0.08, 0.32, 0.08))
		Shape.RAY:
			for turn: float in [-44.0, -22.0, 0.0, 22.0, 44.0]:
				_cone(to, main if turn == 0 or absf(turn) > 30 else light, 0.11, 0.0, 1.0 - absf(turn) / 110.0, Vector3.ZERO, Vector3(0, 0, turn))
		Shape.HALO:
			_ring(to, main, 0.26, 0.46, Vector3(0, 0.36, 0), true)
			_ball(to, light, Vector3.ONE * 0.28, Vector3(0, 0.36, 0))
		Shape.SLAB:
			_slab(to, main, Vector3(0.44, 0.85, 0.2), Vector3.ZERO, 0)
			_slab(to, deep, Vector3(0.36, 0.55, 0.2), Vector3(0.2, 0, 0.04), -28)
			_slab(to, deep.darkened(0.12), Vector3(0.36, 0.5, 0.2), Vector3(-0.2, 0, 0.02), 30)
		Shape.PLATE:
			_ball(to, deep.darkened(0.15), Vector3(1.0, 0.26, 0.92), Vector3(0, 0.06, 0))
			_ball(to, main, Vector3(0.74, 0.3, 0.68), Vector3(0, 0.14, 0))
		Shape.CRYSTAL:
			for prism: Vector4 in [Vector4(0, 0, 1.0, 0), Vector4(0.17, 0.05, 0.66, -26), Vector4(-0.17, 0.03, 0.58, 28)]:
				var stem: Node3D = Node3D.new()
				stem.position = Vector3(prism.x, 0, prism.y)
				stem.rotation_degrees.z = prism.w
				to.add_child(stem)
				var tone: Color = main if prism.w == 0 else light
				_cone(stem, tone, 0.12, 0.15, prism.z * 0.65, Vector3.ZERO, Vector3.ZERO, 6)
				_cone(stem, tone.lightened(0.25), 0.15, 0.0, prism.z * 0.35, Vector3(0, prism.z * 0.65, 0), Vector3.ZERO, 6)
		Shape.STAR:
			for i: int in 5:
				_cone(to, main if i % 2 == 0 else light, 0.16, 0.0, 0.62, Vector3(0, 0.16, 0), Vector3(90, 0, 0) + Vector3(0, 72 * i, 0), 4)
			_ball(to, light, Vector3(0.36, 0.3, 0.36), Vector3(0, 0.16, 0))
		Shape.CRESCENT:
			var path: PackedVector3Array = []
			var widths: PackedFloat32Array = []
			for i: int in 9:
				var way: float = lerpf(-0.75, PI + 0.75, i / 8.0)
				path.append(Vector3(cos(way) * 0.42, 0.44 - sin(way) * 0.42, 0))
				widths.append(0.19 * sin(PI * i / 8.0))
			_sweep(to, main, path, widths)
		Shape.DISC:
			_ball(to, main, Vector3(0.8, 0.24, 0.8), Vector3(0, 0.12, 0))
			_ring(to, deep, 0.38, 0.5, Vector3(0, 0.1, 0))
		Shape.FEATHER:
			for turn: float in [-26.0, 26.0, 0.0]:
				_leaf(to, main if turn == 0 else deep, 1.15 if turn == 0 else 0.85, 0.27, Vector3(0, 0, 0.04 if turn == 0 else 0.0), turn)
			_cone(to, light, 0.035, 0.0, 0.95, Vector3(0, 0, 0.1))
		Shape.FIN:
			for i: int in 4:
				_leaf(to, main if i % 2 == 0 else deep, 1.0 - 0.14 * i, 0.32, Vector3(0, 0, 0.015 * i), 12 - 26 * i)


## Lá dẹt nhọn hai đầu, phình ở một phần ba dưới.
static func _leaf(to: Node3D, color: Color, length: float, width: float, foot: Vector3, turn: float) -> void:
	var leaf: Node3D = Node3D.new()
	leaf.position = foot
	leaf.rotation_degrees.z = turn
	leaf.scale = Vector3(1, 1, 0.42)
	to.add_child(leaf)
	_cone(leaf, color, width * 0.4, width * 0.62, length * 0.32, Vector3.ZERO, Vector3.ZERO, 6)
	_cone(leaf, color, width * 0.62, 0.0, length * 0.68, Vector3(0, length * 0.32, 0), Vector3.ZERO, 6)


## Phiến đá vát đỉnh.
static func _slab(to: Node3D, color: Color, size: Vector3, foot: Vector3, turn: float) -> void:
	var slab: Node3D = Node3D.new()
	slab.position = foot
	slab.rotation_degrees.z = turn
	slab.scale = Vector3(1, 1, size.z / size.x)
	to.add_child(slab)
	_cone(slab, color, size.x * 0.55, size.x * 0.6, size.y * 0.6, Vector3.ZERO, Vector3.ZERO, 5)
	_cone(slab, color.lightened(0.14), size.x * 0.6, size.x * 0.16, size.y * 0.4, Vector3(0, size.y * 0.6, 0), Vector3.ZERO, 5)


static func _cone(to: Node3D, color: Color, bottom: float, top: float, height: float, foot: Vector3, turn: Vector3 = Vector3.ZERO, sides: int = 6) -> void:
	var mesh: CylinderMesh = CylinderMesh.new()
	mesh.bottom_radius = bottom
	mesh.top_radius = top
	mesh.height = height
	mesh.radial_segments = sides
	mesh.rings = 0
	mesh.cap_bottom = false
	mesh.cap_top = top > 0.0
	MeshKit.add(to, mesh, color, foot + Basis.from_euler(turn * PI / 180.0) * Vector3(0, height / 2, 0), turn)


static func _ball(to: Node3D, color: Color, size: Vector3, at: Vector3, turn: Vector3 = Vector3.ZERO) -> void:
	var mesh: SphereMesh = SphereMesh.new()
	# Khối nhỏ hoặc dẹt thì ít mặt hơn.
	var full: bool = minf(size.x, size.z) > 0.4 and size.y > 0.4
	mesh.radial_segments = 8 if full else 6
	mesh.rings = 3 if full else (1 if size.y < 0.2 else 2)
	MeshKit.add(to, mesh, color, at, turn).scale = size


## Ống thuôn theo đường cong nằm trong mặt phẳng XY, dẹt bớt theo Z.
static func _sweep(to: Node3D, color: Color, path: PackedVector3Array, widths: PackedFloat32Array) -> void:
	const SIDES: int = 6
	var spots: PackedVector3Array = []
	var normals: PackedVector3Array = []
	var indices: PackedInt32Array = []
	for i: int in path.size():
		var along: Vector3 = (path[mini(i + 1, path.size() - 1)] - path[maxi(i - 1, 0)]).normalized()
		var across: Vector3 = Vector3.BACK.cross(along).normalized()
		for k: int in SIDES:
			var way: float = TAU * k / SIDES
			var out: Vector3 = across * cos(way) + Vector3.BACK * sin(way) * 0.7
			spots.append(path[i] + out * widths[i])
			normals.append(out.normalized())
			if i > 0:
				var next: int = (k + 1) % SIDES
				var here: int = i * SIDES
				indices.append_array([here + k, here + next, here - SIDES + k, here + next, here - SIDES + next, here - SIDES + k])
	var arrays: Array = []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = spots
	arrays[Mesh.ARRAY_NORMAL] = normals
	arrays[Mesh.ARRAY_INDEX] = indices
	var mesh: ArrayMesh = ArrayMesh.new()
	mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
	MeshKit.add(to, mesh, color, Vector3.ZERO)


static func _box(to: Node3D, color: Color, size: Vector3, at: Vector3, turn: float) -> void:
	var mesh: BoxMesh = BoxMesh.new()
	mesh.size = size
	MeshKit.add(to, mesh, color, at, Vector3(0, 0, turn))


## Vòng tròn nằm quanh trục mọc, hoặc dựng đứng quay mặt ra trước.
static func _ring(to: Node3D, color: Color, inner: float, outer: float, at: Vector3, standing: bool = false) -> void:
	var mesh: TorusMesh = TorusMesh.new()
	mesh.inner_radius = inner
	mesh.outer_radius = outer
	mesh.rings = 9
	mesh.ring_segments = 3
	MeshKit.add(to, mesh, color, at, Vector3(90, 0, 0) if standing else Vector3.ZERO)


## Xương đuôi cuối; họ rắn không có đuôi riêng nên lấy đốt sống cuối.
static func _last_tail(skeleton: Skeleton3D) -> String:
	var last: String = ""
	for i: int in skeleton.get_bone_count():
		var title: String = skeleton.get_bone_name(i)
		if (title.begins_with("tail_") or title.begins_with("spine_")) and title > last:
			last = title
	return last


static func _middle(skeleton: Skeleton3D, title: String) -> Vector3:
	return skeleton.get_bone_global_rest(skeleton.find_bone(title)).origin


## Chỗ gắn ở tư thế gốc của xương.
static func _hold(parts: Node3D, bones: PackedInt32Array, skeleton: Skeleton3D, title: String) -> Node3D:
	var bone: int = skeleton.find_bone(title)
	var node: Node3D = Node3D.new()
	node.transform = skeleton.get_bone_global_rest(bone)
	parts.add_child(node)
	bones.append(bone)
	return node


static func _skin(plain: StandardMaterial3D, tint: Color, share: float) -> StandardMaterial3D:
	var key: Color = Color(tint, share)
	if not _skins.has(key):
		var made: StandardMaterial3D = plain.duplicate()
		made.albedo_color = Color.WHITE.lerp(tint, share)
		_skins[key] = made
	return _skins[key]
