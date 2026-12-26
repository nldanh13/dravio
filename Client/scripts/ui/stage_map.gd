class_name StageMap
extends Control
## Bản đồ hai mươi ải là một quần đảo: mỗi vùng cảnh một đảo, đường cát nối các ải, cầu gỗ nối các đảo.
## Đường đi từ dưới lên, tối đa năm ải một hàng.

const MAX_COLUMNS: int = 5
## Màu đất của từng vùng.
const SOIL: Dictionary[String, Color] = {
	"forest": Color("a9d077"), "shore": Color("f5dfa3"), "cave": Color("c99f7d"), "ridge": Color("c3d0d3"), "ruins": Color("bfe0bb"),
}
## Biển trống ít nhất chừng này tính từ bờ thì mới đậu thuyền.
const HARBOUR: float = 26.0

signal chosen(stage: PveCatalog.Stage)

var _spots: PackedVector2Array = []
var _cell: Vector2
var _reach: float
var _chart: IsleChart = IsleChart.new()


func _init(state: IslandState, selected: PveCatalog.Stage) -> void:
	size_flags_horizontal = Control.SIZE_EXPAND_FILL
	size_flags_vertical = Control.SIZE_EXPAND_FILL
	clip_contents = true
	# Con nội bộ, để thứ tự của các nút ải không đổi.
	add_child(_chart, false, Node.INTERNAL_MODE_FRONT)
	for stage: PveCatalog.Stage in PveCatalog.p1().stages:
		add_child(StageNode.new(stage, state, stage == selected, chosen.emit))
	resized.connect(_layout)


func _enter_tree() -> void:
	_paint.call_deferred()


func _layout() -> void:
	var stages: Array[PveCatalog.Stage] = PveCatalog.p1().stages
	# Thẻ ải có thể chiếm thêm chiều ngang khi tăng cỡ chữ. Giữ đủ diện tích chạm cho từng nút.
	var columns := clampi(floori(size.x / StageNode.SIZE), 1, MAX_COLUMNS)
	var rows := ceili(float(stages.size()) / columns)
	custom_minimum_size.y = rows * StageNode.SIZE
	# Chừa mép trên cho mốc của ải trùm ở hàng cao nhất.
	var top := clampf(size.y - rows * StageNode.SIZE, 0.0, 34.0)
	_cell = Vector2(size.x / columns, (size.y - top) / rows)
	var sway := ((_cell - Vector2.ONE * StageNode.SIZE) * 0.5).clamp(Vector2.ZERO, Vector2(9, 15))
	_spots.clear()
	for i: int in stages.size():
		var row: int = i / columns
		var column: int = i % columns if row % 2 == 0 else columns - 1 - i % columns
		var spot := Vector2((column + 0.5) * _cell.x + cos(i * 2.6) * sway.x, size.y - (row + 0.5) * _cell.y + sin(i * 1.9) * sway.y).round()
		_spots.append(spot)
		(get_child(i) as Control).position = spot - Vector2.ONE * StageNode.SIZE / 2
	_reach = clampf(minf(_cell.x, _cell.y) * 0.4, 32.0, 50.0)
	_paint()
	queue_redraw()


func _paint() -> void:
	if not is_inside_tree() or size.x < 8.0 or size.y < 8.0:
		return
	var legs: PackedVector4Array = []
	var soils: PackedColorArray = []
	var stages: Array[PveCatalog.Stage] = PveCatalog.p1().stages
	for i: int in stages.size():
		# Đường không nối sang đảo kế tiếp; chỗ đó là cầu.
		var last: bool = i + 1 == stages.size() or stages[i + 1].environment != stages[i].environment
		var to: Vector2 = _spots[i] if last else _spots[i + 1]
		legs.append(Vector4(_spots[i].x, _spots[i].y, to.x, to.y))
		soils.append(SOIL.get(stages[i].environment, Palette.GRASS) as Color)
	_chart.paint(size, legs, soils, _reach)


func _draw() -> void:
	if _spots.is_empty():
		return
	var frame: PackedVector2Array = PaintedBox.outline(Rect2(Vector2.ZERO, size), 20)
	var corners: PackedVector2Array = []
	for point: Vector2 in frame:
		corners.append(point / size)
	draw_polygon(frame, [Color.WHITE], corners, _chart.get_texture())
	_boats()
	var stages: Array[PveCatalog.Stage] = PveCatalog.p1().stages
	for i: int in range(1, stages.size()):
		if stages[i].environment != stages[i - 1].environment:
			_bridge(_spots[i - 1], _spots[i])
	# Màn thấp thì các hàng sát nhau, chỉ còn chỗ cho ải.
	if _cell.y >= StageNode.SIZE + 12:
		for i: int in stages.size():
			var place: String = stages[i].environment
			if i + 1 == stages.size() or stages[i + 1].environment != place:
				IsleArt.landmark(self, place, _spots[i] + Vector2(0, -_reach * 0.4), _reach * 0.92)
			elif absf(_spots[i].x - _spots[i + 1].x) > _cell.x * 0.5:
				IsleArt.scatter(self, place, (_spots[i] + _spots[i + 1]) / 2 + Vector2(0, -_reach * 0.42), _reach * 0.66)
	var rim: PackedVector2Array = frame.duplicate()
	rim.append(frame[0])
	draw_polyline(rim, Palette.WOOD, 3.0, true)


## Tối đa hai chiếc thuyền ở nơi biển rộng nhất.
func _boats() -> void:
	var taken: PackedVector2Array = []
	for turn: int in 2:
		var best: Vector2 = Vector2.ZERO
		var room: float = _reach + HARBOUR
		for i: int in 200:
			var at: Vector2 = Vector2((i % 20 + 0.5) / 20, (i / 20 + 0.5) / 10) * (size - Vector2(70, 70)) + Vector2(35, 45)
			var near: float = INF
			for j: int in _spots.size():
				near = minf(near, at.distance_to(_spots[j]))
				if j > 0:
					near = minf(near, at.distance_to(Geometry2D.get_closest_point_to_segment(at, _spots[j - 1], _spots[j])))
			for other: Vector2 in taken:
				near = minf(near, at.distance_to(other) * 0.4)
			if near > room:
				room = near
				best = at
		if best == Vector2.ZERO:
			return
		taken.append(best)
		IsleArt.boat(self, best, 34)


## Cầu gỗ chỉ bắc qua phần nước, hai đầu gác lên cát.
func _bridge(from: Vector2, to: Vector2) -> void:
	var way: Vector2 = (to - from).normalized()
	var start: Vector2 = from + way * _reach * 0.72
	var length: float = maxf(12.0, from.distance_to(to) - _reach * 1.44)
	var side: Vector2 = way.orthogonal() * 10
	draw_line(start + Vector2(0, 5), start + way * length + Vector2(0, 5), Color(Palette.TEXT, 0.18), 22, true)
	draw_line(start, start + way * length, Palette.WOOD_DARK, 21, true)
	for i: int in floori(length / 7.0) + 1:
		var plank: Vector2 = start + way * (i * 7.0)
		draw_line(plank - side, plank + side, Palette.PLANK if i % 2 == 0 else Palette.PLANK.darkened(0.08), 5, true)
	for edge: Vector2 in [side, -side] as Array[Vector2]:
		draw_line(start + edge, start + edge + way * length, Palette.WOOD_DARK, 2.5, true)
		for at: float in [0.0, length] as Array[float]:
			draw_circle(start + edge + way * at, 4.0, Palette.WOOD_DARK, true, -1.0, true)
			draw_circle(start + edge + way * at - Vector2(0, 1), 2.8, Palette.WOOD, true, -1.0, true)
