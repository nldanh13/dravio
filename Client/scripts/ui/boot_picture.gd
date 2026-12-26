class_name BootPicture
extends Control
## Tranh đảo phủ kín màn khởi động. Các phần khác đặt theo tọa độ của tranh nên luôn khớp cảnh ở mọi tỉ lệ màn hình.

## Khung tọa độ của tranh, không phải số điểm ảnh của tệp.
const FRAME: Vector2 = Vector2(1497, 672)
const LOGO: Rect2 = Rect2(485, 105, 530, 205)
const SEA: Texture2D = preload("res://assets/skins/wings_v2/boot.sea.jpg")
const LOGO_ART: Texture2D = preload("res://assets/skins/wings_v2/logo.wings.png")

## Tắt khi khung giữa màn đã có logo của nó.
var with_logo: bool = false:
	set(value):
		with_logo = value
		queue_redraw()


func _init() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	clip_contents = true
	resized.connect(queue_redraw)


## Số px màn hình cho một đơn vị của tranh khi tranh phủ kín [param area].
static func zoom(area: Vector2) -> float:
	return maxf(area.x / FRAME.x, area.y / FRAME.y)


## Chỗ của [param part] trong tranh khi tranh phủ kín [param area]. Phần thừa cắt đều hai bên.
static func place(part: Rect2, area: Vector2) -> Rect2:
	var scale_by: float = zoom(area)
	return Rect2((area - FRAME * scale_by) * 0.5 + part.position * scale_by, part.size * scale_by)


func _draw() -> void:
	draw_texture_rect(SEA, place(Rect2(Vector2.ZERO, FRAME), size), false)
	if with_logo:
		draw_texture_rect(LOGO_ART, place(LOGO, size), false)
