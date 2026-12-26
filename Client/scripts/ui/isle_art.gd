class_name IsleArt
extends RefCounted
## Cây cối và mốc nhận ra từng vùng trên bản đồ ải, vẽ bằng nét. [param foot] là chân vật, [param side] là chiều cao.

const LEAF: Color = Color("6fa850")
const LEAF_DARK: Color = Color("4f8742")
const PALM: Color = Color("5aa35a")
const ROCK: Color = Color("a08f86")
const EMBER: Color = Color("f08a3c")
const PEAK: Color = Color("8f9db4")
const SNOW: Color = Color("f7fafc")
const MARBLE: Color = Color("efe6d2")
const GEM: Color = Color("6fc6d9")


## Vật nhỏ rải trên đảo của vùng [param place].
static func scatter(on: CanvasItem, place: String, foot: Vector2, side: float) -> void:
	_shadow(on, foot, side * 0.36)
	match place:
		"shore": palm(on, foot, side)
		"cave": rock(on, foot, side * 0.6, ROCK.darkened(0.25))
		"ridge": pine(on, foot, side)
		"ruins": crystal(on, foot, side * 0.7)
		_: tree(on, foot, side)


## Mốc lớn sau ải trùm của vùng.
static func landmark(on: CanvasItem, place: String, foot: Vector2, side: float) -> void:
	_shadow(on, foot, side * 0.62)
	match place:
		"shore":
			for spot: float in [-0.5, 0.52] as Array[float]:
				rock(on, foot + Vector2(spot * side, 0), side * 0.62, ROCK.lightened(0.15))
			palm(on, foot + Vector2(-side * 0.28, -side * 0.08), side * 1.05)
			palm(on, foot + Vector2(side * 0.3, -side * 0.06), side * 0.85)
		"cave": volcano(on, foot, side)
		"ridge":
			peak(on, foot + Vector2(-side * 0.42, 0), side * 0.7)
			peak(on, foot + Vector2(side * 0.46, 0), side * 0.62)
			peak(on, foot, side)
		"ruins": temple(on, foot, side)
		_:
			for spot: Vector2 in [Vector2(-0.56, 0.72), Vector2(0.58, 0.7), Vector2(0, 1.1)] as Array[Vector2]:
				tree(on, foot + Vector2(spot.x * side, 0), side * spot.y)


static func tree(on: CanvasItem, foot: Vector2, side: float) -> void:
	on.draw_line(foot, foot - Vector2(0, side * 0.45), Palette.WOOD_DARK, side * 0.13, true)
	_ball(on, foot - Vector2(0, side * 0.6), side * 0.36, LEAF_DARK)
	_ball(on, foot - Vector2(side * 0.05, side * 0.67), side * 0.29, LEAF)
	_ball(on, foot - Vector2(side * 0.13, side * 0.76), side * 0.12, LEAF.lightened(0.28))


static func pine(on: CanvasItem, foot: Vector2, side: float) -> void:
	on.draw_line(foot, foot - Vector2(0, side * 0.3), Palette.WOOD_DARK, side * 0.12, true)
	for i: int in 3:
		var low: Vector2 = foot - Vector2(0, side * (0.2 + 0.24 * i))
		var wide: float = side * (0.32 - 0.07 * i)
		solid(on, [low + Vector2(-wide, 0), low + Vector2(wide, 0), low - Vector2(0, side * 0.4)], LEAF_DARK.lerp(PEAK, 0.3))
		solid(on, [low + Vector2(-wide, 0), low + Vector2(-wide * 0.1, 0), low - Vector2(0, side * 0.4)], LEAF_DARK.lerp(SNOW, 0.35))


static func palm(on: CanvasItem, foot: Vector2, side: float) -> void:
	var top: Vector2 = foot + Vector2(side * 0.16, -side * 0.72)
	on.draw_polyline([foot, foot + Vector2(side * 0.02, -side * 0.4), top], Palette.WOOD, side * 0.1, true)
	for i: int in 6:
		var way: Vector2 = Vector2.from_angle(PI * (1.08 + 0.17 * i))
		var tip: Vector2 = top + Vector2(way.x * 0.46, way.y * 0.28 + 0.12) * side
		var bend: Vector2 = top + Vector2(way.x * 0.24, way.y * 0.34 - 0.04) * side
		solid(on, [top, bend + Vector2(0, -side * 0.05), tip, bend + Vector2(0, side * 0.07)], PALM if i % 2 == 0 else PALM.darkened(0.15))
	_ball(on, top + Vector2(0, side * 0.04), side * 0.06, Palette.WOOD_DARK)


static func rock(on: CanvasItem, foot: Vector2, side: float, color: Color) -> void:
	solid(on, [foot + Vector2(-side * 0.5, 0), foot + Vector2(-side * 0.36, -side * 0.5), foot + Vector2(side * 0.04, -side * 0.72), foot + Vector2(side * 0.42, -side * 0.4), foot + Vector2(side * 0.5, 0)], color.darkened(0.18))
	solid(on, [foot + Vector2(-side * 0.5, 0), foot + Vector2(-side * 0.36, -side * 0.5), foot + Vector2(side * 0.04, -side * 0.72), foot + Vector2(-side * 0.04, -side * 0.3)], color.lightened(0.16))


