class_name Glyph
extends Control
## Hình nhỏ vẽ bằng nét cho thứ skin chưa có ảnh: vật phẩm, trang bị, trứng, ô khóa.
## Tọa độ trong khung 100 × 100, co theo cạnh của ô.

var kind: String = ""
var tint: Color = Palette.WOOD
var _unit: float = 1.0


func _init(p_kind: String, p_tint: Color, side: float) -> void:
	kind = p_kind
	tint = p_tint
	custom_minimum_size = Vector2(side, side)
	size = custom_minimum_size
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	size_flags_vertical = Control.SIZE_SHRINK_CENTER


## Ký hiệu của một chỉ số, dùng cạnh thanh phần trăm.
static func of_stat(id: String, side: float) -> Glyph:
	match id:
		"satiety": return Glyph.new("food", Palette.HUNGER, side)
		"energy": return Glyph.new("bolt", Palette.ENERGY, side)
		"health": return Glyph.new("heart", Palette.HEALTH, side)
		_: return Glyph.new("xp", Palette.XP, side)


static func of_item(item: Catalog.Item, side: float) -> Glyph:
	match item.category:
		"speedup", "growth_speedup":
			return Glyph.new("clock", Palette.MOSS if item.category == "growth_speedup" else Color("4f8fb8"), side)
		"skill_book":
			return Glyph.new("book", Color("8a5a9e"), side)
		"skill_scroll":
			return Glyph.new("scroll", Color("c98a3a"), side)
		"enhance_material":
			return Glyph.new("gem", Color("3f8f98"), side)
		"material":
			return Glyph.new("ore", Color("a9714a"), side)
		_:
			return Glyph.new("star", Color("b9740a"), side)


static func of_gear(slot: String, rarity: String, side: float) -> Glyph:
	return Glyph.new({"attack": "sword", "defense": "shield"}.get(slot, "charm") as String, Palette.RARITY[rarity], side)


static func of_egg(species_id: String, side: float) -> Glyph:
	var species: Catalog.Species = Catalog.p1().species(species_id)
	return Glyph.new("egg", species.color if species != null else Palette.PLANK, side)


