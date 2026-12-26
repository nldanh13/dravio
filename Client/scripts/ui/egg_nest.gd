class_name EggNest
extends Control
## Quả trứng nằm trong tổ, phông trời ngả theo nguyên tố như hồ sơ rồng. Dùng ở màn ấp trứng và lai tạo.

const RADIUS: float = 16.0
## Tổ theo phần chiều cao của khung.
const NEST: Vector2 = Vector2(0.44, 0.15)
const MIDDLE: float = 0.76
const TWIGS: int = 26

var _egg: Control


func _init(species_id: String, height: float) -> void:
	custom_minimum_size.y = height
	size_flags_horizontal = Control.SIZE_EXPAND_FILL
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	var species: Catalog.Species = Catalog.p1().species(species_id)
	var view: Vista = Vista.behind(species.element if species != null else "", RADIUS)
	add_child(view)
	UiKit.fill(view)
	var back: Control = Control.new()
	back.draw.connect(_weave.bind(back, true))
	_egg = UiKit.egg(species_id, height * 0.66)
	var front: Control = Control.new()
	front.draw.connect(_weave.bind(front, false))
	for part: Control in [back, _egg, front]:
		part.mouse_filter = Control.MOUSE_FILTER_IGNORE
		add_child(part)
	UiKit.fill(back)
	UiKit.fill(front)
	resized.connect(_place)


func _place() -> void:
	_egg.size = Vector2.ONE * size.y * 0.66
	_egg.position = Vector2((size.x - _egg.size.x) / 2, size.y * (MIDDLE + 0.05) - _egg.size.y)


## Vành sau vẽ trước quả trứng, vành trước vẽ sau, để trứng lọt vào lòng tổ.
func _weave(on: Control, behind: bool) -> void:
	var at: Vector2 = Vector2(size.x / 2, size.y * MIDDLE)
	var room: Vector2 = NEST * size.y
	if behind:
		_oval(on, at + Vector2(0, room.y * 0.95), room * Vector2(1.12, 0.6), Color(Palette.TEXT, 0.16))
		_oval(on, at, room, Palette.WOOD_DARK)
		_oval(on, at + Vector2(0, room.y * 0.12), room * 0.8, Palette.WOOD_DARK.darkened(0.25))
		return
	var rim: PackedVector2Array = []
	for i: int in TWIGS + 1:
		rim.append(at + Vector2.from_angle(PI * i / TWIGS) * room)
	for i: int in TWIGS + 1:
		rim.append(at + Vector2.from_angle(PI - PI * i / TWIGS) * room * Vector2(0.86, 0.35))
	for layer: int in 3:
		var tone: Color = [Palette.WOOD_DARK, Palette.WOOD, Palette.PLANK][layer]
		for i: int in range(layer, TWIGS, 2):
			var way: float = PI * (i + 0.5) / TWIGS
			var from: Vector2 = at + Vector2.from_angle(way - 0.24) * room * (1.04 - layer * 0.13)
			var to: Vector2 = at + Vector2.from_angle(way + 0.24) * room * (0.86 - layer * 0.1 + (i % 4) * 0.05)
			if layer == 0 and i == 0:
				on.draw_colored_polygon(rim, Palette.WOOD.darkened(0.12))
			on.draw_line(from, to, tone, maxf(3.0, size.y * 0.022), true)


static func _oval(on: Control, at: Vector2, room: Vector2, color: Color) -> void:
	on.draw_set_transform(at, 0.0, Vector2(1.0, room.y / room.x))
	on.draw_circle(Vector2.ZERO, room.x, color, true, -1.0, true)
	on.draw_set_transform(Vector2.ZERO)
