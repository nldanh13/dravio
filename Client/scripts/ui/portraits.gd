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

	## UX10 §6. Khi cuộn dọc, ưu tiên hàng gần giữa vùng đang xem.
	## Một chân dung có thể dùng cho nhiều thẻ, kể cả thẻ đã cuộn ra ngoài.
	func distance_to_center() -> float:
		var nearest := INF
		for ref: WeakRef in cards:
			var card := ref.get_ref() as TextureRect
			if card == null or card.is_queued_for_deletion() or not card.is_visible_in_tree():
				continue
			var frame := card.get_viewport_rect()
			var parent := card.get_parent_control()
			while parent != null and frame.has_area():
				if parent.clip_contents:
					frame = frame.intersection(parent.get_global_rect())
				parent = parent.get_parent_control()
			var bounds := card.get_global_rect()
			if frame.intersection(bounds).has_area():
				nearest = minf(nearest, absf(bounds.get_center().y - frame.get_center().y))
		return nearest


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
var _settle := Timer.new()


## Ảnh của [param dragon], tự đổi từ ảnh loài sang ảnh riêng khi chụp xong.
static func image(dragon: DragonState, size: float) -> TextureRect:
	var node: TextureRect = UiKit.image(Art.species(dragon.species_id), size)
	if _is_ready():
		_host._serve(dragon, node)
	return node


## Chỉ thẻ trong vùng cuộn và vài hàng kế bên mới giữ ô trên tấm ảnh chung.
static func set_in_range(dragon: DragonState, card: TextureRect, wanted: bool) -> void:
	if wanted:
		if _is_ready():
			_host._serve(dragon, card)
		return
	card.texture = Art.species(dragon.species_id)
	# Có thể vừa rời hàng trong lúc máy đang chụp. Vẫn giao ảnh cho các thẻ khác cùng hình.
	if is_instance_valid(_host):
		var id := key(dragon)
		var request: Request = _host._waiting.get(id)
		if request != null:
			for ref: WeakRef in request.cards:
				if ref.get_ref() == card:
					request.cards.erase(ref)
					break
			# Giữ yêu cầu đang chụp để thẻ quay lại không đọc ô chưa vẽ xong.
			if request.cards.is_empty() and not request.prepare_if.is_valid() and not _host._cells.has(id):
				_host._waiting.erase(id)


## UX10 §6. Thẻ vẫn lấy ảnh có sẵn ngay. Chỉ hoãn lượt chụp mới đến khi ngừng cuộn 150 ms.
static func wait_for_scroll() -> void:
	if is_instance_valid(_host) and _host.is_inside_tree():
		_host._settle.start(0.15)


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
	_settle.one_shot = true
	add_child(_settle)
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


## Xét lại sau mỗi ảnh vì người chơi có thể đã cuộn sang hàng khác.
func _next_portrait() -> String:
	var closest := ""
	var distance := INF
	var offscreen := ""
	var ahead := ""
	for id: String in _waiting:
		var request := _waiting[id]
		var gap := request.distance_to_center()
		if gap < distance:
			closest = id
			distance = gap
		if not closest.is_empty():
			continue
		if request.has_card():
			if offscreen.is_empty():
				offscreen = id
		elif not request.prepare_if.is_valid():
			return id # Thẻ đã đóng, lấy ra bỏ ngay.
		elif ahead.is_empty():
			ahead = id
	if not closest.is_empty():
		return closest
	return offscreen if not offscreen.is_empty() else ahead


func _work() -> void:
	while not _waiting.is_empty():
		if not _settle.is_stopped():
			await _settle.timeout
			continue
		var id := _next_portrait()
		var request := _waiting[id]
		if request.needed():
			var cell := _free_cell()
			if cell < 0:
				# Mọi ô đều đang dùng. Giữ ảnh loài cho cả phần còn lại, tránh quét lại từng thẻ.
				_waiting.clear()
				break
			_cells[id] = cell
			await _take(request.dragon, cell)
			for ref: WeakRef in request.cards:
				var card := ref.get_ref() as TextureRect
				if card != null and not card.is_queued_for_deletion():
					card.texture = _picture(id)
		_waiting.erase(id)
	_busy = false


func _frame(model: DragonModel) -> void:
	model.rotation_degrees.y = 18
	var head: Vector3 = model.head()
	var reach: float = model.portrait_height()
	# Ở góc 18°, tán sừng khi lớn thêm vươn lên trên và lệch trái so với mắt.
	head += Vector3(-0.2, 0.15, 0.0) * (reach - model.height)
	# Chừa chỗ cho tai và râu chìa ngang mà không đổi cỡ của con rồng trong thế giới.
	head += Vector3(model.face_frame.x, model.face_frame.y, 0)
	reach = maxf(reach, model.face_frame.z)
	_camera.look_at_from_position(head + Vector3(0, 0.12, 1).normalized() * reach * 2.55, head + Vector3(0, reach * 0.02, 0))


func _take(dragon: DragonState, cell: int) -> void:
	_model = DragonModel.new(dragon.species_id, dragon.age, dragon.form, dragon.known_genes)
	_model.still = true
	_shot.add_child(_model)
	_frame(_model)
	_camera.environment.background_color = Palette.PANEL.lerp(Palette.ELEMENTS.get(dragon.element, Palette.PLANK) as Color, 0.3)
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
