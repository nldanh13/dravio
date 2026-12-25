class_name ReactionLinks
extends Control
## Dải sáng nối hai ô có thể tạo phản ứng nguyên tố, mang màu hai nguyên tố (EMOTIONAL_REWARD_V1 §3).

const RUN_TIME: float = 0.3
const WIDTH: float = 7.0
const POINTS: int = 20
## Dải uốn sang phải nhiều nhất chừng này khi hai ô cùng một hàng dọc.
const BULGE: float = 34.0

## Mỗi dải: hai ô, hai màu và có phải vừa mở ra không.
class Link extends RefCounted:
	var from: Control
	var to: Control
	var colors: PackedColorArray = []
	var fresh: bool = false

var links: Array[Link] = []
var _run: float = 1.0


func _init() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE


func _ready() -> void:
	# Ô chỉ có chỗ đứng sau khi khung chứa xếp xong.
	for link: Link in links:
		for slot: Control in [link.from, link.to] as Array[Control]:
			if not slot.item_rect_changed.is_connected(queue_redraw):
				slot.item_rect_changed.connect(queue_redraw)
	if Settings.reduced_motion or not links.any(func(link: Link) -> bool: return link.fresh):
		return
	_run = 0.0
	create_tween().tween_method(_advance, 0.0, 1.0, RUN_TIME).set_trans(Tween.TRANS_SINE)


func _advance(at: float) -> void:
	_run = at
	queue_redraw()


func _draw() -> void:
	for link: Link in links:
		var path: PackedVector2Array = _path(link)
		var shown: int = ceili((path.size() - 1) * (_run if link.fresh else 1.0)) + 1
		if shown < 2:
			continue
		var tints: PackedColorArray = []
		for i: int in shown:
			tints.append(link.colors[0].lerp(link.colors[1], float(i) / (path.size() - 1)))
		path = path.slice(0, shown)
		draw_polyline(path, Color(1, 1, 1, 0.85), WIDTH + 5.0, true)
		draw_polyline_colors(path, tints, WIDTH, true)
		if link.fresh and _run < 1.0:
			draw_circle(path[-1], WIDTH * 1.6, Color.WHITE)


func _path(link: Link) -> PackedVector2Array:
	var here: Transform2D = get_global_transform().affine_inverse()
	var a: Rect2 = here * link.from.get_global_rect()
	var b: Rect2 = here * link.to.get_global_rect()
	var out: PackedVector2Array = []
	var same: bool = absf(a.get_center().x - b.get_center().x) < 1.0
	var left: bool = a.get_center().x < b.get_center().x
	var start: Vector2 = Vector2(a.end.x if same or left else a.position.x, a.get_center().y)
	var end: Vector2 = Vector2(b.end.x if same or not left else b.position.x, b.get_center().y)
	var bend: Vector2 = Vector2(BULGE if same else 0.0, 0)
	for i: int in POINTS + 1:
		var at: float = float(i) / POINTS
		out.append(start.lerp(end, at) + bend * sin(PI * at))
	return out
