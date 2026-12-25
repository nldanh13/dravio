class_name ShortageScreen
extends SmallWindow
## Thẻ thiếu tài nguyên mở từ thẻ công trình trên đảo. Tham số `cost`: giá đang cần, Dictionary[String, int].


func _init() -> void:
	super("ui.short.title")


func _draw_body(body: VBoxContainer, _state: IslandState) -> void:
	# Mở rộng đảo có thể thiếu cả bốn tài nguyên, mỗi loại lại có nhiều nơi kiếm.
	_fit.scroll_at_normal_size = true
	ShortageView.draw(body, args["cost"] as Dictionary[String, int], {}, Callable())
