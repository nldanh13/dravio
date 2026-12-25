class_name StageMap
extends Control
## Bản đồ hai mươi ải theo đường uốn, tối đa năm ải một hàng.

const MAX_COLUMNS: int = 5

signal chosen(stage: PveCatalog.Stage)

var _spots: PackedVector2Array = []
var _rows: int = 0
var _state: IslandState


func _init(state: IslandState, selected: PveCatalog.Stage) -> void:
	_state = state
	size_flags_horizontal = Control.SIZE_EXPAND_FILL
	size_flags_vertical = Control.SIZE_EXPAND_FILL
	clip_contents = true
	for stage: PveCatalog.Stage in PveCatalog.p1().stages:
		add_child(StageNode.new(stage, state, stage == selected, chosen.emit))
	resized.connect(_layout)


func _layout() -> void:
	var stages: Array[PveCatalog.Stage] = PveCatalog.p1().stages
	# Thẻ ải có thể chiếm thêm chiều ngang khi tăng cỡ chữ. Giữ đủ diện tích chạm cho từng nút.
	var columns := clampi(floori(size.x / StageNode.SIZE), 1, MAX_COLUMNS)
	_rows = ceili(float(stages.size()) / columns)
	custom_minimum_size.y = _rows * StageNode.SIZE
	var cell := Vector2(size.x / columns, size.y / _rows)
	var wave := clampf((cell.y - StageNode.SIZE) * 0.5, 0.0, 9.0)
	_spots.clear()
	for i: int in stages.size():
		var row: int = i / columns
		var column: int = i % columns if row % 2 == 0 else columns - 1 - i % columns
		# Đi từ dưới lên, như leo dần lên đảo.
		var spot := Vector2((column + 0.5) * cell.x, size.y - (row + 0.5) * cell.y + sin(i * 1.7) * wave).round()
		_spots.append(spot)
		(get_child(i) as Control).position = spot - Vector2.ONE * StageNode.SIZE / 2
	queue_redraw()


func _draw() -> void:
	if _spots.is_empty():
		return
	var sea: StyleBoxFlat = StyleBoxFlat.new()
	sea.bg_color = Palette.SEA
	sea.set_corner_radius_all(20)
	draw_style_box(sea, Rect2(Vector2.ZERO, size))
	_land(1.0, Palette.SEA_FOAM)
	_land(0.965, Palette.SAND)
	_land(0.9, Palette.GRASS)
	# Đồi cỏ và lùm cây nằm giữa các hàng ải, không che số.
	var row: float = size.y / _rows
	for i: int in 9:
		var hill: Vector2 = Vector2(size.x * (0.14 + 0.09 * i), size.y * (0.18 + 0.23 * (i * 2 % 4)))
		draw_circle(hill, 34.0 + 9.0 * sin(i * 2.3), Color(Palette.GRASS_DARK, 0.35), true, -1.0, true)
	for i: int in _rows - 1:
		for x: float in [0.3, 0.5, 0.7]:
			_tree(Vector2(size.x * (x + 0.035 * sin(i * 2.1 + x * 9)), row * (i + 1) + 12))
	for i: int in range(1, _spots.size()):
		var open: bool = PveRules.is_unlocked(PveCatalog.p1().stages[i], _state)
		_trail(_spots[i - 1], _spots[i], Palette.TEXT_WOOD if open else Palette.SAND)
	var rim: StyleBoxFlat = StyleBoxFlat.new()
	rim.draw_center = false
	rim.border_color = Palette.WOOD
	rim.set_border_width_all(4)
	rim.set_corner_radius_all(20)
	draw_style_box(rim, Rect2(Vector2.ZERO, size))


## Bờ đảo gợn, gần lấp đầy khung để mọi ải đều nằm trên đất.
func _land(reach: float, color: Color) -> void:
	var shore: PackedVector2Array = []
	for i: int in 96:
		var angle: float = TAU * i / 96
		var way: Vector2 = Vector2(cos(angle), sin(angle))
		var wave: float = 1.0 + 0.018 * sin(angle * 7.0) + 0.012 * sin(angle * 11.0 + 1.0)
		var box: Vector2 = Vector2(signf(way.x) * pow(absf(way.x), 0.36), signf(way.y) * pow(absf(way.y), 0.36))
		shore.append(size / 2 + box * (size / 2 - Vector2(10, 10)) * reach * wave)
	draw_colored_polygon(shore, color)


func _tree(at: Vector2) -> void:
	draw_rect(Rect2(at + Vector2(-3, 0), Vector2(6, 11)), Palette.WOOD_DARK)
	draw_circle(at + Vector2(0, -7), 13, Palette.MOSS, true, -1.0, true)
	draw_circle(at + Vector2(-4, -11), 6, Palette.GRASS_DARK, true, -1.0, true)


## Đường chấm cong giữa hai ải.
func _trail(from: Vector2, to: Vector2, color: Color) -> void:
	var way: Vector2 = to - from
	var bend: Vector2 = way.orthogonal().normalized() * 9.0
	for step: int in 4:
		var t: float = lerpf(0.36, 0.64, step / 3.0) if absf(way.x) > absf(way.y) else lerpf(0.4, 0.6, step / 3.0)
		var dot: Vector2 = from + way * t + bend * sin(t * PI)
		draw_circle(dot + Vector2(0, 2), 5.0, Color(Palette.WOOD_DARK, 0.45), true, -1.0, true)
		draw_circle(dot, 4.5, color, true, -1.0, true)
