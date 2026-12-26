class_name ShoreLife
extends Node3D
## Bến thuyền, hàng rào đèn, rương và rừng quanh mép đảo, dùng model của chủ dự án. Chỉ để ngắm, không chạm được.

const FOLDER: String = "res://assets/models/props/"
## Mỗi vật có tên, góc quanh tâm đảo (độ, 90 là phía trước), khoảng cách tới mép cỏ ban đầu, độ cao, hướng mặt và cỡ.
const PIECES: Array[Array] = [
	["ShoreDock", 58.0, 3.0, -0.85, 32.0, 1.25],
	["TreasureChest", 50.0, 0.3, -0.12, 20.0, 0.9],
	["FenceLantern", 66.0, -0.2, -0.05, 24.0, 0.9],
	["FenceLantern", 42.0, -0.2, -0.05, 48.0, 0.9],
	["Sailboat", 128.0, 6.6, -0.95, -30.0, 2.2],
	["Sailboat", 20.0, 8.2, -0.95, 75.0, 1.9],
]
## Cây và đá của rừng ven đảo: tên, cỡ gốc.
const FOREST: Array[Array] = [["OakTree", 1.25], ["PineTree", 1.45], ["FlowerBush", 1.0], ["MossyRock", 0.62]]

var _factor: float = 1.0


func _ready() -> void:
	for piece: Array in PIECES:
		var body: MeshInstance3D = MeshInstance3D.new()
		body.mesh = load(FOLDER + (piece[0] as String) + ".res")
		body.rotation_degrees.y = piece[4]
		body.scale = Vector3.ONE * (piece[5] as float)
		add_child(body)
	_spread()


## Bày lại theo mép đảo khi đảo rộng ra.
func grow(factor: float) -> void:
	_factor = factor
	_spread()


func _spread() -> void:
	for i: int in get_child_count():
		var angle: float = deg_to_rad(PIECES[i][1] as float)
		# Bãi cát rộng ra khi mở đất. Bến và tàu dời theo mép nước, rương và đèn theo mép cỏ.
		var edge := IslandTerrain.HALF
		if PIECES[i][0] in ["ShoreDock", "Sailboat"]:
			edge = IslandTerrain.waterline_radius()
		var radius := (IslandTerrain.HALF + edge * (_factor - 1.0)) * IslandTerrain.reach(angle) + (PIECES[i][2] as float)
		(get_child(i) as Node3D).position = Vector3(IslandTerrain.CENTER.x + cos(angle) * radius, PIECES[i][3], -IslandTerrain.CENTER.y + sin(angle) * radius)


## Chỗ đứng của từng vật: x, z và bán kính cần tránh.
func things() -> PackedVector3Array:
	var out: PackedVector3Array = []
	for i: int in get_child_count():
		var place := (get_child(i) as Node3D).position
		out.append(Vector3(place.x, place.z, 2.4 if PIECES[i][0] in ["ShoreDock", "Sailboat"] else 0.9))
	return out


## Nhân màu nhẹ lên ảnh gốc. Không rút số ngẫu nhiên nên giữ nguyên vị trí và hướng.
static func tint(index: int) -> Color:
	match index % 4:
		1:
			return Color("e6f4ed")
		2:
			return Color("e5e8dc")
		3:
			return Color("fff2d9")
	return Color.WHITE


## Mỗi cây nhập là một khối. Thu cả thân và tán quanh gốc, không nới chân đế.
static func tree_shape(index: int) -> Vector3:
	match index % 3:
		1:
			return Vector3(0.89, 1.0, 0.89)
		2:
			return Vector3(1.0, 0.90, 1.0)
	return Vector3.ONE


## Trồng rừng vào các chỗ cho sẵn, mỗi loại một lượt vẽ.
static func plant(spots: Array[Vector3], random: RandomNumberGenerator) -> Array[MultiMeshInstance3D]:
	var places: Array[Array] = [[], [], [], []]
	for i: int in spots.size():
		var kind: int = 3 if i % 5 == 0 else 2 if i % 5 == 3 else i % 2
		var size: float = random.randf_range(0.8, 1.25) * (FOREST[kind][1] as float)
		var shape := tree_shape(places[kind].size()) if kind < 2 else Vector3.ONE
		var basis := Basis(Vector3.UP, random.randf() * TAU) * Basis.from_scale(shape * size)
		places[kind].append(Transform3D(basis, spots[i] - Vector3(0, 0.03, 0)))
	var made: Array[MultiMeshInstance3D] = []
	for kind: int in FOREST.size():
		var many: MultiMesh = MultiMesh.new()
		many.transform_format = MultiMesh.TRANSFORM_3D
		many.use_colors = true
		many.mesh = load(FOLDER + (FOREST[kind][0] as String) + ".res")
		many.instance_count = places[kind].size()
		for i: int in places[kind].size():
			many.set_instance_transform(i, places[kind][i])
			many.set_instance_color(i, tint(i))
		var node: MultiMeshInstance3D = MultiMeshInstance3D.new()
		node.multimesh = many
		# Chỉ sao vật liệu của lô này, vẫn dùng chung lưới và ảnh với các cảnh khác.
		var skin := many.mesh.surface_get_material(0).duplicate() as StandardMaterial3D
		skin.vertex_color_use_as_albedo = true
		node.material_override = skin
		made.append(node)
	return made
