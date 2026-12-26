class_name BuildingView
extends Node3D
## Hình một công trình trên lưới, tên và bong bóng thu hoạch. Gốc đặt giữa đáy ô chiếm.

const FOLDER: String = "res://assets/models/buildings/"
const FALLBACK: String = "BLD_008"
const PROPS: String = "res://assets/models/props/"
## Hàng chờ thu hoạch bày ở góc trước công trình: hình, cỡ.
const GOODS: Dictionary[String, Array] = {
	"BLD_004": ["RipeBerries", 1.1],
	"BLD_005": ["LogPile", 0.8],
	"BLD_006": ["CutStonePile", 0.8],
	"BLD_007": ["GoldMineCart", 0.7],
}
## Đáy trứng trong ổ của model Tổ rồng, theo điểm gắn sk_egg của họa sĩ.
const NEST: Vector3 = Vector3(0.03, 0.3, -0.01)
const EGG_SIZE: float = 0.695
## Trứng lai chưa rõ hệ: vỏ đủ màu.
const EGG_UNKNOWN: String = "mystery"
## Bong bóng báo trứng trong tổ đã nở, thay cho mã tài nguyên.
const EGG_READY: String = "egg"
## Dấu mời nghiên cứu so với bong bóng thu hoạch.
const SIGN_SHARE: float = 0.62
const DONE_RADIUS: float = 0.75
const BURST_TIME: float = 0.6
const SPARKS: int = 8

var building_id: String
var _model: MeshInstance3D
var type_id: String
var height: float = 2.5
var _bubble: Sprite3D
var _plate: Sprite3D
var _shaking: Tween
var target: WorldTarget
var _label: Label3D
## Nửa kích thước dòng chữ và viền, trước khi quy đổi sang điểm ảnh màn hình.
var label_half_size: Vector2
var _scaffold: Node3D
var _egg: MeshInstance3D
## Hàng đang chờ thu hoạch.
var _goods: MeshInstance3D
var _egg_kind: String = ""
var _footprint: float
var _prop: HolidayProp
var _holiday: String = ""
## Dấu ✓ trên đầu công trình vừa xong mà chưa xem.
var _done: Node3D
## Dấu nhỏ trên nóc, như Học viện đang rảnh.
var _sign: Sprite3D
## Viền dưới chân khi thẻ của công trình đang mở.
var _halo: MeshInstance3D


func _init(state: BuildingState) -> void:
	building_id = state.id
	type_id = state.type_id
	var def: Catalog.Building = Catalog.p1().building(type_id)
	_footprint = float(def.footprint if def != null else 3)
	_model = model(type_id)
	place(Vector2i(state.x, state.y), state.rotation)


## Hình của một loại công trình, để riêng khi chọn chỗ xây.
static func model(type: String) -> MeshInstance3D:
	var body: MeshInstance3D = MeshInstance3D.new()
	var path: String = FOLDER + type + ".res"
	body.mesh = load(path if ResourceLoader.exists(path) else FOLDER + FALLBACK + ".res") as Mesh
	# Model nhập từ .glb mang ảnh màu riêng; model nặn bằng code chỉ có màu đỉnh.
	if body.mesh.surface_get_material(0) == null:
		body.material_override = preload("res://assets/models/model.tres")
	return body


## [param turn] là góc xoay của hình; tên và bong bóng luôn quay về camera.
func place(cell: Vector2i, turn: int) -> void:
	_model.basis = DecorView.facing(turn)
	position = Vector3(cell.x + _footprint / 2, 0, -(cell.y + _footprint / 2))


func _ready() -> void:
	add_child(_model)
	height = _model.mesh.get_aabb().end.y
	# Ôm sát hình, không chiếm cả ô đất, để không che cú chạm vào rồng phía sau.
	target = WorldTarget.new(WorldTarget.Kind.BUILDING, building_id, Vector3(_footprint * 0.72, height * 0.8, _footprint * 0.72))
	add_child(target)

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

	_plate = _sprite(1)
	_plate.texture = Art.texture("button.round")
	_bubble = _sprite(2)


## Nhà chính bày một món của ngày lễ ở góc trước; mã rỗng thì cất đi.
func celebrate(holiday: String) -> void:
	if holiday == _holiday:
		return
	_holiday = holiday
	if _prop != null:
		_prop.queue_free()
		_prop = null
	if not holiday.is_empty():
		_prop = HolidayProp.new(holiday)
		_prop.position = Vector3(_footprint * 0.4, 0, _footprint * 0.4)
		add_child(_prop)


