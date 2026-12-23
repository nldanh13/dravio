class_name BuildingView
extends Node3D
## Hình một công trình trên lưới, tên và bong bóng thu hoạch. Gốc đặt giữa đáy ô chiếm.

const WALL: Color = Color("f3e2bf")
const TIMBER: Color = Color("8a5a34")
const STONE: Color = Color("b3a896")
const TEAL: Color = Color("4d8f8a")
const STRAW: Color = Color("d9a94e")
const SOIL: Color = Color("8b6242")
const LEAF: Color = Color("7fa850")
const RUST: Color = Color("bf6a45")
## Bong bóng báo trứng trong tổ đã nở, thay cho mã tài nguyên.
const EGG_READY: String = "egg"

var building_id: String
var type_id: String
var height: float = 2.5
var _bubble: Sprite3D
var _label: Label3D
var _scaffold: Node3D
var _footprint: float


func _init(state: BuildingState) -> void:
	building_id = state.id
	type_id = state.type_id
	var def: Catalog.Building = Catalog.p1().building(type_id)
	_footprint = float(def.footprint if def != null else 3)
	position = Vector3(state.x + _footprint / 2, 0, -(state.y + _footprint / 2))


func _ready() -> void:
	MeshKit.box(self, Color("cdb98d"), Vector3(_footprint - 0.2, 0.12, _footprint - 0.2), Vector3.ZERO)
	var model: Node3D = Node3D.new()
	# Mặt tiền quay về phía camera.
	model.rotation_degrees.y = -45.0
	add_child(model)
	_build(model)
	# Ôm sát hình, không chiếm cả ô đất, để không che cú chạm vào rồng phía sau.
	model.add_child(WorldTarget.new(WorldTarget.Kind.BUILDING, building_id, Vector3(_footprint * 0.72, height * 0.8, _footprint * 0.62)))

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
	_label.position.y = height + 0.35
	add_child(_label)

	_bubble = Sprite3D.new()
	_bubble.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	_bubble.no_depth_test = true
	_bubble.fixed_size = true
	_bubble.pixel_size = 0.00034
	_bubble.position.y = height + 1.1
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
				MeshKit.box(_scaffold, Color("c99b5f"), Vector3(side * 2, 0.1, 0.12), place, Vector3(0, turn, 0))


