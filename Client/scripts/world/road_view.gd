class_name RoadView
extends Node3D
## Đường trên đảo và cây đổ của Hành trình đầu tiên. Mọi ô nằm trong một lưới gộp, chỉ dựng lại khi ô thay đổi.

const SLABS: int = 4
## Ba sắc cho mỗi vật liệu, theo thời đại: đất nện, sỏi, đá lát, gạch, cẩm thạch.
static var _tones: Array[PackedColorArray] = [
	PackedColorArray([Color("b9a47c"), Color("ad976f"), Color("c4b189")]),
	PackedColorArray([Color("a9a79f"), Color("9a9890"), Color("b8b5aa")]),
	PackedColorArray([Color("8f9aa3"), Color("7f8a94"), Color("9ea8b0")]),
	PackedColorArray([Color("b5694c"), Color("a55c42"), Color("c27a5b")]),
	PackedColorArray([Color("ece7dc"), Color("dcd6ca"), Color("f6f2ea")]),
]

var _shown: Dictionary[Vector2i, int] = {}
var _shown_tree: Vector2i = Vector2i(-1, -1)
var _slabs: MultiMesh = MultiMesh.new()
var _tree: MeshInstance3D


func _init() -> void:
	var slab: BoxMesh = BoxMesh.new()
	slab.size = Vector3(0.44, 0.05, 0.44)
	_slabs.transform_format = MultiMesh.TRANSFORM_3D
	_slabs.use_colors = true
	_slabs.mesh = slab
	var paint: StandardMaterial3D = StandardMaterial3D.new()
	paint.vertex_color_use_as_albedo = true
	paint.vertex_color_is_srgb = true
	paint.roughness = 1.0
	paint.specular_mode = BaseMaterial3D.SPECULAR_DISABLED
	var node: MultiMeshInstance3D = MultiMeshInstance3D.new()
	node.multimesh = _slabs
	node.material_override = paint
	add_child(node)


func refresh(state: IslandState) -> void:
	var tiles: Dictionary[Vector2i, int] = RoadRules.tiles(state)
	if tiles != _shown:
		_shown = tiles
		_lay()
	var tree: Vector2i = JourneyRules.tree_cell(state)
	if tree == _shown_tree:
		return
	_shown_tree = tree
	if _tree != null:
		_tree.queue_free()
		_tree = null
	if tree.x >= 0:
		_tree = MeshInstance3D.new()
		_tree.mesh = ObstacleView.mesh("OBS_002")
		_tree.material_override = DecorModel.paint()
		_tree.position = middle(tree)
		add_child(_tree)


static func middle(cell: Vector2i) -> Vector3:
	return Vector3(cell.x + 0.5, 0, -(cell.y + 0.5))


## Bốn phiến lệch màu nhau cho mỗi ô.
func _lay() -> void:
	_slabs.instance_count = _shown.size() * SLABS
	var at: int = 0
	for cell: Vector2i in _shown:
		var tones: PackedColorArray = _tones[_shown[cell] - 1]
		for i: int in SLABS:
			var offset: Vector3 = Vector3(-0.24 if i % 2 == 0 else 0.24, 0.025, -0.24 if i < 2 else 0.24)
			_slabs.set_instance_transform(at, Transform3D(Basis.IDENTITY, middle(cell) + offset))
			_slabs.set_instance_color(at, tones[(cell.x + cell.y + i) % tones.size()])
			at += 1