func _draw() -> void:
	_unit = minf(size.x, size.y) / 100.0
	var dark: Color = tint.darkened(0.35)
	var light: Color = tint.lightened(0.55)
	match kind:
		"clock":
			_disc(50, 50, 40, dark)
			_disc(50, 50, 33, light)
			_line([50, 50, 50, 26], dark, 7)
			_line([50, 50, 67, 58], dark, 7)
			_disc(50, 50, 5, dark)
		"book":
			_shape([18, 16, 74, 16, 82, 24, 82, 84, 26, 84, 18, 76], dark)
			_shape([26, 16, 74, 16, 74, 72, 26, 72], tint)
			_shape([26, 76, 78, 76, 78, 80, 28, 80], light)
			_shape([50, 28, 56, 40, 68, 44, 56, 48, 50, 60, 44, 48, 32, 44, 44, 40], light)
		"scroll":
			_shape([24, 20, 76, 20, 76, 80, 24, 80], light)
			_shape([16, 12, 84, 12, 84, 26, 16, 26], tint)
			_shape([16, 74, 84, 74, 84, 88, 16, 88], tint)
			for y: int in [38, 50, 62]:
				_line([34, y, 66, y], dark, 5)
		"gem":
			_shape([28, 20, 72, 20, 90, 44, 50, 88, 10, 44], dark)
			_shape([31, 26, 69, 26, 81, 44, 50, 79, 19, 44], tint)
			_shape([38, 26, 62, 26, 66, 44, 34, 44], light)
		"ore":
			_shape([14, 70, 26, 36, 52, 20, 78, 34, 88, 68, 70, 84, 28, 84], dark)
			_shape([22, 68, 32, 41, 52, 28, 72, 39, 80, 66, 66, 77, 32, 77], tint)
			_shape([34, 44, 52, 32, 62, 42, 44, 56], light)
		"star":
			_shape(_star(44), dark)
			_shape(_star(34), tint)
			_disc(50, 52, 9, light)
		"sword":
			_shape([72, 8, 90, 10, 92, 28, 46, 74, 26, 54], dark)
			_shape([74, 15, 85, 16, 85, 26, 45, 66, 35, 55], light)
			_line([22, 46, 54, 78], tint, 11)
			_line([32, 68, 12, 88], dark, 11)
		"shield":
			_shape([50, 8, 86, 20, 84, 54, 50, 92, 16, 54, 14, 20], dark)
			_shape([50, 17, 78, 27, 76, 51, 50, 81, 24, 51, 22, 27], tint)
			_shape([50, 17, 50, 81, 24, 51, 22, 27], light)
		"charm":
			_disc(50, 58, 34, dark)
			_disc(50, 58, 26, tint)
			_disc(42, 50, 9, light)
			draw_arc(Vector2(50, 22) * _unit, 12 * _unit, 0, TAU, 24, dark, 6 * _unit, true)
		"egg":
			_shape(_egg(50, 54, 35, 44), dark)
			_shape(_egg(50, 54, 30, 39), tint.lightened(0.35))
			_disc(38, 62, 7, tint)
			_disc(60, 46, 5, tint)
			_disc(58, 74, 6, tint)
			_shape(_egg(40, 38, 6, 10), Color(1, 1, 1, 0.6))
		"lock":
			draw_arc(Vector2(50, 44) * _unit, 18 * _unit, PI, TAU, 20, dark, 9 * _unit, true)
			_shape([22, 44, 78, 44, 78, 84, 22, 84], tint)
			_disc(50, 62, 7, dark)
		"close":
			_line([28, 28, 72, 72], tint, 13)
			_line([72, 28, 28, 72], tint, 13)
		"back":
			_line([62, 20, 32, 50], tint, 13)
			_line([32, 50, 62, 80], tint, 13)
			_disc(32, 50, 6.5, tint)
		"next":
			_line([38, 20, 68, 50], tint, 13)
			_line([68, 50, 38, 80], tint, 13)
			_disc(68, 50, 6.5, tint)
		"up":
			_line([20, 62, 50, 32], tint, 13)
			_line([50, 32, 80, 62], tint, 13)
			_disc(50, 32, 6.5, tint)
		"food":
			_disc(50, 60, 32, dark)
			_disc(50, 60, 25, tint)
			_disc(40, 51, 8, light)
			_line([50, 32, 58, 12], dark, 8)
			_shape([56, 22, 84, 10, 78, 32, 62, 32], Palette.MOSS)
		"bolt":
			_shape([58, 6, 20, 56, 46, 56, 38, 94, 80, 40, 54, 40], dark)
			_shape([53, 23, 31, 50, 54, 50, 49, 73, 68, 46, 46, 46], light)
		"heart":
			_shape(_heart(42), dark)
			_shape(_heart(33), tint)
			_disc(35, 38, 7, light)
		"xp":
			_disc(50, 50, 44, dark)
			_disc(50, 50, 36, tint)
			_shape(_star(27), light)
		"check":
			_line([20, 52, 42, 74], tint, 15)
			_line([42, 74, 82, 28], tint, 15)
			_disc(42, 74, 7.5, tint)
		"road":
			for i: int in 4:
				var y: float = 12 + i * 20
				var x: float = 38 - i * 7 + (4 if i % 2 == 0 else -4)
				_shape([x, y, 50, y, 50, y + 15, x - 5, y + 15], tint)
				_shape([54, y, 100 - x, y, 105 - x, y + 15, 54, y + 15], tint.lightened(0.18))
		"plus":
			_line([50, 22, 50, 78], tint, 10)
			_line([22, 50, 78, 50], tint, 10)


func _shape(points: PackedFloat32Array, color: Color) -> void:
	var out: PackedVector2Array = []
	for i: int in points.size() / 2:
		out.append(Vector2(points[i * 2], points[i * 2 + 1]) * _unit)
	draw_colored_polygon(out, color)
	# Đa giác không khử răng cưa, viền cùng màu thì có.
	out.append(out[0])
	draw_polyline(out, color, 1.5, true)


func _disc(x: float, y: float, radius: float, color: Color) -> void:
	draw_circle(Vector2(x, y) * _unit, radius * _unit, color, true, -1.0, true)


func _line(points: PackedFloat32Array, color: Color, width: float) -> void:
	draw_line(Vector2(points[0], points[1]) * _unit, Vector2(points[2], points[3]) * _unit, color, width * _unit, true)


static func _star(radius: float) -> PackedFloat32Array:
	var out: PackedFloat32Array = []
	for i: int in 10:
		var reach: float = radius if i % 2 == 0 else radius * 0.52
		out.append(50 + sin(i * PI / 5) * reach)
		out.append(52 - cos(i * PI / 5) * reach)
	return out


static func _heart(radius: float) -> PackedFloat32Array:
	var out: PackedFloat32Array = []
	for i: int in 32:
		var angle: float = TAU * i / 32
		out.append(50 + pow(sin(angle), 3) * radius)
		out.append(48 - (13 * cos(angle) - 5 * cos(2 * angle) - 2 * cos(3 * angle) - cos(4 * angle)) / 16.0 * radius)
	return out


## Bầu dục thon ở đầu trên.
static func _egg(x: float, y: float, wide: float, tall: float) -> PackedFloat32Array:
	var out: PackedFloat32Array = []
	for i: int in 28:
		var angle: float = TAU * i / 28
		var high: float = -cos(angle)
		out.append(x + sin(angle) * wide * (1.0 + 0.16 * high))
		out.append(y + high * tall)
	return out
