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
	var tree: Node3D = Node3D.new()
	tree.position = _middle(cell)
	add_child(tree)
	ObstacleView.draw(tree, "OBS_002")
