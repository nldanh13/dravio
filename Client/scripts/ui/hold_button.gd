class_name HoldButton
extends Button
## Nút cho việc không hoàn tác được: phải giữ đủ lâu mới chạy, nhả sớm thì thôi. Vạch dưới nút chạy dần theo thời gian giữ.

const SECONDS: float = 2.0

var _action: Callable
var _held: float = 0.0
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
	button_down.connect(func() -> void: set_process(true))
	button_up.connect(_reset)
	# Kéo ngón ra ngoài vẫn giữ trạng thái nhấn của Button tới khi nhả.
	mouse_exited.connect(_reset)


func _notification(what: int) -> void:
	if what == NOTIFICATION_APPLICATION_PAUSED or what == NOTIFICATION_APPLICATION_FOCUS_OUT:
		_reset()


func _ready() -> void:
	# Đổi khung hình có thể dời nút khỏi ngón tay mà không phát mouse_exited.
	get_viewport().size_changed.connect(_reset)
	_reset()


func _process(delta: float) -> void:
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
	_held = 0.0
	_line.size = Vector2.ZERO
	set_process(false)
