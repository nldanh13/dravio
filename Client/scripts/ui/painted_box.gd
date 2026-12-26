class_name PaintedBox
extends StyleBox
## Nền bo góc có chiều sâu: mặt chuyển sắc nhẹ, vệt sáng ở mép trên, chân dày ở dưới và bóng đổ.
## Vẽ bằng nét nên sắc ở mọi độ phân giải. Hình dáng cụ thể nằm trong tools/build_theme.gd.

const CORNER_STEPS: int = 8

@export var top: Color = Color.WHITE
@export var bottom: Color = Color.WHITE
## Màu của viền và của chân nút.
@export var edge: Color = Color.TRANSPARENT
@export var line: int = 0
@export var foot: int = 0
## Vệt sáng ở mép trên của mặt.
@export var rim: Color = Color.TRANSPARENT
@export var radius: int = 20
@export var shade: Color = Color.TRANSPARENT
@export var shade_size: int = 0
@export var shade_drop: float = 0.0
## Mặt hạ xuống khi nhấn.
@export var sink: int = 0
## Tràn ra ngoài khung: trái, trên, phải, dưới.
@export var spread: Vector4 = Vector4.ZERO
## Góc dưới vuông, cho thanh tiêu đề nằm sát nội dung.
@export var flat_base: bool = false
@export var grain: Texture2D
## Hộp nằm lọt bên trong, như mặt giấy trong khung gỗ.
@export var inlay: PaintedBox
@export var inlay_margin: Vector4 = Vector4.ZERO

var _shape: StyleBoxFlat


func _draw(item: RID, rect: Rect2) -> void:
	var box: Rect2 = rect.grow_individual(spread.x, spread.y, spread.z, spread.w)
	box = box.grow_individual(0, -sink, 0, 0)
	if box.size.x <= 0.0 or box.size.y <= 0.0:
		return
	var face: Rect2 = box.grow_individual(-line, -line, -line, -maxi(line, foot))
	var inner: float = maxf(0.0, radius - line)
	if edge.a > 0.0 and (line > 0 or foot > 0) or shade_size > 0:
		_lay(item, box, edge if edge.a > 0.0 else bottom, radius, true)
	# Lớp phẳng lo mép mịn, lớp chuyển sắc phủ lên phần ruột.
	_lay(item, face, top.lerp(bottom, 0.5), inner, false)
	var body: Rect2 = face.grow(-0.5)
	if top != bottom or grain != null:
		_wash(item, body, maxf(0.0, inner - 0.5))
	if rim.a > 0.0:
		_shine(item, face, inner)
	if inlay != null:
		inlay._draw(item, box.grow_individual(-inlay_margin.x, -inlay_margin.y, -inlay_margin.z, -inlay_margin.w))


## Cùng hình dáng với màu khác, cho ruột thanh chỉ số.
func dyed(color: Color) -> PaintedBox:
	var out: PaintedBox = duplicate()
	out.top = color.lightened(0.24)
	out.bottom = color.darkened(0.06)
	return out


## Viên phẳng một màu cùng cỡ, cho chế độ tương phản cao.
func plain() -> StyleBoxFlat:
	var out: StyleBoxFlat = StyleBoxFlat.new()
	out.bg_color = inlay.top if inlay != null else top.lerp(bottom, 0.5)
	out.border_color = edge
	if inlay != null:
		out.border_color = bottom
		out.border_width_left = int(inlay_margin.x)
		out.border_width_top = int(inlay_margin.y)
		out.border_width_right = int(inlay_margin.z)
		out.border_width_bottom = int(inlay_margin.w)
	else:
		out.set_border_width_all(line)
		out.border_width_bottom = maxi(line, foot)
	out.set_corner_radius_all(radius)
	if flat_base:
		out.corner_radius_bottom_left = 0
		out.corner_radius_bottom_right = 0
	out.expand_margin_left = spread.x
	out.expand_margin_top = spread.y - sink
	out.expand_margin_right = spread.z
	out.expand_margin_bottom = spread.w
	for side: Side in [SIDE_LEFT, SIDE_TOP, SIDE_RIGHT, SIDE_BOTTOM]:
		out.set_content_margin(side, get_content_margin(side))
	return out


func _lay(item: RID, rect: Rect2, color: Color, round_by: float, shadow: bool) -> void:
	if _shape == null:
		_shape = StyleBoxFlat.new()
	_shape.bg_color = color
	_shape.draw_center = true
	_shape.set_border_width_all(0)
	_round(_shape, round_by)
	_shape.shadow_size = shade_size if shadow else 0
	_shape.shadow_color = shade
	_shape.shadow_offset = Vector2(0, shade_drop)
	_shape.draw(item, rect)


func _shine(item: RID, face: Rect2, round_by: float) -> void:
	_shape.draw_center = false
	_shape.shadow_size = 0
	_shape.border_color = rim
	_shape.set_border_width_all(0)
	_shape.border_width_top = 2
	_round(_shape, round_by)
	_shape.draw(item, face)


func _round(box: StyleBoxFlat, by: float) -> void:
	box.set_corner_radius_all(int(by))
	if flat_base:
		box.corner_radius_bottom_left = 0
		box.corner_radius_bottom_right = 0


func _wash(item: RID, rect: Rect2, round_by: float) -> void:
	if rect.size.x <= 1.0 or rect.size.y <= 1.0:
		return
	var points: PackedVector2Array = outline(rect, round_by, flat_base)
	if points.size() < 3:
		return
	var colors: PackedColorArray = []
	var spots: PackedVector2Array = []
	for point: Vector2 in points:
		var at: Vector2 = (point - rect.position) / rect.size
		colors.append(top.lerp(bottom, at.y))
		spots.append(at)
	RenderingServer.canvas_item_add_polygon(item, points, colors)
	if grain != null:
		RenderingServer.canvas_item_add_polygon(item, points, PackedColorArray([Color.WHITE]), spots, grain.get_rid())


## Đường bao của một hình chữ nhật bo góc.
static func outline(rect: Rect2, round_by: float, square_base: bool = false) -> PackedVector2Array:
	var out: PackedVector2Array = []
	var by: float = minf(round_by, minf(rect.size.x, rect.size.y) / 2.0 - 0.01)
	var corners: PackedVector2Array = [rect.position, Vector2(rect.end.x, rect.position.y), rect.end, Vector2(rect.position.x, rect.end.y)]
	var inward: PackedVector2Array = [Vector2(1, 1), Vector2(-1, 1), Vector2(-1, -1), Vector2(1, -1)]
	for i: int in 4:
		if by < 0.5 or square_base and i >= 2:
			out.append(corners[i])
			continue
		var middle: Vector2 = corners[i] + inward[i] * by
		for step: int in CORNER_STEPS + 1:
			out.append(middle + Vector2.from_angle(PI + PI / 2 * (i + float(step) / CORNER_STEPS)) * by)
	return out


func _get_draw_rect(rect: Rect2) -> Rect2:
	return rect.grow_individual(spread.x, spread.y, spread.z, spread.w).grow(shade_size + absf(shade_drop))
