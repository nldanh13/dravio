class_name Hint
extends PanelContainer
## Bong bóng tên hiện ngay trên thứ vừa chạm, tự ẩn. Màn cảm ứng không có con trỏ nên tooltip không dùng được.

const SECONDS: float = 1.6
const EDGE: float = 12.0

static var _shown: Hint


static func above(target: Control, text: String) -> void:
	if is_instance_valid(_shown):
		_shown.queue_free()
	_shown = Hint.new()
	_shown.theme_type_variation = "ToastPanel"
	_shown.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_shown.top_level = true
	_shown.z_index = 50
	_shown.add_child(UiKit.label(text, "ToastLabel"))
	# Gắn vào chính ô đó: màn đóng thì bong bóng đi theo.
	target.add_child(_shown)
	_shown.reset_size()
	var place: Rect2 = target.get_global_rect()
	var room: float = target.get_viewport_rect().size.x
	var left: float = place.get_center().x - _shown.size.x / 2
	_shown.global_position = Vector2(clampf(left, EDGE, maxf(EDGE, room - _shown.size.x - EDGE)), maxf(EDGE, place.position.y - _shown.size.y - 8))
	Juice.pop_in(_shown)
	_shown.get_tree().create_timer(SECONDS).timeout.connect(_shown.queue_free)
