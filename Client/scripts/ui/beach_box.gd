class_name BeachBox
extends StyleBox
## Bãi biển nhìn từ trên xuống, cùng màu với sân đấu của vùng ([BattleShore]): biển và bọt ở mép trên, cát, cỏ hai góc dưới.

const RADIUS: float = 20.0
const LINE: float = 4.0
const DEEP: Color = Color("2f86b8")
const LAGOON: Color = Color("5cc0c8")
const FOAM: Color = Color("fffef4")
## Mép nước và độ lượn, tính bằng điểm ảnh từ mép trên.
const SHORE: float = 50.0
const SWELL: float = 5.0
const STEPS: int = 40
## Sỏi và vỏ sò rải trên cát, theo phần của khung; số cuối là cỡ.
const PEBBLES: Array[Vector3] = [Vector3(0.52, 0.3, 4), Vector3(0.55, 0.33, 2.5), Vector3(0.6, 0.86, 4), Vector3(0.42, 0.9, 3), Vector3(0.95, 0.27, 3), Vector3(0.04, 0.4, 3)]

var _sand: Color
var _grass: Color


func _init(place: String) -> void:
	_sand = BattleShore.SAND[place]
	_grass = BattleShore.GRASS[place]
	set_content_margin_all(16)


func _draw(item: RID, rect: Rect2) -> void:
	if rect.size.x < RADIUS * 3 or rect.size.y < SHORE * 2:
		return
	RenderingServer.canvas_item_add_polygon(item, PaintedBox.outline(rect, RADIUS), [_sand.darkened(0.3)])
	var face: Rect2 = rect.grow(-LINE)
	var frame: PackedVector2Array = PaintedBox.outline(face, RADIUS - LINE)
	_wash(item, frame, face, _sand.lightened(0.18), _sand)
	for spot: Vector3 in PEBBLES:
		RenderingServer.canvas_item_add_circle(item, face.position + Vector2(spot.x, spot.y) * face.size + Vector2(0, 1.5), spot.z, _sand.darkened(0.22), true)
		RenderingServer.canvas_item_add_circle(item, face.position + Vector2(spot.x, spot.y) * face.size, spot.z, _sand.lightened(0.5), true)
	for side: int in 2:
		var corner: Vector2 = Vector2(face.position.x + face.size.x * side, face.end.y)
		_fill(item, _bush(corner, 1.18), frame, _sand.darkened(0.13))
		_fill(item, _bush(corner, 1.0), frame, _grass)
	# Cát ướt, bọt, rồi nước: lớp sau phủ lên lớp trước.
	_fill(item, _water(face, 13.0), frame, _sand.darkened(0.12))
	_fill(item, _water(face, 5.0), frame, FOAM)
	for part: PackedVector2Array in Geometry2D.intersect_polygons(_water(face, 0.0), frame):
		_wash(item, part, Rect2(face.position, Vector2(face.size.x, SHORE + SWELL)), DEEP, LAGOON)
	for i: int in 5:
		var at: Vector2 = face.position + Vector2(face.size.x * (0.12 + i * 0.19), 13.0 + (i * 17) % 23)
		RenderingServer.canvas_item_add_line(item, at, at + Vector2(26 + (i * 13) % 20, 0), Color(FOAM, 0.4), 3.0, true)


## Mặt nước từ mép trên tới bờ lượn sóng, nới xuống [param more].
static func _water(face: Rect2, more: float) -> PackedVector2Array:
	var out: PackedVector2Array = [face.position - Vector2(0, 1), face.position + Vector2(face.size.x, -1)]
	for i: int in STEPS + 1:
		var part: float = 1.0 - float(i) / STEPS
		out.append(face.position + Vector2(face.size.x * part, SHORE + more + sin(part * 17.0) * SWELL + sin(part * 41.0) * SWELL * 0.3))
	out.reverse()
	return out


static func _bush(corner: Vector2, grow: float) -> PackedVector2Array:
	var out: PackedVector2Array = []
	for i: int in STEPS:
		var way: float = TAU * i / STEPS
		out.append(corner + Vector2.from_angle(way) * Vector2(74, 40) * grow * (1.0 + 0.09 * sin(way * 9.0)))
	return out


static func _fill(item: RID, shape: PackedVector2Array, frame: PackedVector2Array, color: Color) -> void:
	for part: PackedVector2Array in Geometry2D.intersect_polygons(shape, frame):
		RenderingServer.canvas_item_add_polygon(item, part, [color])
		part.append(part[0])
		RenderingServer.canvas_item_add_polyline(item, part, [color], 1.0, true)


static func _wash(item: RID, shape: PackedVector2Array, room: Rect2, top: Color, bottom: Color) -> void:
	var colors: PackedColorArray = []
	for point: Vector2 in shape:
		colors.append(top.lerp(bottom, clampf((point.y - room.position.y) / room.size.y, 0.0, 1.0)))
	RenderingServer.canvas_item_add_polygon(item, shape, colors)


## Ô đứng trên cát, cùng kiểu ô có viền màu của sân đấu.
static func tile(sand: Color, tint: Color, strong: bool) -> StyleBoxFlat:
	var box: StyleBoxFlat = StyleBoxFlat.new()
	box.bg_color = sand.lightened(0.55) if strong else Color(sand.lightened(0.45), 0.7)
	box.border_color = tint if strong else tint.lerp(sand, 0.45)
	box.set_border_width_all(4 if strong else 3)
	box.set_corner_radius_all(16)
	box.set_content_margin_all(6)
	return box
