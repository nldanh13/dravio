class_name StageMap
extends Control
## Bản đồ hai mươi ải theo đường uốn, năm ải một hàng. Vừa khung nên không cần cuộn.

const COLUMNS: int = 5

signal chosen(stage: PveCatalog.Stage)

var _spots: PackedVector2Array = []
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
	var rows: int = ceili(float(stages.size()) / COLUMNS)
	var cell: Vector2 = Vector2(size.x / COLUMNS, size.y / rows)
	_spots.clear()
	for i: int in stages.size():
		var row: int = i / COLUMNS
		var column: int = i % COLUMNS if row % 2 == 0 else COLUMNS - 1 - i % COLUMNS
		# Đi từ dưới lên, như leo dần lên đảo.
		var spot: Vector2 = Vector2((column + 0.5) * cell.x, size.y - (row + 0.5) * cell.y + sin(i * 1.7) * minf(9.0, cell.y * 0.1))
		_spots.append(spot)
		(get_child(i) as Control).position = spot - Vector2.ONE * StageNode.SIZE / 2
	queue_redraw()


func _draw() -> void:
	if _spots.is_empty():
		return
	var ground: StyleBoxFlat = StyleBoxFlat.new()
	ground.bg_color = Palette.RAISED
	ground.set_corner_radius_all(20)
	draw_style_box(ground, Rect2(Vector2.ZERO, size))
	# Mảng cỏ mềm dưới đường đi.
	for i: int in range(0, _spots.size(), 2):
		draw_circle(_spots[i] + Vector2(14, 10), 58.0 + 10.0 * sin(i), Color(Palette.MOSS, 0.13), true, -1.0, true)
	for i: int in range(1, _spots.size()):
		var open: bool = PveRules.is_unlocked(PveCatalog.p1().stages[i], _state)
		var way: Vector2 = (_spots[i] - _spots[i - 1]).normalized() * 42.0
		draw_dashed_line(_spots[i - 1] + way, _spots[i] - way, Palette.WOOD_DARK if open else Palette.WOOD, 5.0, 11.0, true, true)
