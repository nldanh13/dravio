class_name RoadPainter
extends Node3D
## Các ô đang chọn trong chế độ lát hoặc gỡ đường (S24 §3). Kéo để vẽ, chạm lại một ô để bỏ chọn.

signal changed
signal refused(code: String)

var removing: bool = false
var cells: Array[Vector2i] = []
var _last: Vector2i
var _marks: MultiMesh = MultiMesh.new()
var _node: MultiMeshInstance3D = MultiMeshInstance3D.new()


func _init() -> void:
	var mark: BoxMesh = BoxMesh.new()
	mark.size = Vector3(0.94, 0.08, 0.94)
	_marks.transform_format = MultiMesh.TRANSFORM_3D
	_marks.mesh = mark
	_node.multimesh = _marks
	_node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(_node)
	_draw()


func tap(cell: Vector2i) -> void:
	if cells.has(cell):
		cells.erase(cell)
		_update()
	elif _allows(cell):
		_add(cell)
	else:
		refused.emit("NOT_OWNED" if removing else "CELL_OCCUPIED")


## Kéo nhanh có thể nhảy qua nhiều ô, nên nối liền từ ô trước. Ô không hợp lệ thì bỏ qua.
func stroke(cell: Vector2i, started: bool) -> void:
	var path: Array[Vector2i] = [cell]
	if not started:
		path = RoadRules.line(_last, cell)
	_last = cell
	for step: Vector2i in path:
		if not cells.has(step) and _allows(step):
			_add(step)


func undo() -> void:
	cells.pop_back()
	_update()


func reset(remove: bool = removing) -> void:
	removing = remove
	cells.clear()
	_update()


func _allows(cell: Vector2i) -> bool:
	return RoadRules.tiles(Session.state).has(cell) if removing else RoadRules.can_lay(cell, Session.state)


func _add(cell: Vector2i) -> void:
	if cells.size() < RoadRules.MAX_CELLS:
		cells.append(cell)
		_update()


func _update() -> void:
	_draw()
	changed.emit()


func _draw() -> void:
	_node.material_override = MeshKit.material(Color(Palette.DANGER if removing else Palette.ENERGY if Settings.colorblind else Palette.MOSS, 0.6))
	_marks.instance_count = cells.size()
	for i: int in cells.size():
		_marks.set_instance_transform(i, Transform3D(Basis.IDENTITY, RoadView.middle(cells[i]) + Vector3(0, 0.08, 0)))
