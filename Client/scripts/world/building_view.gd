class_name BuildingView
extends Node3D
## Hình một công trình trên lưới, tên và bong bóng thu hoạch. Gốc đặt giữa đáy ô chiếm.

const FOLDER: String = "res://assets/models/buildings/"
const FALLBACK: String = "BLD_008"
const TIMBER: Color = Color("a06a3c")
const PLANK: Color = Color("c99b5f")
## Tâm ổ rơm trong model Tổ rồng.
const NEST: Vector3 = Vector3(-0.5, 0.36, 0.62)
const EGG: Color = Color("fbeed2")
const EGG_SPOT: Color = Color("9cc77a")
## Bong bóng báo trứng trong tổ đã nở, thay cho mã tài nguyên.
const EGG_READY: String = "egg"

var building_id: String
var type_id: String
var height: float = 2.5
var _bubble: Sprite3D
var _label: Label3D
var _scaffold: Node3D
var _egg: Node3D
var _footprint: float


func _init(state: BuildingState) -> void:
	building_id = state.id
	type_id = state.type_id
	var def: Catalog.Building = Catalog.p1().building(type_id)
	_footprint = float(def.footprint if def != null else 3)
	place(Vector2i(state.x, state.y))


func place(cell: Vector2i) -> void:
	position = Vector3(cell.x + _footprint / 2, 0, -(cell.y + _footprint / 2))


func _ready() -> void:
	var model: MeshInstance3D = MeshInstance3D.new()
	var path: String = FOLDER + type_id + ".res"
	model.mesh = load(path if ResourceLoader.exists(path) else FOLDER + FALLBACK + ".res") as Mesh
	model.material_override = preload("res://assets/models/model.tres")
	add_child(model)
	height = model.mesh.get_aabb().end.y
	# Ôm sát hình, không chiếm cả ô đất, để không che cú chạm vào rồng phía sau.
	add_child(WorldTarget.new(WorldTarget.Kind.BUILDING, building_id, Vector3(_footprint * 0.72, height * 0.8, _footprint * 0.72)))

	_label = Label3D.new()
	_label.font = preload("res://assets/fonts/Nunito-Bold.ttf")
	_label.font_size = 44
	_label.outline_size = 14
	_label.modulate = Palette.TEXT_SCENE
	_label.outline_modulate = Palette.TEXT
	_label.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	_label.no_depth_test = true
	_label.fixed_size = true
	_label.pixel_size = 0.00026
	_label.position.y = height + 0.8
	add_child(_label)

	_bubble = Sprite3D.new()
	_bubble.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	_bubble.no_depth_test = true
	_bubble.fixed_size = true
	_bubble.pixel_size = 0.00034
	_bubble.position.y = height + 1.3
	_bubble.render_priority = 1
	_bubble.hide()
	add_child(_bubble)


func set_label(text: String) -> void:
	_label.text = text


func set_label_visible(on: bool) -> void:
	_label.visible = on and not _bubble.visible


func set_bubble(resource: String) -> void:
	if resource.is_empty():
		_bubble.hide()
	elif not _bubble.visible:
		_bubble.texture = Art.hud("dragons") if resource == EGG_READY else Art.resource_icon(resource)
		_bubble.show()
	_label.visible = not _bubble.visible


func set_building(on: bool) -> void:
	if on == (_scaffold != null):
		return
	if not on:
		_scaffold.queue_free()
		_scaffold = null
		return
	_scaffold = Node3D.new()
	add_child(_scaffold)
	var side: float = _footprint / 2 - 0.15
	for corner: Vector2 in [Vector2(-1, -1), Vector2(1, -1), Vector2(-1, 1), Vector2(1, 1)]:
		MeshKit.box(_scaffold, TIMBER, Vector3(0.14, height + 0.3, 0.14), Vector3(corner.x * side, 0, corner.y * side))
	for level: float in [0.45, 0.9]:
		for turn: float in [0.0, 90.0]:
			for sign: float in [-1.0, 1.0]:
				var place: Vector3 = Vector3(0, height * level, sign * side) if turn == 0.0 else Vector3(sign * side, height * level, 0)
				MeshKit.box(_scaffold, PLANK, Vector3(side * 2, 0.1, 0.12), place, Vector3(0, turn, 0))


## Trứng nằm trong ổ khi Tổ rồng đang ấp.
func set_egg(on: bool) -> void:
	if on == (_egg != null):
		return
	if not on:
		_egg.queue_free()
		_egg = null
		return
	_egg = Node3D.new()
	_egg.position = NEST
	_egg.rotation_degrees = Vector3(8, 0, 10)
	add_child(_egg)
	MeshKit.ball(_egg, EGG, Vector3(0.62, 0.80, 0.62), Vector3.ZERO)
	for spot: Vector3 in [Vector3(-0.5, 0.45, 0.7), Vector3(-0.85, 0.15, 0.1), Vector3(0.35, 0.3, 0.85), Vector3(-0.15, 0.95, 0.1), Vector3(-0.75, -0.1, 0.65)]:
		var out: Vector3 = spot.normalized()
		MeshKit.ball(_egg, EGG_SPOT, Vector3.ONE * 0.13, Vector3(out.x * 0.27, out.y * 0.355, out.z * 0.27))
