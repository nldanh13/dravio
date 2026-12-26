class_name Ribbon
extends Control
## Dải ruy băng mang chữ kết quả ở đầu bảng, hai đuôi gập ra sau.

const TAIL: float = 46.0

var _color: Color
var _label: Label


func _init(text: String, color: Color) -> void:
	_color = color
	custom_minimum_size = Vector2(0, 84)
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	_label = UiKit.label(text, "WoodLabel", HORIZONTAL_ALIGNMENT_CENTER)
	_label.add_theme_font_size_override("font_size", 48)
	_label.add_theme_color_override("font_outline_color", color.darkened(0.45))
	UiKit.fill(_label)
	_label.offset_bottom = -14
	add_child(_label)


func _draw() -> void:
	var half: float = maxf(200.0, _label.get_minimum_size().x / 2 + 60.0)
	var mid: float = size.x / 2
	var tall: float = size.y - 14
	for side: float in [-1.0, 1.0]:
		var inner: float = mid + side * (half - 24)
		var outer: float = mid + side * (half + TAIL)
		_fill([inner, 16, outer, 16, outer - side * 22, 16 + tall / 2, outer, 14 + tall, inner, 14 + tall], _color.darkened(0.22))
		_fill([mid + side * half, tall, inner, tall, inner, tall + 14], _color.darkened(0.45))
	draw_rect(Rect2(mid - half, tall, half * 2, 5), Color(_color.darkened(0.6), 0.35))
	var dark: Color = _color.darkened(0.1)
	var light: Color = _color.lightened(0.14)
	draw_polygon([Vector2(mid - half, 0), Vector2(mid + half, 0), Vector2(mid + half, tall), Vector2(mid - half, tall)], [light, light, dark, dark])
	draw_rect(Rect2(mid - half, 6, half * 2, 3), _color.lightened(0.35))
	draw_rect(Rect2(mid - half, tall - 9, half * 2, 3), _color.lightened(0.35))


func _fill(points: PackedFloat32Array, color: Color) -> void:
	var out: PackedVector2Array = []
	for i: int in points.size() / 2:
		out.append(Vector2(points[i * 2], points[i * 2 + 1]))
	draw_colored_polygon(out, color)