func _sprite(priority: int) -> Sprite3D:
	var node: Sprite3D = Sprite3D.new()
	node.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	node.no_depth_test = true
	node.fixed_size = true
	node.position.y = height + 1.3
	node.render_priority = priority
	node.hide()
	add_child(node)
	return node


func set_label(text: String) -> void:
	if _label.text == text:
		return
	_label.text = text
	# Chỉ đo khi tên hoặc trạng thái thay đổi, không đo lại mỗi lần kéo đảo.
	var extent := _label.font.get_string_size(text, HORIZONTAL_ALIGNMENT_LEFT, -1, _label.font_size)
	label_half_size = (extent + Vector2.ONE * _label.outline_size) * (0.5 * _label.pixel_size)


## Chỗ đặt tên trong thế giới.
func label_anchor() -> Vector3:
	return position + _label.position


## Độ lệch đã nhân với kích thước một điểm ảnh của camera, giống như khi xếp bong bóng.
func set_label_visible(on: bool, shift: Vector2 = Vector2.ZERO) -> void:
	var offset := Vector2(shift.x, -shift.y) / _label.pixel_size
	if not _label.offset.is_equal_approx(offset):
		_label.offset = offset
	_label.visible = on and not _bubble.visible


func set_bubble(resource: String) -> void:
	_show_goods(not resource.is_empty())
	if resource.is_empty():
		_bubble.hide()
	elif not _bubble.visible:
		_bubble.texture = Art.hud("dragons") if resource == EGG_READY else Art.resource_icon(resource)
		_bubble.show()
	_plate.visible = _bubble.visible
	if _done != null:
		_done.visible = not _bubble.visible
	_label.visible = not _bubble.visible


func _show_goods(on: bool) -> void:
	if on and _goods == null and GOODS.has(type_id):
		_goods = MeshInstance3D.new()
		_goods.mesh = load(PROPS + (GOODS[type_id][0] as String) + ".res")
		_goods.scale = Vector3.ONE * (GOODS[type_id][1] as float)
		_goods.position = Vector3(_footprint * 0.36, 0, _footprint * 0.4)
		_model.add_child(_goods)
	if _goods != null:
		_goods.visible = on


## Treo dấu nhỏ [param id] trên nóc, mã rỗng thì cất. Dấu không che tên và nhường chỗ cho dấu ✓.
func set_sign(id: String) -> void:
	if id.is_empty():
		if _sign != null:
			_sign.queue_free()
			_sign = null
		return
	if _sign == null:
		_sign = _sprite(1)
		_sign.position.y = height + 2.0
		_sign.texture = Art.sign_of(id)


## Cỡ dấu theo cỡ bong bóng [param side] px; nhìn cả đảo thì cất.
func fit_sign(side: float, unit: float, overview: bool) -> void:
	if _sign != null:
		_sign.visible = not overview and _done == null
		_sign.pixel_size = side * SIGN_SHARE / _sign.texture.get_width() * unit


## Điểm giữa của dấu đang hiện, Vector3.INF nếu không có.
func sign_anchor() -> Vector3:
	return _sign.global_position if _sign != null and _sign.visible else Vector3.INF


## Góc xoay của hình, từ 0 tới dưới 360.
func facing() -> float:
	return roundf(fposmod(-_model.rotation_degrees.y, 360.0))


## Vừa đặt xuống đảo.
func land() -> void:
	var bodies: Array[Node3D] = [_model]
	if _scaffold != null:
		bodies.append(_scaffold)
	IslandFx.land(self, bodies, _footprint)


## Vừa xong khi người chơi đang ở đảo: tia sáng một nhịp, rồi giữ dấu ✓ tới khi được xem (S20 §8).
func finish() -> void:
	if _done == null:
		_done = Node3D.new()
		_done.position.y = height + 2.2
		_done.rotation_degrees = Vector3(IslandCamera.PITCH, IslandCamera.YAW, 0)
		add_child(_done)
		MeshKit.ball(_done, Palette.PANEL, Vector3(DONE_RADIUS * 2, DONE_RADIUS * 2, 0.2), Vector3.ZERO)
		MeshKit.box(_done, Palette.MOSS, Vector3(0.18, 0.46, 0.12), Vector3(-0.27, -0.33, 0.14), Vector3(0, 0, 45))
		MeshKit.box(_done, Palette.MOSS, Vector3(0.18, 0.86, 0.12), Vector3(0.14, -0.41, 0.14), Vector3(0, 0, -40))
	_done.visible = not _bubble.visible
	if _sign != null:
		_sign.hide()
	if Settings.reduced_motion:
		return
	_done.scale = Vector3.ONE * 0.2
	create_tween().tween_property(_done, "scale", Vector3.ONE, BURST_TIME).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
	var burst: Node3D = Node3D.new()
	add_child(burst)
	var tween: Tween = burst.create_tween().set_parallel().set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)
	for i: int in SPARKS:
		var way: Vector3 = Vector3.FORWARD.rotated(Vector3.UP, TAU * i / SPARKS)
		var spark: MeshInstance3D = MeshKit.ball(burst, Palette.HONEY, Vector3.ONE * 0.34, way * _footprint * 0.3 + Vector3(0, height * 0.5, 0))
		spark.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		tween.tween_property(spark, "position", way * _footprint * 0.75 + Vector3(0, height + 1.0, 0), BURST_TIME)
		tween.tween_property(spark, "scale", Vector3.ONE * 0.05, BURST_TIME).set_ease(Tween.EASE_IN)
	tween.chain().tween_callback(burst.queue_free)


