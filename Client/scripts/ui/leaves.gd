class_name Leaves
extends RefCounted
## Cành lá vẽ bằng nét: điểm nhấn quanh huy hiệu tiêu đề và hình chìm trên giấy.

## Một chiếc lá từ [param root] theo [param way], [param wide] là nửa bề ngang.
static func leaf(on: CanvasItem, root: Vector2, way: Vector2, wide: float, color: Color, vein: Color = Color.TRANSPARENT) -> void:
	var side: Vector2 = way.orthogonal().normalized() * wide
	var points: PackedVector2Array = []
	for i: int in 9:
		points.append(_rim(root, way, side, i / 8.0))
	for i: int in range(7, 0, -1):
		points.append(_rim(root, way, -side, i / 8.0))
	on.draw_colored_polygon(points, color)
	if color.a >= 1.0:
		points.append(points[0])
		on.draw_polyline(points, color, 1.0, true)
	if vein.a > 0.0:
		on.draw_line(root + way * 0.12, root + way * 0.8, vein, maxf(1.5, wide * 0.14), true)


static func _rim(root: Vector2, way: Vector2, side: Vector2, at: float) -> Vector2:
	return root + way * at + side * sin(PI * pow(at, 0.8))


## Cành cong có lá mọc hai bên, nhỏ dần về ngọn.
static func sprig(on: CanvasItem, root: Vector2, way: Vector2, bend: float, color: Color, pairs: int = 6) -> void:
	var stem: PackedVector2Array = []
	for i: int in pairs * 2 + 1:
		var at: float = i / (pairs * 2.0)
		stem.append(root + way.rotated(bend * at) * at)
	on.draw_polyline(stem, color, maxf(2.0, way.length() * 0.012), true)
	for i: int in range(1, stem.size() - 1):
		var ahead: Vector2 = (stem[i + 1] - stem[i - 1]).normalized()
		var long: float = way.length() * 0.26 * (1.0 - 0.6 * i / stem.size())
		leaf(on, stem[i], ahead.rotated(0.85 if i % 2 == 0 else -0.85) * long, long * 0.24, color)
	leaf(on, stem[-1], (stem[-1] - stem[-2]).normalized() * way.length() * 0.12, way.length() * 0.03, color)
