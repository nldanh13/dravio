class_name ShoreLife
extends Node3D
## Bến thuyền, hàng rào đèn, rương và rừng quanh mép đảo, dùng model của chủ dự án. Chỉ để ngắm, không chạm được.

const FOLDER: String = "res://assets/models/props/"
## Vật bày riêng: tên, góc quanh tâm đảo (độ, 90 là phía trước), khoảng cách tới mép cỏ, độ cao, hướng mặt, cỡ.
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
		var radius: float = (IslandTerrain.HALF * IslandTerrain.reach(angle)) * _factor + (PIECES[i][2] as float)
		(get_child(i) as Node3D).position = Vector3(IslandTerrain.CENTER.x + cos(angle) * radius, PIECES[i][3], -IslandTerrain.CENTER.y + sin(angle) * radius)


## Trồng rừng vào các chỗ cho sẵn; mỗi loại một lượt vẽ.
static func plant(spots: Array[Vector3], random: RandomNumberGenerator) -> Array[MultiMeshInstance3D]:
	var places: Array[Array] = [[], [], [], []]
	for i: int in spots.size():
		var kind: int = 3 if i % 5 == 0 else 2 if i % 5 == 3 else i % 2
		var size: float = random.randf_range(0.8, 1.25) * (FOREST[kind][1] as float)
		places[kind].append(Transform3D(Basis(Vector3.UP, random.randf() * TAU).scaled(Vector3.ONE * size), spots[i] - Vector3(0, 0.03, 0)))
	var made: Array[MultiMeshInstance3D] = []
	for kind: int in FOREST.size():
		var many: MultiMesh = MultiMesh.new()
		many.transform_format = MultiMesh.TRANSFORM_3D
		many.mesh = load(FOLDER + (FOREST[kind][0] as String) + ".res")
		many.instance_count = places[kind].size()
		for i: int in places[kind].size():
			many.set_instance_transform(i, places[kind][i])
		var node: MultiMeshInstance3D = MultiMeshInstance3D.new()
		node.multimesh = many
		made.append(node)
	return made