func _build(m: Node3D) -> void:
	match type_id:
		"BLD_001":
			height = 5.2
			_house(m, Vector3(3.3, 1.9, 2.5), TEAL, 1.7)
			MeshKit.box(m, STONE, Vector3(0.5, 1.9, 0.5), Vector3(-1.05, 2.0, -0.3))
			for x: float in [-1.05, 1.05]:
				MeshKit.box(m, TIMBER, Vector3(0.62, 0.16, 0.2), Vector3(x, 0.62, 1.34))
				for i: int in 3:
					MeshKit.ball(m, [Color("e2725b"), Color("f2c14e"), Color("f6efe0")][i] as Color, Vector3.ONE * 0.2, Vector3(x - 0.2 + i * 0.2, 0.86, 1.38))
			MeshKit.cylinder(m, TIMBER, 0.05, 0.05, 1.4, Vector3(0, 3.7, 0.0))
			MeshKit.box(m, Color("e9b44c"), Vector3(0.75, 0.42, 0.04), Vector3(0.4, 4.6, 0.0))
		"BLD_003":
			height = 1.4
			for i: int in 12:
				var angle: float = TAU * i / 12
				MeshKit.cylinder(m, [STRAW, Color("c08f45"), TIMBER][i % 3] as Color, 0.2, 0.2, 0.95,
					Vector3(cos(angle) * 1.02, 0.0, sin(angle) * 1.02), Vector3(90, -rad_to_deg(angle), 0))
			MeshKit.cylinder(m, Color("e9cf8d"), 0.95, 0.95, 0.2, Vector3(0, 0.1, 0))
			for x: float in [-1.1, 1.1]:
				MeshKit.cylinder(m, STONE, 0.24, 0.16, 1.1, Vector3(x, 0, -0.85))
		"BLD_004":
			height = 2.0
			for i: int in 3:
				MeshKit.box(m, SOIL, Vector3(1.9, 0.2, 0.34), Vector3(0.15, 0.1, -0.1 + i * 0.5))
				for k: int in 5:
					MeshKit.ball(m, LEAF, Vector3(0.28, 0.34, 0.28), Vector3(-0.6 + k * 0.38, 0.42, -0.1 + i * 0.5))
					MeshKit.ball(m, Color("d9553f"), Vector3.ONE * 0.13, Vector3(-0.54 + k * 0.38, 0.5, 0.02 + i * 0.5))
			MeshKit.box(m, WALL, Vector3(0.95, 0.85, 0.7), Vector3(-0.6, 0.1, -0.9))
			MeshKit.roof(m, RUST, Vector3(1.25, 0.6, 1.0), Vector3(-0.6, 0.95, -0.9))
		"BLD_005":
			height = 2.2
			_house(m, Vector3(1.5, 0.95, 1.1), Color("a9743f"), 0.75, Vector3(-0.35, 0, -0.45))
			for spot: Vector3 in [Vector3(0.75, 0.3, 0.5), Vector3(0.75, 0.3, 0.86), Vector3(0.75, 0.6, 0.68)]:
				MeshKit.cylinder(m, Color("9a6a40"), 0.17, 0.17, 1.2, spot - Vector3(0, 0.6, 0), Vector3(0, 0, 90))
			MeshKit.cylinder(m, TIMBER, 0.26, 0.24, 0.35, Vector3(-0.65, 0.1, 0.75))
		"BLD_006":
			height = 1.9
			for rock: Vector4 in [Vector4(-0.55, 0.45, -0.4, 1.5), Vector4(0.5, 0.35, -0.55, 1.15), Vector4(-0.1, 0.25, 0.45, 0.8), Vector4(0.8, 0.2, 0.45, 0.6)]:
				MeshKit.ball(m, STONE.darkened(0.06 * rock.w), Vector3(1, 0.95, 1) * rock.w, Vector3(rock.x, rock.y, rock.z))
			MeshKit.box(m, TIMBER, Vector3(0.7, 0.35, 0.45), Vector3(0.35, 0.12, 0.95))
		"BLD_007":
			height = 2.1
			MeshKit.ball(m, Color("a88f6c"), Vector3(2.4, 2.4, 1.9), Vector3(0, 0.35, -0.35))
			MeshKit.box(m, Color("4a3524"), Vector3(0.75, 0.85, 0.5), Vector3(0, 0.1, 0.42))
			for x: float in [-0.45, 0.45]:
				MeshKit.box(m, TIMBER, Vector3(0.16, 1.0, 0.16), Vector3(x, 0.1, 0.7))
			MeshKit.box(m, TIMBER, Vector3(1.2, 0.18, 0.2), Vector3(0, 1.08, 0.7))
			for spot: Vector3 in [Vector3(-0.85, 0.3, 0.75), Vector3(-0.65, 0.22, 1.0), Vector3(0.85, 0.28, 0.85)]:
				MeshKit.ball(m, Color("f2c23f"), Vector3.ONE * 0.36, spot)
		"BLD_008", "BLD_011":
			height = 2.1
			_house(m, Vector3(1.5, 1.0, 1.25), RUST if type_id == "BLD_008" else Color("7f8fb5"), 0.7)
			for spot: Vector3 in [Vector3(-0.95, 0.1, 0.8), Vector3(0.95, 0.1, 0.75)]:
				MeshKit.box(m, Color("c08f55"), Vector3(0.45, 0.42, 0.45), spot)
		"BLD_010":
			height = 2.1
			MeshKit.ball(m, STONE, Vector3(2.0, 0.8, 1.8), Vector3(0, 0.15, 0))
			for shard: Vector4 in [Vector4(0, 0, 0, 1.6), Vector4(-0.5, 0.25, 18, 1.1), Vector4(0.5, 0.2, -20, 1.0)]:
				MeshKit.cylinder(m, Color("8fc7c4"), 0.28, 0.04, shard.w, Vector3(shard.x, 0.2, shard.y), Vector3(0, 0, shard.z))
		_:
			_house(m, Vector3(1.5, 1.0, 1.25), STRAW, 0.7)


func _house(m: Node3D, size: Vector3, tile: Color, roof_height: float, at: Vector3 = Vector3.ZERO) -> void:
	MeshKit.box(m, STONE, Vector3(size.x + 0.12, 0.3, size.z + 0.12), at + Vector3(0, 0.1, 0))
	MeshKit.box(m, WALL, size, at + Vector3(0, 0.35, 0))
	var top: float = size.y + 0.35
	MeshKit.roof(m, tile, Vector3(size.x + 0.55, roof_height, size.z + 0.5), at + Vector3(0, top, 0))
	MeshKit.roof(m, WALL, Vector3(size.x * 0.86, roof_height * 0.72, 0.1), at + Vector3(0, top, size.z / 2 + 0.22))
	for x: float in [-1.0, 1.0]:
		MeshKit.box(m, TIMBER, Vector3(0.13, size.y, 0.1), at + Vector3(x * size.x / 2, 0.35, size.z / 2))
		MeshKit.box(m, Color("6b8f96"), Vector3(size.x * 0.17, size.y * 0.3, 0.06), at + Vector3(x * size.x * 0.32, 0.35 + size.y * 0.42, size.z / 2 + 0.02))
	MeshKit.box(m, TIMBER, Vector3(size.x + 0.1, 0.12, 0.1), at + Vector3(0, top - 0.08, size.z / 2 + 0.02))
	MeshKit.box(m, Color("7a4a2a"), Vector3(size.x * 0.24, size.y * 0.66, 0.1), at + Vector3(0, 0.35, size.z / 2 + 0.03))
