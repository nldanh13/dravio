class_name StarterPath
extends Node3D
## Đoạn đường lát và cây đổ của Hành trình đầu tiên. Chỉ dựng lại khi ô thay đổi.

const STONE: Array[Color] = [Color("b9a47c"), Color("ad976f"), Color("c4b189")]

var _shown: Array[Vector2i] = []


func refresh(state: IslandState) -> void:
	var road: Array[Vector2i] = JourneyRules.road_cells(state)
	var tree: Vector2i = JourneyRules.tree_cell(state)
	var now: Array[Vector2i] = road + ([tree] as Array[Vector2i])
	if now == _shown:
		return
	_shown = now
	for child: Node in get_children():
		child.queue_free()
	for cell: Vector2i in road:
		_tile(cell)
	if tree.x >= 0:
		_fallen_tree(tree)


static func _middle(cell: Vector2i) -> Vector3:
	return Vector3(cell.x + 0.5, 0, -(cell.y + 0.5))


## Bốn phiến đá lệch màu nhau cho mỗi ô.
func _tile(cell: Vector2i) -> void:
	for i: int in 4:
		var offset: Vector3 = Vector3(-0.24 if i % 2 == 0 else 0.24, 0, -0.24 if i < 2 else 0.24)
		MeshKit.box(self, STONE[(cell.x + cell.y + i) % STONE.size()], Vector3(0.44, 0.05, 0.44), _middle(cell) + offset)


func _fallen_tree(cell: Vector2i) -> void:
	var middle: Vector3 = _middle(cell)
	# Gốc cây đứng một đầu, thân nằm ngang, tán đổ ở đầu kia.
	MeshKit.cylinder(self, Color("8a6240"), 0.24, 0.2, 0.3, middle + Vector3(0.62, 0, 0))
	MeshKit.cylinder(self, Color("d3ad78"), 0.17, 0.17, 0.03, middle + Vector3(0.62, 0.29, 0))
	MeshKit.cylinder(self, Color("8a6240"), 0.17, 0.12, 1.1, middle + Vector3(-0.1, -0.35, 0), Vector3(0, 0, 90))
	for spot: Vector3 in [Vector3(-0.6, 0.34, 0.12), Vector3(-0.45, 0.3, -0.3), Vector3(-0.85, 0.26, -0.12)]:
		MeshKit.ball(self, Color("6f9a4a"), Vector3(0.72, 0.6, 0.72), middle + spot)
