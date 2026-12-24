class_name LayoutMap
extends Control
## Bản đồ nhỏ của một bố cục: đất, đường, trang trí và hình từng công trình. Khung thu vào phần đảo đã có đồ.

## Khung hẹp nhất, tính theo ô, để đảo mới không bị phóng quá to.
const LEAST: int = 18
const MARGIN: int = 2

var _plan: LayoutRules.Plan
var _area: Rect2i
## Giữ hình ở đây, vì lệnh vẽ không tự giữ.
var _pictures: Dictionary[String, Texture2D] = {}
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
		draw_circle(spot.get_center(), maxf(2.0, spot.size.x * 0.45), Palette.MOSS, true, -1.0, true)
	var ids: Array = _spots.keys()
	ids.sort_custom(func(a: String, b: String) -> bool: return _spots[a].end.y < _spots[b].end.y)
	for id: String in ids:
		var spot: Rect2 = _place(_spots[id])
		draw_texture_rect(_pictures[id], spot.grow(spot.size.x * 0.2), false)
	# Viền vẽ sau cùng để che phần đường chạy ra ngoài khung.
	shore.draw_center = false
	draw_style_box(shore, Rect2(Vector2.ZERO, size))


func _place(cells: Rect2i) -> Rect2:
	var edge: float = size.x * 0.05
	var unit: float = (size.x - edge * 2.0) / _area.size.x
	return Rect2(Vector2(cells.position - _area.position) * unit + Vector2.ONE * edge, Vector2(cells.size) * unit)
