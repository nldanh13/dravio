class_name BootBar
extends Control
## Thanh tải của màn khởi động: khung gỗ dây leo, phần xanh đã xong và quả trứng có cánh ở đầu phần xanh.
## Kích thước tính theo [BootPicture], [member unit] là số px cho một đơn vị của tranh.

const LENGTH: float = 662.5
const HEIGHT: float = 69.0
## Lòng thanh trong khung.
const INNER: Rect2 = Rect2(38.25, 21, 585.75, 25)
const EGG: Vector2 = Vector2(68, 48.5)
## Tâm quả trứng trong ảnh, vì hai cánh không cân.
const EGG_HEART: Vector2 = Vector2(30.5, 26)
## Trứng dừng cách hai đầu lòng thanh chừng này để không trùm lên khung.
const EGG_INSET: float = 14.0
## Ảnh lưu lớn gấp đôi tranh.
const DENSITY: float = 2.0
const CATCH_UP: float = 7.0
const BOB: float = 1.6
const ART: String = "res://assets/skins/wings_v2/boot."
const LEFT: Texture2D = preload(ART + "bar.left.png")
const MIDDLE: Texture2D = preload(ART + "bar.mid.png")
const RIGHT: Texture2D = preload(ART + "bar.right.png")
const TRACK: Texture2D = preload(ART + "bar.track.png")
const FILL: Texture2D = preload(ART + "bar.fill.png")
const EGG_ART: Texture2D = preload(ART + "egg.png")

var unit: float = 1.0:
	set(value):
		unit = value
		custom_minimum_size = Vector2(LENGTH, HEIGHT) * unit
		queue_redraw()
## Phần đã xong thật. Hình đuổi theo số này, không bao giờ vượt.
var share: float = 0.0

var _shown: float = 0.0
var _age: float = 0.0


func _init() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	unit = 1.0


func _process(delta: float) -> void:
	if Settings.reduced_motion:
		if _shown != share:
			_shown = share
			queue_redraw()
		return
	_age += delta
	_shown = lerpf(_shown, share, 1.0 - exp(-CATCH_UP * delta))
	queue_redraw()


func _draw() -> void:
	draw_set_transform(Vector2.ZERO, 0.0, Vector2.ONE * unit)
	_caps(TRACK, INNER, TRACK.get_width() * 0.5 - 1.0, true)
	var tip: float = INNER.position.x + lerpf(EGG_INSET, INNER.size.x - EGG_INSET, _shown)
	_caps(FILL, Rect2(INNER.position, Vector2(tip - INNER.position.x, INNER.size.y)), FILL.get_width() - 4.0, false)
	var left: float = LEFT.get_width() / DENSITY
	var right: float = RIGHT.get_width() / DENSITY
	draw_texture_rect(MIDDLE, Rect2(left, 0, LENGTH - left - right, HEIGHT), false)
	draw_texture_rect(LEFT, Rect2(0, 0, left, HEIGHT), false)
	draw_texture_rect(RIGHT, Rect2(LENGTH - right, 0, right, HEIGHT), false)
	var heart: Vector2 = Vector2(tip, INNER.get_center().y + sin(_age * 2.6) * BOB)
	for ring: int in 5:
		draw_circle(heart, 30.0 - ring * 3.0, Color(1, 0.88, 0.45, 0.09), true, -1.0, true)
	draw_texture_rect(EGG_ART, Rect2(heart - EGG_HEART, EGG), false)


## Vẽ [param art] vào [param area]: giữ nguyên đầu bo rộng [param cap] điểm ảnh, kéo dài phần giữa.
func _caps(art: Texture2D, area: Rect2, cap: float, both: bool) -> void:
	var tall: float = art.get_height()
	var end: float = minf(cap / DENSITY, area.size.x)
	var tail: float = end if both else 0.0
	draw_texture_rect_region(art, Rect2(area.position, Vector2(end, area.size.y)), Rect2(0, 0, end * DENSITY, tall))
	draw_texture_rect_region(art, Rect2(area.position.x + end, area.position.y, area.size.x - end - tail, area.size.y), Rect2(cap, 0, 2, tall))
	if both:
		draw_texture_rect_region(art, Rect2(area.end.x - tail, area.position.y, tail, area.size.y), Rect2(art.get_width() - cap, 0, cap, tall))
