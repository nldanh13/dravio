class_name Vista
extends Control
## Phong cảnh vẽ bằng nét: trời chuyển sắc, nắng, mây và đồi. Đứng sau rồng trong hồ sơ và phủ kín màn khởi động.

const HILL_STEPS: int = 24

var _sky: Color
var _low: Color
var _hill: Color
## Bo góc để nằm lọt trong khung.
var _radius: float
var _wide_view: bool


func _init(sky: Color, low: Color, hill: Color, radius: float = 0.0, wide_view: bool = false) -> void:
	_sky = sky
	_low = low
	_hill = hill
	_radius = radius
	_wide_view = wide_view
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	clip_contents = true
	resized.connect(queue_redraw)


## Phông sau một con rồng, ngả theo màu nguyên tố.
static func behind(element: String, radius: float) -> Vista:
	var glow: Color = Palette.ELEMENTS.get(element, Palette.PLANK)
	# Nguyên tố tối cũng giữ phông đủ sáng để thấy rõ rồng.
	return Vista.new(Color("8ecdea").lerp(glow.lightened(0.35), 0.35), Color("fff3d2"), Palette.GRASS.lerp(glow.lightened(0.3), 0.35), radius)


func _draw() -> void:
	if size.x < 8.0 or size.y < 8.0:
		return
	var frame: PackedVector2Array = PaintedBox.outline(Rect2(Vector2.ZERO, size), _radius)
	var colors: PackedColorArray = []
	for point: Vector2 in frame:
		colors.append(_sky.lerp(_low, clampf(point.y / (size.y * 0.8), 0.0, 1.0)))
	draw_polygon(frame, colors)
	var sun: Vector2 = size * (Vector2(0.5, 0.4) if _wide_view else Vector2(0.74, 0.24))
	_rays(sun, frame)
	var unit: float = minf(size.x, size.y)
	for i: int in 3:
		draw_circle(sun, unit * (0.34 - i * 0.09), Color(1, 0.97, 0.82, 0.22), true, -1.0, true)
	var clouds: Array = [[0.12, 0.17, 0.1], [0.88, 0.13, 0.12], [0.25, 0.42, 0.07], [0.79, 0.46, 0.08]] if _wide_view else [[0.17, 0.2, 0.1], [0.9, 0.44, 0.09]]
	for spot: Array in clouds:
		_cloud(Vector2(spot[0], spot[1]) * size, unit * spot[2], frame)
	if _wide_view:
		_isle(Vector2(0.13, 0.63) * size, unit * 0.13)
		_isle(Vector2(0.9, 0.68) * size, unit * 0.1)
	_ridge(0.76, 0.07, 1.3, 0.4, _hill.lerp(_low, 0.5), frame)
	_ridge(0.84, 0.06, 1.0, 2.6, _hill.lerp(_low, 0.18), frame)
	_ridge(0.93, 0.04, 0.8, 4.4, _hill.darkened(0.06), frame)


func _rays(from: Vector2, frame: PackedVector2Array) -> void:
	var far: float = size.length()
	for i: int in 9:
		var way: float = TAU * i / 9 + 0.2
		var ray: PackedVector2Array = [from, from + Vector2.from_angle(way) * far, from + Vector2.from_angle(way + 0.3) * far]
		_fill(ray, Color(1, 1, 0.9, 0.1), frame)


## Bụng mây xám xanh nhạt, thân trắng.
func _cloud(at: Vector2, side: float, frame: PackedVector2Array) -> void:
	for layer: int in 2:
		for lump: Vector3 in [Vector3(-1.0, 0.1, 0.55), Vector3(-0.3, -0.25, 0.75), Vector3(0.5, -0.1, 0.62), Vector3(1.1, 0.18, 0.45), Vector3(0.1, 0.2, 0.65)] as Array[Vector3]:
			var ball: PackedVector2Array = []
			for i: int in 32:
				ball.append(at + Vector2(lump.x, lump.y - layer * 0.12) * side + Vector2.from_angle(TAU * i / 32) * lump.z * side)
			_fill(ball, Color.WHITE if layer == 1 else _sky.lerp(Color.WHITE, 0.72), frame, true)


## Đảo bay phủ cỏ, đáy đá nhọn dần.
func _isle(at: Vector2, side: float) -> void:
	_solid([at + Vector2(-side, 0), at + Vector2(side, 0), at + Vector2(side * 0.55, side * 0.45), at + Vector2(side * 0.1, side * 0.95), at + Vector2(-side * 0.4, side * 0.5)], Palette.WOOD.lerp(_low, 0.25))
	_solid([at + Vector2(0, 0), at + Vector2(side, 0), at + Vector2(side * 0.55, side * 0.45), at + Vector2(side * 0.1, side * 0.95)], Palette.WOOD.lerp(_low, 0.05))
	draw_set_transform(at, 0.0, Vector2(1, 0.24))
	draw_circle(Vector2.ZERO, side * 1.06, _hill.darkened(0.12), true, -1.0, true)
	draw_circle(Vector2(0, -side * 0.12), side * 1.04, _hill.lightened(0.12), true, -1.0, true)
	draw_set_transform(Vector2.ZERO)
	for tree: Vector2 in [Vector2(-0.45, 0.3), Vector2(0.1, 0.42), Vector2(0.55, 0.26)] as Array[Vector2]:
		var foot: Vector2 = at + Vector2(tree.x * side, 0)
		draw_line(foot, foot + Vector2(0, -tree.y * side), Palette.WOOD_DARK.lerp(_low, 0.2), side * 0.07, true)
		draw_circle(foot + Vector2(0, -tree.y * side * 1.3), tree.y * side * 0.62, _hill.darkened(0.25), true, -1.0, true)
		draw_circle(foot + Vector2(-tree.y * side * 0.12, -tree.y * side * 1.42), tree.y * side * 0.46, _hill.darkened(0.08), true, -1.0, true)


func _ridge(level: float, swing: float, waves: float, shift: float, color: Color, frame: PackedVector2Array) -> void:
	var land: PackedVector2Array = []
	for i: int in HILL_STEPS + 1:
		var x: float = float(i) / HILL_STEPS
		land.append(Vector2(x, level + sin(x * TAU * waves + shift) * swing * 0.5) * size)
	land.append(size)
	land.append(Vector2(0, size.y))
	_fill(land, color, frame, true)


func _fill(shape: PackedVector2Array, color: Color, frame: PackedVector2Array, smooth: bool = false) -> void:
	for part: PackedVector2Array in Geometry2D.intersect_polygons(shape, frame):
		if smooth:
			_solid(part, color)
		else:
			draw_colored_polygon(part, color)


## Đa giác đặc có mép mịn, vì mép đa giác của engine bị răng cưa.
func _solid(shape: PackedVector2Array, color: Color) -> void:
	draw_colored_polygon(shape, color)
	var ring: PackedVector2Array = shape.duplicate()
	ring.append(shape[0])
	draw_polyline(ring, color, 1.0, true)
