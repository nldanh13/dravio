class_name SafeArea
extends Control
## Co HUD vào vùng an toàn của máy có tai thỏ hoặc góc bo.


## Lề trái giả lập cho lượt kiểm giao diện trên máy tính.
static var simulated_left: float = 0.0


func _ready() -> void:
	get_viewport().size_changed.connect(_fit)
	_fit()


func _fit() -> void:
	if not OS.has_feature("mobile"):
		offset_left = simulated_left
		return
	var window: Vector2 = Vector2(DisplayServer.window_get_size())
	var safe: Rect2 = Rect2(DisplayServer.get_display_safe_area())
	if window.x <= 0 or window.y <= 0 or not safe.has_area():
		return
	var ratio: Vector2 = get_viewport_rect().size / window
	offset_left = maxf(0, safe.position.x * ratio.x)
	offset_top = maxf(0, safe.position.y * ratio.y)
	offset_right = -maxf(0, (window.x - safe.end.x) * ratio.x)
	offset_bottom = -maxf(0, (window.y - safe.end.y) * ratio.y)
