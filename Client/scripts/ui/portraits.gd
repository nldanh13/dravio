class_name Portraits
extends Node
## Ảnh nhỏ của từng con rồng, chụp từ model 3D theo loài, tuổi, hình tiến hóa và gen đã biết (UX10 §6).
## Một camera chụp lần lượt, mỗi ảnh nằm trong một ô của tấm ảnh chung trên GPU nên không phải đọc ngược về CPU.
## Trong lúc chờ, hoặc khi hết ô, thẻ hiện ảnh chung của loài.

const CELL: int = 200
const SIDE: int = 10
## Số rồng chụp sẵn khi vào đảo.
const AHEAD: int = 20

## Nhiều thẻ và đảo có thể cùng cần một ảnh. Thẻ vẫn được nhận ảnh
## khi đảo đã đóng, kể cả khi đăng ký trong lúc camera đang chụp.
class Request:
	var dragon: DragonState
	var cards: Array[WeakRef] = []
	var prepare_if: Callable

	func needed() -> bool:
		return has_card() or (prepare_if.is_valid() and prepare_if.call())

	func has_card() -> bool:
		for ref: WeakRef in cards:
			var card := ref.get_ref() as TextureRect
			if card != null and not card.is_queued_for_deletion():
				return true
		return false


static var _host: Portraits

var _shot: SubViewport = SubViewport.new()
var _camera: Camera3D = Camera3D.new()
var _sheet: SubViewport = SubViewport.new()
var _stamp: TextureRect = TextureRect.new()
var _model: DragonModel
## Ô của từng ảnh đã chụp.
var _cells: Dictionary[String, int] = {}
## Ảnh cắt đang được thẻ nào đó giữ thì ô ấy chưa dùng lại được.
var _pictures: Dictionary[String, WeakRef] = {}
var _waiting: Dictionary[String, Request] = {}
var _busy: bool = false


## Ảnh của [param dragon], tự đổi từ ảnh loài sang ảnh riêng khi chụp xong.
static func image(dragon: DragonState, size: float) -> TextureRect:
	var node: TextureRect = UiKit.image(Art.species(dragon.species_id), size)
	if _is_ready():
		_host._serve(dragon, node)
	return node


## Chụp sẵn lúc rảnh để mở danh sách ra là thấy đúng ảnh ngay.
static func prepare(dragons: Array[DragonState], prepare_if: Callable) -> void:
	if _is_ready():
		for dragon: DragonState in dragons.slice(0, AHEAD):
			_host._serve(dragon, null, prepare_if)


static func _is_ready() -> bool:
	if DisplayServer.get_name() == "headless":
		return false
	if not is_instance_valid(_host):
		_host = Portraits.new()
		(Engine.get_main_loop() as SceneTree).root.add_child.call_deferred(_host)
	return true


static func key(dragon: DragonState) -> String:
	return "%s|%d|%s|%s" % [dragon.species_id, dragon.age, dragon.form, GeneLook.key(dragon.known_genes)]


func _init() -> void:
	_shot.size = Vector2i.ONE * CELL
	_shot.own_world_3d = true
	_shot.render_target_update_mode = SubViewport.UPDATE_DISABLED
	_shot.msaa_3d = Viewport.MSAA_DISABLED if Gpu.is_software() else Viewport.MSAA_4X
	add_child(_shot)
	var sun: DirectionalLight3D = DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-45, 25, 0)
	sun.light_energy = 0.7
	_shot.add_child(sun)
	_camera.fov = 20
	_camera.environment = Environment.new()
	_camera.environment.background_mode = Environment.BG_COLOR
	_camera.environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	_camera.environment.ambient_light_color = Color.WHITE
	_camera.environment.ambient_light_energy = 0.55
	_shot.add_child(_camera)
	_sheet.size = Vector2i.ONE * CELL * SIDE
	_sheet.disable_3d = true
	_sheet.render_target_clear_mode = SubViewport.CLEAR_MODE_ONCE
	_sheet.render_target_update_mode = SubViewport.UPDATE_DISABLED
	add_child(_sheet)
	_stamp.size = Vector2.ONE * CELL
	_stamp.texture = _shot.get_texture()
	_sheet.add_child(_stamp)


