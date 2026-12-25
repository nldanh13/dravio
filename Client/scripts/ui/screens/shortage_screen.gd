class_name ShortageScreen
extends SmallWindow
## Thẻ thiếu tài nguyên mở từ thẻ công trình trên đảo. Tham số `cost`: giá đang cần, Dictionary[String, int].


func _init() -> void:
	super("ui.short.title")


func _draw_body(body: VBoxContainer, _state: IslandState) -> void:
	ShortageView.draw(body, args["cost"] as Dictionary[String, int], {}, Callable())
