class_name DecorView
extends Node3D
## Trang trí trên đảo. Mỗi loại một lưới gộp, nên trăm món cũng chỉ tốn tối đa 30 lượt vẽ.

## Món đang dời, do bóng đặt vẽ thay.
var lifted: String = "":
	set(value):
		lifted = value
		_draw()

var _items: Array[Decoration] = []
var _shown: String = ""
var _batches: Dictionary[String, MultiMeshInstance3D] = {}
var _targets: Dictionary[String, WorldTarget] = {}


func refresh(state: IslandState) -> void:
	_items = state.decor.values()
	_draw()


static func middle(cell: Vector2i, size: int) -> Vector3:
	return Vector3(cell.x + size / 2.0, 0, -(cell.y + size / 2.0))


## Xoay [param turn] độ theo chiều kim đồng hồ khi nhìn từ trên xuống.
static func facing(turn: int) -> Basis:
	return Basis(Vector3.UP, -deg_to_rad(turn))


func _draw() -> void:
	var look: String = lifted + str(_items.map(func(item: Decoration) -> Array: return [item.id, item.cell, item.turn]))
	if look == _shown:
		return
	_shown = look
	var places: Dictionary[String, Array] = {}
	var standing: Dictionary[String, bool] = {}
	for item: Decoration in _items:
		if item.id == lifted:
			continue
		standing[item.id] = true
		var spot: Vector3 = middle(item.cell, Catalog.p1().decoration(item.type_id).size)
		if not places.has(item.type_id):
			places[item.type_id] = []
		places[item.type_id].append(Transform3D(facing(item.turn), spot))
		if not _targets.has(item.id):
			var bounds: AABB = DecorModel.mesh(item.type_id).get_aabb()
			_targets[item.id] = WorldTarget.new(WorldTarget.Kind.DECOR, item.id, Vector3(maxf(bounds.size.x, 0.9), bounds.end.y, maxf(bounds.size.z, 0.9)))
			add_child(_targets[item.id])
		_targets[item.id].position = spot
	for id: String in _targets.keys():
		if not standing.has(id):
			_targets[id].queue_free()
			_targets.erase(id)
	for type_id: String in _batches.keys():
		if not places.has(type_id):
			_batches[type_id].queue_free()
			_batches.erase(type_id)
	for type_id: String in places:
		if not _batches.has(type_id):
			var batch: MultiMeshInstance3D = MultiMeshInstance3D.new()
			batch.multimesh = MultiMesh.new()
			batch.multimesh.transform_format = MultiMesh.TRANSFORM_3D
			batch.multimesh.mesh = DecorModel.mesh(type_id)
			batch.material_override = DecorModel.cover(batch.multimesh.mesh)
			_batches[type_id] = batch
			add_child(batch)
		var grid: MultiMesh = _batches[type_id].multimesh
		grid.instance_count = places[type_id].size()
		for i: int in grid.instance_count:
			var place: Transform3D = places[type_id][i]
			grid.set_instance_transform(i, place)
