class_name WorldMarker
extends Button
## Một điểm trên quần đảo. Mỗi loại một hình khác nhau để không phải dựa vào màu; nơi chưa tới chỉ hiện mây và dấu hỏi.

const SIDE: float = 72.0
const RIM: float = 4.0

var poi: WorldCatalog.Poi
var _known: bool = false
var _locked: bool = false
var _mine: bool = false
## Phần trữ lượng còn lại, vẽ thành vòng quanh mỏ; âm là nơi không khai thác.
var _left: float = -1.0
var _chosen: bool = false
var _icon: Control
var _name: Label


func _init(p_poi: WorldCatalog.Poi, name_above: bool, action: Callable) -> void:
	poi = p_poi
	name = poi.id
	theme_type_variation = "GhostButton"
	custom_minimum_size = Vector2(SIDE, SIDE)
	size = custom_minimum_size
	mouse_filter = Control.MOUSE_FILTER_PASS
	pressed.connect(func() -> void:
		AudioManager.play(AudioManager.Cue.TAP)
		action.call(poi.id))
	_name = UiKit.label("", "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER)
	UiKit.sized(_name, 18)
	_name.set_anchors_preset(Control.PRESET_CENTER_TOP if name_above else Control.PRESET_CENTER_BOTTOM)
	_name.grow_horizontal = Control.GROW_DIRECTION_BOTH
	_name.grow_vertical = Control.GROW_DIRECTION_BEGIN if name_above else Control.GROW_DIRECTION_END
	# Tên nằm hẳn ngoài hình để không che biểu tượng.
	for side: Side in [SIDE_LEFT, SIDE_TOP, SIDE_RIGHT, SIDE_BOTTOM] as Array[Side]:
		_name.set_offset(side, 0.0)
	add_child(_name)


func refresh(state: IslandState, chosen: bool, now: int) -> void:
	_known = ExpeditionRules.is_known(poi, state)
	_locked = ExpeditionRules.is_locked(poi, state)
	_chosen = chosen
	_mine = false
	for flight: WorldState.Flight in state.world.missions:
		_mine = _mine or flight.poi_id == poi.id
	_name.text = ExpeditionRules.name_of(poi, state) if _known else I18n.t("ui.world.hq_short", {"n": str(poi.min_hq)}) if _locked else ""
	accessibility_name = ExpeditionRules.name_of(poi, state)
	_left = float(state.world.stock(poi, now)) / maxi(1, poi.stock) if _known and ExpeditionRules.gathers(poi) else -1.0
	if _icon != null:
		_icon.queue_free()
	_icon = _picture(state)
	_icon.set_anchors_and_offsets_preset(Control.PRESET_CENTER)
	_icon.modulate.a = 0.45 if ExpeditionRules.job_at(poi, state) == ExpeditionRules.GATHER and state.world.stock(poi, now) == 0 else 1.0
	add_child(_icon)
	queue_redraw()


func is_known() -> bool:
	return _known


## Có đoàn của mình đang tới hoặc đang làm ở đây.
func is_mine() -> bool:
	return _mine


func is_far() -> bool:
	return mouse_filter == Control.MOUSE_FILTER_IGNORE


## Nhìn toàn vùng: thu nhỏ, bỏ tên và để cú chạm lọt xuống bản đồ.
func set_far(far: bool, ratio: float) -> void:
	pivot_offset = size / 2
	scale = Vector2.ONE * (ratio if far else 1.0)
	_name.visible = not far
	queue_redraw()
	mouse_filter = Control.MOUSE_FILTER_IGNORE if far else Control.MOUSE_FILTER_PASS


func _picture(state: IslandState) -> Control:
	if _locked:
		return Glyph.new("lock", Palette.PLANK, 34)
	if not _known:
		var ask: Label = UiKit.label("?", "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER)
		ask.mouse_filter = Control.MOUSE_FILTER_IGNORE
		return ask
	if not poi.resource.is_empty():
		return UiKit.image(Art.resource_icon(poi.resource), 42)
	match poi.type:
		"home_anchor": return Showcase.portrait(state, 50)
		"npc", "ruin": return Glyph.new("sword", Palette.DANGER, 38)
	return Glyph.new("star", Palette.HONEY, 38)


func _draw() -> void:
	var middle: Vector2 = size / 2
	var shape: PackedVector2Array = _outline()
	_fill(shape, middle + Vector2(0, 3), 1.0, Color(Palette.WOOD_DARK, 0.5))
	if _chosen:
		_fill(shape, middle, 1.16, Palette.TEXT)
		_fill(shape, middle, 1.09, Palette.PANEL)
	_fill(shape, middle, 1.0, Palette.HONEY if _mine else Palette.WOOD if _known else Palette.FOG.darkened(0.25))
	_fill(shape, middle, 1.0 - RIM * 2 / SIDE, Palette.PANEL if _known else Palette.FOG)
	if poi.type == "community_resource" and _known:
		draw_arc(middle, SIDE * 0.38, 0, TAU, 40, Palette.WOOD, 2.5, true)
	if _left >= 0.0 and not is_far():
		draw_arc(middle, SIDE * 0.41, 0, TAU, 48, Color(Palette.PLANK, 0.35), 5.0, true)
		if _left > 0.0:
			draw_arc(middle, SIDE * 0.41, -PI / 2, -PI / 2 + TAU * _left, 48, Palette.MOSS, 5.0, true)
	if _known and poi.tier > 0:
		var spot: Vector2 = Vector2(size.x - 12, 12)
		draw_circle(spot, 14, Palette.WOOD_DARK, true, -1.0, true)
		draw_string(get_theme_font("font"), spot + Vector2(-14, 7), str(poi.tier), HORIZONTAL_ALIGNMENT_CENTER, 28, 20, Palette.TEXT_WOOD)


func _fill(shape: PackedVector2Array, at: Vector2, ratio: float, color: Color) -> void:
	var out: PackedVector2Array = []
	for point: Vector2 in shape:
		out.append(at + point * ratio)
	draw_colored_polygon(out, color)
	out.append(out[0])
	draw_polyline(out, color, 1.5, true)


## Hình nền theo loại, tâm ở gốc tọa độ.
func _outline() -> PackedVector2Array:
	var r: float = SIDE * 0.46
	if not _known:
		var cloud: PackedVector2Array = []
		for i: int in 48:
			var angle: float = TAU * i / 48
			cloud.append(Vector2(cos(angle), sin(angle) * 0.86) * r * (0.92 + 0.08 * absf(sin(angle * 3.5))))
		return cloud
	match poi.type:
		"home_anchor": return [Vector2(-r, -r * 0.9), Vector2(0, -r * 1.05), Vector2(r, -r * 0.9), Vector2(r * 0.95, r * 0.3), Vector2(0, r * 1.05), Vector2(-r * 0.95, r * 0.3)]
		"npc": return _polygon(6, r * 1.04, 0.0)
		"scout": return [Vector2(-r * 0.95, -r), Vector2(r * 0.95, -r), Vector2(r * 0.7, -r * 0.3), Vector2(r * 0.95, r), Vector2(-r * 0.95, r), Vector2(-r * 0.7, -r * 0.3)]
		"meeting": return [Vector2(-r, -r), Vector2(r, -r), Vector2(r, r), Vector2(0, r * 0.55), Vector2(-r, r)]
		"ruin":
			var arch: PackedVector2Array = [Vector2(r * 0.95, r), Vector2(-r * 0.95, r)]
			for i: int in 17:
				arch.append(Vector2(-cos(PI * i / 16) * r * 0.95, -sin(PI * i / 16) * r))
			return arch
	return _polygon(40, r, 0.0)


static func _polygon(sides: int, radius: float, turn: float) -> PackedVector2Array:
	var out: PackedVector2Array = []
	for i: int in sides:
		out.append(Vector2.from_angle(turn + TAU * i / sides) * radius)
	return out