static func crystal(on: CanvasItem, foot: Vector2, side: float) -> void:
	for shard: Vector3 in [Vector3(-0.3, 0.6, -0.16), Vector3(0.3, 0.66, 0.18), Vector3(0, 1.0, 0)] as Array[Vector3]:
		var low: Vector2 = foot + Vector2(shard.x * side, 0)
		var tip: Vector2 = low + Vector2(shard.z, -shard.y) * side
		var waist: Vector2 = low.lerp(tip, 0.68)
		var wide: float = side * 0.16
		solid(on, [low + Vector2(-wide * 0.7, 0), waist - Vector2(wide, 0), tip, waist + Vector2(wide, 0), low + Vector2(wide * 0.7, 0)], GEM.darkened(0.12))
		solid(on, [low + Vector2(-wide * 0.7, 0), waist - Vector2(wide, 0), tip, low], GEM.lightened(0.45))


static func volcano(on: CanvasItem, foot: Vector2, side: float) -> void:
	var stone: Color = ROCK.darkened(0.35)
	for puff: Vector3 in [Vector3(0.02, 1.02, 0.13), Vector3(0.14, 1.18, 0.16), Vector3(0.32, 1.3, 0.12)] as Array[Vector3]:
		_ball(on, foot + Vector2(puff.x, -puff.y) * side, puff.z * side, Color(1, 1, 1, 0.7))
	solid(on, [foot + Vector2(-side * 0.86, 0), foot + Vector2(-side * 0.22, -side * 0.86), foot + Vector2(side * 0.22, -side * 0.86), foot + Vector2(side * 0.86, 0)], stone)
	solid(on, [foot + Vector2(-side * 0.86, 0), foot + Vector2(-side * 0.22, -side * 0.86), foot + Vector2(-side * 0.02, -side * 0.86), foot + Vector2(-side * 0.24, 0)], stone.lightened(0.16))
	solid(on, [foot + Vector2(-side * 0.22, -side * 0.86), foot + Vector2(side * 0.22, -side * 0.86), foot + Vector2(side * 0.16, -side * 0.62), foot + Vector2(side * 0.05, -side * 0.74), foot + Vector2(-side * 0.05, -side * 0.5), foot + Vector2(-side * 0.14, -side * 0.72)], EMBER)


static func peak(on: CanvasItem, foot: Vector2, side: float) -> void:
	var tip: Vector2 = foot - Vector2(0, side)
	solid(on, [foot + Vector2(-side * 0.6, 0), tip, foot + Vector2(side * 0.6, 0)], PEAK.darkened(0.12))
	solid(on, [foot + Vector2(-side * 0.6, 0), tip, foot + Vector2(-side * 0.08, 0)], PEAK.lightened(0.18))
	solid(on, [tip, tip + Vector2(-0.21, 0.35) * side, tip + Vector2(-0.07, 0.27) * side, tip + Vector2(0.03, 0.4) * side, tip + Vector2(0.21, 0.35) * side], SNOW)


static func temple(on: CanvasItem, foot: Vector2, side: float) -> void:
	solid(on, [foot + Vector2(-side * 0.8, 0), foot + Vector2(-side * 0.7, -side * 0.14), foot + Vector2(side * 0.7, -side * 0.14), foot + Vector2(side * 0.8, 0)], MARBLE.darkened(0.14))
	for i: int in 4:
		var x: float = side * (-0.54 + 0.36 * i)
		on.draw_line(foot + Vector2(x, -side * 0.12), foot + Vector2(x, -side * 0.72), MARBLE.darkened(0.1), side * 0.15, true)
		on.draw_line(foot + Vector2(x - side * 0.03, -side * 0.12), foot + Vector2(x - side * 0.03, -side * 0.72), MARBLE.lightened(0.3), side * 0.06, true)
	solid(on, [foot + Vector2(-side * 0.74, -side * 0.7), foot + Vector2(0, -side * 1.12), foot + Vector2(side * 0.74, -side * 0.7)], MARBLE)
	crystal(on, foot + Vector2(0, -side * 0.72), side * 0.26)


static func boat(on: CanvasItem, at: Vector2, side: float) -> void:
	on.draw_arc(at + Vector2(0, side * 0.2), side * 0.62, 0.15, PI - 0.15, 20, Color(1, 1, 1, 0.5), 2.0, true)
	solid(on, [at + Vector2(-side * 0.5, 0), at + Vector2(side * 0.5, 0), at + Vector2(side * 0.3, side * 0.24), at + Vector2(-side * 0.3, side * 0.24)], Palette.WOOD)
	on.draw_line(at, at - Vector2(0, side * 0.86), Palette.WOOD_DARK, 2.0, true)
	solid(on, [at + Vector2(side * 0.05, -side * 0.84), at + Vector2(side * 0.46, -side * 0.12), at + Vector2(side * 0.05, -side * 0.12)], Palette.CARD)
	solid(on, [at + Vector2(-side * 0.05, -side * 0.7), at + Vector2(-side * 0.32, -side * 0.12), at + Vector2(-side * 0.05, -side * 0.12)], Palette.RAISED)


## Đa giác đặc có mép mịn.
static func solid(on: CanvasItem, shape: PackedVector2Array, color: Color) -> void:
	on.draw_colored_polygon(shape, color)
	shape.append(shape[0])
	on.draw_polyline(shape, color, 1.2, true)


static func _ball(on: CanvasItem, at: Vector2, radius: float, color: Color) -> void:
	on.draw_circle(at, radius, color, true, -1.0, true)


static func _shadow(on: CanvasItem, foot: Vector2, wide: float) -> void:
	on.draw_set_transform(foot, 0.0, Vector2(1, 0.3))
	on.draw_circle(Vector2.ZERO, wide, Color(Palette.WOOD_DARK, 0.22), true, -1.0, true)
	on.draw_set_transform(Vector2.ZERO)
