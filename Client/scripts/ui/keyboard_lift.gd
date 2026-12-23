class_name KeyboardLift
extends Node
## Nâng nút cha lên khi bàn phím ảo che ô đang nhập. Godot không báo khi bàn phím đổi chiều cao nên phải hỏi định kỳ,
## chỉ trong lúc nút cha đang hiện.

const MARGIN: float = 16.0

## Chiều cao bàn phím giả lập (px cửa sổ) cho test trên máy tính.
static var simulated_height: int = 0

var _timer: Timer = Timer.new()


func _ready() -> void:
	_timer.wait_time = 0.1
	_timer.timeout.connect(_fit)
	add_child(_timer)
	_timer.start()


func _fit() -> void:
	var panel: Control = get_parent()
	var field: Control = panel.get_viewport().gui_get_focus_owner()
	var height: int = maxi(DisplayServer.virtual_keyboard_get_height() if DisplayServer.has_feature(DisplayServer.FEATURE_VIRTUAL_KEYBOARD) else 0, simulated_height)
	var target: float = 0.0
	if height > 0 and field is LineEdit and panel.is_ancestor_of(field):
		var view: float = panel.get_viewport_rect().size.y
		var visible_bottom: float = view - height * view / maxf(1.0, DisplayServer.window_get_size().y)
		var field_bottom: float = field.get_global_rect().end.y - panel.offset_top
		target = minf(0.0, visible_bottom - MARGIN - field_bottom)
	if not is_equal_approx(panel.offset_top, target):
		panel.offset_top = target
		panel.offset_bottom = target
