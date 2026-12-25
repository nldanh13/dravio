class_name HoldButton
extends Button
## Nút cho việc không hoàn tác được: phải giữ đủ lâu mới chạy, nhả sớm thì thôi. Vạch dưới nút chạy dần theo thời gian giữ.

const SECONDS: float = 2.0

var _action: Callable
var _held: float = 0.0
var _pointer := Vector2.INF
var _line: ColorRect


func _init(caption: String, action: Callable) -> void:
	text = caption
	_action = action
	custom_minimum_size.y = 64
	action_mode = BaseButton.ACTION_MODE_BUTTON_PRESS
	_line = ColorRect.new()
	_line.color = Palette.HEALTH
	_line.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(_line)
	gui_input.connect(_track_pointer)
	button_down.connect(func() -> void: set_process(true))
	button_up.connect(_reset)
	# Kéo ngón ra ngoài vẫn giữ trạng thái nhấn của Button tới khi nhả.
	mouse_exited.connect(_reset)


func _notification(what: int) -> void:
	if what in [NOTIFICATION_APPLICATION_PAUSED, NOTIFICATION_APPLICATION_FOCUS_OUT, NOTIFICATION_SCROLL_BEGIN]:
		_reset()
	elif what == NOTIFICATION_TRANSFORM_CHANGED and _outside():
		_reset()


func _ready() -> void:
	# Bố cục có thể dời nút khỏi ngón đang giữ mà không phát mouse_exited.
	set_notify_transform(true)
	get_viewport().size_changed.connect(_reset)
	_reset()


## Dùng vị trí từ sự kiện, vì chuột mô phỏng bằng cảm ứng có thể khác con trỏ hệ thống.
func _track_pointer(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
		# Khi cuộn, Button có thể thiếu cả tín hiệu nhả lẫn tín hiệu nhấn lần kế.
		_reset()
		if event.pressed and not event.canceled and not disabled:
			_pointer = get_global_transform_with_canvas() * event.position
			set_process(true)
	elif event is InputEventMouseMotion and _pointer != Vector2.INF and event.button_mask & MOUSE_BUTTON_MASK_LEFT:
		_pointer = get_global_transform_with_canvas() * event.position


func _outside() -> bool:
	if _pointer == Vector2.INF:
		return false
	var area := get_global_transform_with_canvas() * Rect2(Vector2.ZERO, size)
	return not area.has_point(_pointer)


func _process(delta: float) -> void:
	# Lượt đếm cuối có thể đến trước thông báo đổi vị trí của nút cha.
	if not button_pressed or _outside():
		_reset()
		return
	_held += delta
	_line.position = Vector2(14, size.y - 14)
	_line.size = Vector2((size.x - 28) * minf(1.0, _held / SECONDS), 6)
	if _held >= SECONDS:
		_reset()
		# Màn đã đóng bằng queue_free vẫn nhận được lượt xử lý cuối khung.
		var node: Node = self
		while node != null:
			if node.is_queued_for_deletion():
				return
			node = node.get_parent()
		_action.call()


func _reset() -> void:
	_pointer = Vector2.INF
	_held = 0.0
	_line.size = Vector2.ZERO
	set_process(false)