func _serve(dragon: DragonState, node: TextureRect, prepare_if: Callable = Callable()) -> void:
	var id: String = key(dragon)
	if _cells.has(id) and not _waiting.has(id):
		if node != null:
			node.texture = _picture(id)
		return
	var request: Request = _waiting.get_or_add(id, Request.new())
	request.dragon = dragon
	if node != null:
		request.cards.append(weakref(node))
	else:
		request.prepare_if = prepare_if
	if not _busy:
		_busy = true
		_work.call_deferred()


## Thẻ đang chờ ảnh đi trước lượt chụp sẵn của đảo. Giữ thứ tự trong mỗi nhóm.
func _next_portrait() -> String:
	var first := ""
	for id: String in _waiting:
		var request := _waiting[id]
		# Yêu cầu chỉ từ thẻ đã đóng cũng được lấy ra ngay để bỏ qua.
		if not request.prepare_if.is_valid() or request.has_card():
			return id
		if first.is_empty():
			first = id
	return first


func _work() -> void:
	while not _waiting.is_empty():
		var id := _next_portrait()
		var request := _waiting[id]
		var cell := _free_cell() if request.needed() else -1
		if cell >= 0:
			_cells[id] = cell
			await _take(request.dragon, cell)
			for ref: WeakRef in request.cards:
				var card := ref.get_ref() as TextureRect
				if card != null and not card.is_queued_for_deletion():
					card.texture = _picture(id)
		_waiting.erase(id)
	_busy = false


func _take(dragon: DragonState, cell: int) -> void:
	_model = DragonModel.new(dragon.species_id, dragon.age, dragon.form, dragon.known_genes)
	_model.still = true
	_model.rotation_degrees.y = 18
	_shot.add_child(_model)
	var head: Vector3 = _model.head()
	var reach: float = _model.height
	_camera.environment.background_color = Palette.PANEL.lerp(Palette.ELEMENTS.get(dragon.element, Palette.PLANK) as Color, 0.3)
	_camera.look_at_from_position(head + Vector3(0, 0.12, 1).normalized() * reach * 2.55, head + Vector3(0, reach * 0.02, 0))
	# Vị trí máy quay chỉ tới bộ vẽ ở đầu khung sau; chụp ngay thì được ảnh từ chỗ cũ.
	await get_tree().process_frame
	_shot.render_target_update_mode = SubViewport.UPDATE_ONCE
	await RenderingServer.frame_post_draw
	_stamp.position = Vector2(cell % SIDE, cell / SIDE) * CELL
	_sheet.render_target_update_mode = SubViewport.UPDATE_ONCE
	await RenderingServer.frame_post_draw
	_model.free()


func _picture(id: String) -> AtlasTexture:
	var kept: AtlasTexture = _pictures[id].get_ref() if _pictures.has(id) else null
	if kept == null:
		kept = AtlasTexture.new()
		kept.atlas = _sheet.get_texture()
		kept.region = Rect2(Vector2(_cells[id] % SIDE, _cells[id] / SIDE) * CELL, Vector2.ONE * CELL)
		_pictures[id] = weakref(kept)
	return kept


## Ô còn trống, hoặc ô của ảnh cũ nhất không còn ai xem; -1 khi mọi ô đều đang hiện.
func _free_cell() -> int:
	if _cells.size() < SIDE * SIDE:
		return _cells.size()
	for id: String in _cells:
		if not _waiting.has(id) and (not _pictures.has(id) or _pictures[id].get_ref() == null):
			var cell: int = _cells[id]
			_cells.erase(id)
			_pictures.erase(id)
			return cell
	return -1
