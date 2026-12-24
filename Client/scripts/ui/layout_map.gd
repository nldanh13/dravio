class_name LayoutMap
extends Control
## Bản đồ nhỏ của một bố cục: đất, đường, trang trí và hình từng công trình. Khung thu vào phần đảo đã có đồ.

## Khung hẹp nhất, tính theo ô, để đảo mới không bị phóng quá to.
const LEAST: int = 18
const MARGIN: int = 2

## Chạm vào một ô, chỉ khi bản đồ đang dùng để sửa.
signal tapped(cell: Vector2i)
## Vuốt xong một nét khi [member brush] bật; chạm một cái là nét một ô.
signal stroked(cells: Array[Vector2i])

var brush: bool = false
var _stroke: Array[Vector2i] = []

var _plan: LayoutRules.Plan
## Công trình đang chọn và các chướng ngại, chỉ khi đang sửa.
var _chosen: String = ""
var _rocks: Array[Rect2i] = []
var _area: Rect2i
## Giữ hình ở đây, vì lệnh vẽ không tự giữ.
var _pictures: Dictionary[String, Texture2D] = {}
## Hình trang trí, chỉ khi đang sửa; bản đồ nhỏ thì một chấm là đủ.
var _icons: Dictionary[String, Texture2D] = {}
var _spots: Dictionary[String, Rect2i] = {}


## [param plan] null thì chỉ vẽ mảnh đất trống.
func _init(plan: LayoutRules.Plan, state: IslandState, side: float) -> void:
	_plan = plan
	_area = LandRules.area(state)
	custom_minimum_size = Vector2.ONE * side
	size_flags_vertical = Control.SIZE_SHRINK_CENTER
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	clip_contents = true
	if plan == null:
		return
	for id: String in plan.buildings:
		var building: BuildingState = state.building(id)
		if building != null:
			_pictures[id] = Art.building(building.type_id)
			_spots[id] = Rect2i(plan.buildings[id], Vector2i.ONE * Catalog.p1().building(building.type_id).footprint)
	_area = _frame()


## Bản đồ để sửa: hiện cả phần đất đã mở, đá và cây, và nhận chạm.
func editable(state: IslandState, chosen: String) -> LayoutMap:
	_area = LandRules.area(state)
	_chosen = chosen
	for obstacle: ObstacleState in state.wild.values():
		_rocks.append(ObstacleRules.footprint(obstacle))
	for type_id: String in _plan.decor.values():
		_icons[type_id] = DecorModel.icon(type_id)
	mouse_filter = Control.MOUSE_FILTER_STOP
	add_to_group(UiKit.KEEPS_DRAGS)
	return self


func _gui_input(event: InputEvent) -> void:
	if brush:
		_paint(event as InputEventMouse)
		return
	var press: InputEventMouseButton = event as InputEventMouseButton
	if press != null and press.button_index == MOUSE_BUTTON_LEFT and not press.pressed and Rect2(Vector2.ZERO, size).has_point(press.position):
		tapped.emit(cell_at(press.position))


func _paint(event: InputEventMouse) -> void:
	if event == null:
		return
	var press: InputEventMouseButton = event as InputEventMouseButton
	var cell: Vector2i = cell_at(event.position)
	if press != null and press.button_index == MOUSE_BUTTON_LEFT and press.pressed:
		_stroke = [cell]
	elif press != null and press.button_index == MOUSE_BUTTON_LEFT and not _stroke.is_empty():
		stroked.emit(_stroke)
		_stroke = []
	elif press == null and not _stroke.is_empty() and cell != _stroke[-1]:
		for step: Vector2i in RoadRules.line(_stroke[-1], cell):
			if not _stroke.has(step):
				_stroke.append(step)
	queue_redraw()


func cell_at(at: Vector2) -> Vector2i:
	return _area.position + Vector2i(((at - Vector2.ONE * _edge()) / _unit()).floor())


## Giữa hình của một công trình, tính theo tọa độ của bản đồ.
func spot_of(id: String) -> Vector2:
	return _place(_spots[id]).get_center()


## Hình vuông nhỏ nhất chứa mọi công trình và trang trí, chừa lề.
func _frame() -> Rect2i:
	if _spots.is_empty():
		return _area
	var out: Rect2i = _spots.values()[0]
	for spot: Rect2i in _spots.values():
		out = out.merge(spot)
	for cell: Vector2i in _plan.decor:
		out = out.merge(Rect2i(cell, Vector2i.ONE * Catalog.p1().decoration(_plan.decor[cell]).size))
	out = out.grow(MARGIN)
	var side: int = maxi(LEAST, maxi(out.size.x, out.size.y))
	return Rect2i(out.position - (Vector2i.ONE * side - out.size) / 2, Vector2i.ONE * side)


func _draw() -> void:
	var shore: StyleBoxFlat = StyleBoxFlat.new()
	shore.bg_color = Palette.GRASS if _plan != null else Palette.GRASS.lerp(Palette.PANEL, 0.6)
	shore.border_color = Palette.SAND
	shore.set_border_width_all(roundi(size.x * 0.04))
	shore.set_corner_radius_all(roundi(size.x * 0.12))
	draw_style_box(shore, Rect2(Vector2.ZERO, size))
	if _plan == null:
		return
	for cell: Vector2i in _plan.roads:
		draw_rect(_place(Rect2i(cell, Vector2i.ONE)).grow(0.3), Palette.SAND)
	for cell: Vector2i in _plan.decor:
		var spot: Rect2 = _place(Rect2i(cell, Vector2i.ONE * Catalog.p1().decoration(_plan.decor[cell]).size))
		if _icons.has(_plan.decor[cell]):
			draw_texture_rect(_icons[_plan.decor[cell]], spot.grow(spot.size.x * 0.25), false)
		else:
			draw_circle(spot.get_center(), maxf(2.0, spot.size.x * 0.45), Palette.MOSS, true, -1.0, true)
	for rock: Rect2i in _rocks:
		var spot: Rect2 = _place(rock)
		draw_circle(spot.get_center(), spot.size.x * 0.45, Palette.TEXT_FAINT.lightened(0.35), true, -1.0, true)
	if _spots.has(_chosen):
		draw_rect(_place(_spots[_chosen]).grow(3.0), Palette.HONEY)
	for cell: Vector2i in _stroke:
		draw_rect(_place(Rect2i(cell, Vector2i.ONE)), Color(Palette.HONEY, 0.7))
	var ids: Array = _spots.keys()
	ids.sort_custom(func(a: String, b: String) -> bool: return _spots[a].end.y < _spots[b].end.y)
	for id: String in ids:
		var spot: Rect2 = _place(_spots[id])
		draw_texture_rect(_pictures[id], spot.grow(spot.size.x * 0.2), false)
	# Viền vẽ sau cùng để che phần đường chạy ra ngoài khung.
	shore.draw_center = false
	draw_style_box(shore, Rect2(Vector2.ZERO, size))


func _place(cells: Rect2i) -> Rect2:
	return Rect2(Vector2(cells.position - _area.position) * _unit() + Vector2.ONE * _edge(), Vector2(cells.size) * _unit())


func _edge() -> float:
	return size.x * 0.05


## Bề rộng một ô trên màn hình.
func _unit() -> float:
	return (size.x - _edge() * 2.0) / _area.size.x