## Đĩa ✓ hướng thẳng vào camera, đổi cỡ theo cự ly và hiệu ứng khi vừa xây xong.
func hits_done(camera: Camera3D, screen: Vector2) -> bool:
	if _done == null or not _done.is_visible_in_tree():
		return false
	var center := _done.global_position
	var edge := center + _done.global_basis.x * DONE_RADIUS
	var point := camera.unproject_position(center)
	return point.distance_squared_to(screen) <= point.distance_squared_to(camera.unproject_position(edge))


## Người chơi đã mở thẻ nên cất dấu ✓.
func seen() -> void:
	if _done != null:
		_done.queue_free()
		_done = null


func set_selected(on: bool) -> void:
	if on == (_halo != null):
		return
	if not on:
		_halo.queue_free()
		_halo = null
		return
	var ring: TorusMesh = TorusMesh.new()
	ring.outer_radius = _footprint * 0.76
	ring.inner_radius = ring.outer_radius - 0.16
	ring.rings = 40
	ring.ring_segments = 6
	_halo = MeshKit.add(self, ring, Palette.HONEY, Vector3(0, 0.12, 0))
	_halo.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF


func has_bubble() -> bool:
	return _bubble.visible


## Bong bóng lắc qua lại khi chưa thu được.
func refuse() -> void:
	if Settings.reduced_motion or _shaking != null and _shaking.is_running():
		return
	_shaking = create_tween()
	for turn: float in [0.35, -0.3, 0.2, -0.1, 0.0] as Array[float]:
		_shaking.tween_property(_bubble, "position:x", turn, 0.06)
		_shaking.parallel().tween_property(_plate, "position:x", turn, 0.06)


## Khi kéo đảo giữa lúc lắc, vùng chạm vẫn bám vào tâm lúc đứng yên.
func bubble_anchor() -> Vector3:
	return to_global(Vector3.UP * _bubble.position.y)


## Đặt bong bóng rộng [param side] px, lệch [param shift] px so với chỗ của nó; [param unit] là cỡ một px ở khoảng cách 1.
func fit_bubble(side: float, shift: Vector2, unit: float) -> void:
	for node: Sprite3D in [_plate, _bubble] as Array[Sprite3D]:
		var wide: float = side * (1.0 if node == _plate else 0.6) / node.texture.get_width()
		node.pixel_size = wide * unit
		node.offset = Vector2(shift.x, -shift.y) / wide


func set_building(on: bool) -> void:
	if on == (_scaffold != null):
		return
	if not on:
		_scaffold.queue_free()
		_scaffold = null
		return
	var frame: MeshInstance3D = MeshInstance3D.new()
	frame.mesh = load("%sScaffold_%d.res" % [PROPS, int(_footprint)])
	_scaffold = frame
	add_child(_scaffold)


## Trứng nằm trong ổ khi Tổ rồng đang ấp. [param kind] là hệ của rồng hoặc [constant EGG_UNKNOWN]; rỗng thì cất.
func set_egg(kind: String) -> void:
	if kind == _egg_kind:
		return
	_egg_kind = kind
	if _egg != null:
		_egg.queue_free()
		_egg = null
	if kind.is_empty():
		return
	_egg = MeshInstance3D.new()
	_egg.mesh = egg_mesh(kind)
	_egg.position = NEST
	_egg.scale = Vector3.ONE * EGG_SIZE
	_model.add_child(_egg)


static func egg_mesh(kind: String) -> Mesh:
	return load("%sEgg_%s.res" % [PROPS, kind.capitalize()])
