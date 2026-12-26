class_name WorldMap
extends Control
## Hải đồ quần đảo (S72): lưới hình thoi 2:1 trên nền biển, kéo hai chiều. Bản đồ chỉ vẽ lại khi đảo đổi; đoàn đang bay tự nhích mỗi nửa giây.

signal picked(poi_id: String)

## Bề ngang một ô, px. Đủ rộng để hai điểm sát nhau nhất không đè vùng chạm.
const TILE: float = 144.0
const PADDING: Vector2 = Vector2(260, 190)
const FLIGHT_STEP: float = 0.5
## Cỡ điểm khi nhìn toàn vùng, so với cỡ thường: đủ rõ hình mà không đè nhau.
const DOT: float = 0.5
## Chạm trong khoảng này quanh một điểm, tính theo px của bản đồ, là chọn điểm đó.
const REACH: float = 130.0
## Loại lọc của nơi đang có đoàn mình.
const MINE: String = "mine"
## Vòng tầm bay quanh bến, tính bằng phút bay thẳng.
const RINGS: Array[int] = [15, 30]
## Hai ngón chụm hoặc mở quá mức này thì đổi cách nhìn.
const PINCH: float = 1.25

var _scroll: ScrollContainer
var _frame: Control
var _sheet: Sheet
var _zoom: float = 1.0
var _overview: bool = false
var _filter: String = ""
var _filters: HBoxContainer
var _whole: Button
var _fingers: Dictionary[int, Vector2] = {}
var _spread: float = 0.0
## Vừa dùng hai ngón: cú nhấc tay cuối không phải là cú chạm.
var _pinched: bool = false
var _mini: Mini
var _legend: Legend
var _markers: Dictionary[String, WorldMarker] = {}
var _flights: Dictionary[String, FlightIcon] = {}
var _centred: String = ""


func _init() -> void:
	size_flags_horizontal = Control.SIZE_EXPAND_FILL
	size_flags_vertical = Control.SIZE_EXPAND_FILL
	clip_contents = true
	# Bản đồ dài hơn khung, nên khi nhìn toàn vùng biển phủ nốt phần thừa.
	var sea: ColorRect = ColorRect.new()
	sea.color = IsleChart.DEEP
	sea.mouse_filter = Control.MOUSE_FILTER_IGNORE
	UiKit.fill(sea)
	add_child(sea)
	_scroll = ScrollContainer.new()
	_scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_SHOW_NEVER
	_scroll.vertical_scroll_mode = ScrollContainer.SCROLL_MODE_SHOW_NEVER
	_scroll.scroll_deadzone = 12
	UiKit.fill(_scroll)
	add_child(_scroll)
	_frame = Control.new()
	_frame.mouse_filter = Control.MOUSE_FILTER_PASS
	_scroll.add_child(_frame)
	_sheet = Sheet.new()
	_sheet.tapped.connect(_on_sheet_tapped)
	_frame.add_child(_sheet)
	_frame.custom_minimum_size = sheet_size()
	for poi: WorldCatalog.Poi in WorldCatalog.p2().pois:
		var marker: WorldMarker = WorldMarker.new(poi, _is_crowded_below(poi), picked.emit)
		marker.position = place(poi.cell) - Vector2.ONE * WorldMarker.SIDE / 2
		_markers[poi.id] = marker
		_sheet.add_child(marker)
	_mini = Mini.new(self)
	add_child(_mini)
	_legend = Legend.new(_mini.custom_minimum_size.y + 24)
	add_child(_legend)
	var home: Button = UiKit.button(I18n.t("ui.world.home"), centre_on.bind(WorldCatalog.HOME))
	home.name = "Home"
	home.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_RIGHT)
	home.grow_horizontal = Control.GROW_DIRECTION_BEGIN
	home.grow_vertical = Control.GROW_DIRECTION_BEGIN
	home.position -= Vector2(14, 14)
	add_child(home)
	_whole = UiKit.button("", func() -> void: set_overview(not _overview))
	_whole.set_anchors_and_offsets_preset(Control.PRESET_TOP_RIGHT)
	_whole.grow_horizontal = Control.GROW_DIRECTION_BEGIN
	_whole.position += Vector2(-14, 14)
	add_child(_whole)
	_filters = UiKit.row(8)
	_filters.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_LEFT)
	_filters.grow_vertical = Control.GROW_DIRECTION_BEGIN
	_filters.position += Vector2(14, -14)
	_filters.hide()
	add_child(_filters)
	# Bến đang ở trong khung thì nút không có việc gì, chỉ che bản đồ.
	var follow: Callable = func(_value: float) -> void: home.visible = not view().has_point(place(WorldCatalog.p2().poi(WorldCatalog.HOME).cell))
	_scroll.get_h_scroll_bar().value_changed.connect(follow)
	_scroll.get_v_scroll_bar().value_changed.connect(follow)
	home.hide()
	resized.connect(func() -> void:
		_fit()
		centre_on.call_deferred(_centred))


func _ready() -> void:
	var timer: Timer = Timer.new()
	timer.timeout.connect(_move_flights)
	timer.autostart = true
	timer.wait_time = FLIGHT_STEP
	add_child(timer)


func refresh(state: IslandState, chosen: String, now: int) -> void:
	for id: String in _markers:
		_markers[id].refresh(state, id == chosen, now)
	(get_node("Home") as Button).text = I18n.t("ui.world.home")
	_whole.text = I18n.t("ui.world.near" if _overview else "ui.world.whole")
	_draw_filters(state)
	_sheet.show_state(state, chosen)
	for id: String in _flights.keys():
		if state.world.mission(id) == null:
			_flights[id].queue_free()
			_flights.erase(id)
	for flight: WorldState.Flight in state.world.missions:
		if not _flights.has(flight.id):
			_flights[flight.id] = FlightIcon.new()
			_sheet.add_child(_flights[flight.id])
		_flights[flight.id].show_flight(flight, state)
	_move_flights()
	_mini.queue_redraw()
	_legend.queue_redraw()


## Đưa một điểm vào giữa khung nhìn.
func centre_on(poi_id: String) -> void:
	_centred = poi_id
	if not poi_id.is_empty():
		look_at_point(place(WorldCatalog.p2().poi(poi_id).cell))


func look_at_point(at: Vector2) -> void:
	_scroll.scroll_horizontal = roundi(at.x * _zoom - size.x / 2)
	_scroll.scroll_vertical = roundi(at.y * _zoom - size.y / 2)
	_mini.queue_redraw()


## Phần bản đồ đang thấy.
func view() -> Rect2:
	var corner: Vector2 = Vector2(_scroll.scroll_horizontal, _scroll.scroll_vertical) - _sheet.position
	return Rect2(corner / _zoom, _scroll.size / _zoom)


## Thu cả quần đảo vào khung để tìm chỗ, hoặc trở lại cỡ thường để chọn. Nhìn toàn vùng thì chạm đâu phóng tới đó.
func set_overview(on: bool, at: Vector2 = Vector2.INF) -> void:
	if on == _overview:
		return
	var middle: Vector2 = view().get_center() if at == Vector2.INF else at
	_overview = on
	_filter = ""
	_fit()
	_mini.visible = not on
	_legend.visible = not on
	_whole.text = I18n.t("ui.world.near" if on else "ui.world.whole")
	_apply_filter()
	_move_flights()
	if not on:
		_centred = ""
		look_at_point.call_deferred(middle)


func is_overview() -> bool:
	return _overview


func _fit() -> void:
	var whole: Vector2 = sheet_size()
	_zoom = minf(size.x / whole.x, size.y / whole.y) if _overview else 1.0
	_frame.custom_minimum_size = Vector2.ZERO if _overview else whole
	_sheet.scale = Vector2.ONE * _zoom
	_sheet.position = (size - whole * _zoom) / 2 if _overview else Vector2.ZERO
	_sheet.overview = _overview
	for id: String in _markers:
		_markers[id].set_far(_overview, DOT / _zoom)


func _on_sheet_tapped(at: Vector2) -> void:
	if not _overview or _pinched:
		return
	var best: String = ""
	var least: float = REACH
	for poi: WorldCatalog.Poi in WorldCatalog.p2().pois:
		var away: float = place(poi.cell).distance_to(at)
		if away < least:
			least = away
			best = poi.id
	set_overview(false, at if best.is_empty() else place(WorldCatalog.p2().poi(best).cell))
	if not best.is_empty():
		picked.emit(best)


## Mỗi loại đã tới ít nhất một nơi có một nút, để không lộ trước những gì chưa khám phá.
func _draw_filters(state: IslandState) -> void:
	UiKit.clear(_filters)
	var kinds: Array[String] = []
	for poi: WorldCatalog.Poi in WorldCatalog.p2().pois:
		if ExpeditionRules.is_known(poi, state) and not poi.filter().is_empty() and not kinds.has(poi.filter()):
			kinds.append(poi.filter())
	if not state.world.missions.is_empty():
		kinds.append(MINE)
	elif _filter == MINE:
		_filter = ""
	for kind: String in kinds:
		var picture: Control
		match kind:
			MINE: picture = UiKit.image(Art.hud("dragons"), 40)
			WorldCatalog.GUARDED: picture = Glyph.new("sword", Palette.DANGER, 40)
			_: picture = UiKit.image(Art.resource_icon(kind), 40)
		var node: Button = UiKit.cell(picture, _toggle_filter.bind(kind), kind == _filter, 12)
		node.accessibility_name = I18n.t("ui.world.filter_mine") if kind == MINE else I18n.t("ui.world.filter_guarded") if kind == WorldCatalog.GUARDED else I18n.t("res." + kind)
		_filters.add_child(node)
	_apply_filter()


func _toggle_filter(kind: String) -> void:
	_filter = "" if kind == _filter else kind
	_draw_filters(Session.state)


## Lọc chỉ làm mờ điểm khác, đường đi vẫn thấy.
func _apply_filter() -> void:
	_filters.visible = _overview and _filters.get_child_count() > 0
	for id: String in _markers:
		var marker: WorldMarker = _markers[id]
		var hit: bool = _filter.is_empty() or (marker.is_mine() if _filter == MINE else marker.is_known() and marker.poi.filter() == _filter)
		marker.modulate.a = 1.0 if hit else 0.3


func _input(event: InputEvent) -> void:
	if event is InputEventScreenTouch:
		var touch: InputEventScreenTouch = event
		if touch.pressed:
			_pinched = not _fingers.is_empty()
		if touch.pressed and get_global_rect().has_point(touch.position):
			_fingers[touch.index] = touch.position
		else:
			_fingers.erase(touch.index)
		_spread = _finger_gap()
	elif event is InputEventScreenDrag and _fingers.has((event as InputEventScreenDrag).index):
		_fingers[(event as InputEventScreenDrag).index] = (event as InputEventScreenDrag).position
		if _spread > 0.0:
			_pinch(_finger_gap() / _spread)
			get_viewport().set_input_as_handled()
	elif event is InputEventMagnifyGesture and get_global_rect().has_point((event as InputEventMagnifyGesture).position):
		_pinch(pow((event as InputEventMagnifyGesture).factor, 4.0))


func _finger_gap() -> float:
	var at: Array[Vector2] = _fingers.values()
	return at[0].distance_to(at[1]) if at.size() == 2 else 0.0


func _pinch(ratio: float) -> void:
	if ratio > PINCH:
		set_overview(false)
	elif ratio < 1.0 / PINCH:
		set_overview(true)


static func place(cell: Vector2) -> Vector2:
	# Điểm ở góc trên trái của dữ liệu là (1, 4) theo x − y và x + y.
	return PADDING + Vector2((cell.x - cell.y + 3) * TILE / 2, (cell.x + cell.y - 5) * TILE / 4)


static func sheet_size() -> Vector2:
	return place(Vector2(30, 4)) + PADDING


## Vị trí trên đường gấp khúc qua các điểm, [param ratio] tính theo số ô chứ không theo px.
static func along(path: PackedStringArray, ratio: float) -> Vector2:
	var catalog: WorldCatalog = WorldCatalog.p2()
	var left: float = catalog.length(path) * ratio
	for i: int in range(1, path.size()):
		var leg: float = catalog.tiles_between(path[i - 1], path[i])
		if left <= leg or i == path.size() - 1:
			return place(catalog.poi(path[i - 1]).cell).lerp(place(catalog.poi(path[i]).cell), clampf(left / maxf(leg, 0.001), 0.0, 1.0))
		left -= leg
	return place(catalog.poi(path[0]).cell)


## Có điểm khác ngay phía dưới thì tên phải đưa lên trên.
static func _is_crowded_below(poi: WorldCatalog.Poi) -> bool:
	for other: WorldCatalog.Poi in WorldCatalog.p2().pois:
		var gap: Vector2 = place(other.cell) - place(poi.cell)
		if gap.y > 0 and gap.y < WorldMarker.SIDE + 30 and absf(gap.x) < TILE:
			return true
	return false


func _move_flights() -> void:
	for id: String in _flights:
		_flights[id].move(Session.server_now(), DOT / _zoom if _overview else 1.0)


## Biển, đảo, tuyến đường và đường tới nơi đang chọn.
class Sheet extends Control:
	signal tapped(at: Vector2)

	## Bờ cách điểm chừng này theo chiều ngang.
	const SHORE: float = 78.0
	## Biển vẽ rộng thêm chừng này ở trên và dưới lưới, để nhìn toàn vùng không thấy mép ảnh.
	const SPARE: Vector2 = Vector2(0, 460)
	var _chart: IsleChart = IsleChart.new()
	var overview: bool = false:
		set(value):
			overview = value
			queue_redraw()
	var _known: Dictionary[String, bool] = {}
	var _path: PackedStringArray = []
	var _seconds: float = 120.0

	func _init() -> void:
		size = WorldMap.sheet_size()
		mouse_filter = Control.MOUSE_FILTER_PASS
		add_child(_chart, false, Node.INTERNAL_MODE_FRONT)

	func _ready() -> void:
		var catalog: WorldCatalog = WorldCatalog.p2()
		var legs: PackedVector4Array = []
		var soils: PackedColorArray = []
		for poi: WorldCatalog.Poi in catalog.pois:
			var at: Vector2 = _at(poi.id) + SPARE
			legs.append(Vector4(at.x, at.y, at.x, at.y))
			soils.append(Palette.AREAS[poi.area()])
		# Tuyến đất nối liền hai đảo thành một.
		for route: WorldCatalog.Route in catalog.routes:
			if not route.sea:
				var from: Vector2 = _at(route.from) + SPARE
				var to: Vector2 = _at(route.to) + SPARE
				legs.append(Vector4(from.x, from.y, to.x, to.y))
				soils.append(Palette.AREAS[catalog.poi(route.from).area()])
		_chart.tune("squash", 1.5)
		_chart.tune("trodden_ways", false)
		_chart.tune("calm", 240.0)
		_chart.paint(size + SPARE * 2, legs, soils, SHORE)

	func _gui_input(event: InputEvent) -> void:
		var click: InputEventMouseButton = event as InputEventMouseButton
		if overview and click != null and click.button_index == MOUSE_BUTTON_LEFT and not click.pressed:
			tapped.emit(click.position)

	func show_state(state: IslandState, chosen: String) -> void:
		_known.clear()
		for poi: WorldCatalog.Poi in WorldCatalog.p2().pois:
			if ExpeditionRules.is_known(poi, state):
				_known[poi.id] = true
		_seconds = ExpeditionRules.seconds_per_tile(state)
		_path = WorldCatalog.p2().path_to(chosen) if not chosen.is_empty() else PackedStringArray()
		queue_redraw()

	func _draw() -> void:
		draw_texture_rect(_chart.get_texture(), Rect2(-SPARE, size + SPARE * 2), false)
		_area_names()
		if not overview:
			_rings()
		for route: WorldCatalog.Route in WorldCatalog.p2().routes:
			if _known.has(route.from) and _known.has(route.to):
				_dash(_at(route.from), _at(route.to), Palette.PANEL if route.sea else Palette.WOOD, 4.0)
		for i: int in range(1, _path.size()):
			_dash(_at(_path[i - 1]), _at(_path[i]), Palette.WOOD_DARK, 9.0)
			_dash(_at(_path[i - 1]), _at(_path[i]), Palette.HONEY, 6.0)
		if not overview and _path.size() > 2:
			for i: int in range(1, _path.size()):
				_number(i, (_at(_path[i - 1]) + _at(_path[i])) / 2)

	## Số chặng, trùng với bảng chặng lúc chuẩn bị đoàn.
	func _number(value: int, at: Vector2) -> void:
		draw_circle(at, 17, Palette.WOOD_DARK, true, -1.0, true)
		draw_circle(at, 14, Palette.HONEY, true, -1.0, true)
		draw_string(get_theme_font("font", "NumberLabel"), at + Vector2(-15, 7), str(value), HORIZONTAL_ALIGNMENT_CENTER, 30, 20, Palette.TEXT)

	## Nơi bay thẳng tới được trong 15 và 30 phút. Đường thật đi theo luồng nên có thể lâu hơn.
	func _rings() -> void:
		var home: Vector2 = _at(WorldCatalog.HOME)
		var font: Font = get_theme_font("font", "SceneLabel")
		for minutes: int in WorldMap.RINGS:
			var reach: float = minutes * 60 / _seconds * WorldMap.TILE / sqrt(2.0)
			for i: int in 90:
				var from: float = TAU * i / 90
				var to: float = from + TAU / 180
				draw_line(home + Vector2(cos(from), sin(from) / 2) * reach, home + Vector2(cos(to), sin(to) / 2) * reach, Color(Palette.PANEL, 0.75), 2.5, true)
			var text: String = I18n.t("ui.world.ring", {"n": str(minutes)})
			draw_string(font, home + Vector2(cos(1.4), sin(1.4) / 2) * reach + Vector2(8, 26), text, HORIZONTAL_ALIGNMENT_LEFT, -1, 18, Palette.PANEL)

	func _area_names() -> void:
		for area: int in Palette.AREAS.size():
			var at: Vector2 = WorldMap.place(Vector2(area * WorldCatalog.AREA_WIDTH + 4.0, 0.6))
			var font: Font = get_theme_font("font", "HeadingLabel")
			var text: String = I18n.t("ui.world.area.%d" % area).to_upper()
			var height: int = 76 if overview else 30
			if overview:
				at.y -= 80 # chữ lớn hơn nên nhích lên khỏi đảo bên dưới
			at.x = minf(at.x, size.x - (72 if overview else 20) - font.get_string_size(text, HORIZONTAL_ALIGNMENT_LEFT, -1, height).x)
			draw_string(font, at, text, HORIZONTAL_ALIGNMENT_LEFT, -1, height, Color(Palette.PANEL, 0.9))

	func _dash(from: Vector2, to: Vector2, color: Color, width: float) -> void:
		draw_dashed_line(from, to, color, width, 16.0, true, true)

	static func _at(id: String) -> Vector2:
		return WorldMap.place(WorldCatalog.p2().poi(id).cell)


## Rồng dẫn đầu của một đoàn, bay dọc đường đi.
class FlightIcon extends PanelContainer:
	const SIDE: float = 52.0
	var _flight: WorldState.Flight
	var _picture: TextureRect

	func _init() -> void:
		theme_type_variation = "ReadyPanel"
		mouse_filter = Control.MOUSE_FILTER_IGNORE
		z_index = 1
		_picture = UiKit.image(null, SIDE)
		add_child(_picture)

	func show_flight(flight: WorldState.Flight, state: IslandState) -> void:
		_flight = flight
		var lead: DragonState = state.any_dragon(flight.dragon_ids[0])
		_picture.texture = Art.species(lead.species_id) if lead != null else Art.hud("dragons")

	func move(now: int, shown: float) -> void:
		reset_size()
		pivot_offset = Vector2(size.x / 2, size.y + 26)
		scale = Vector2.ONE * shown
		# Bay cao hơn đường một chút để không che điểm đang tới.
		position = WorldMap.along(_flight.path, _flight.progress(now)) - Vector2(size.x / 2, size.y + 26)


## La bàn và thước: lưới nhìn nghiêng nên hướng bắc chếch lên phải. Chỉ để đọc, chạm lọt xuống bản đồ.
class Legend extends Control:
	const TILES: int = 2

	func _init(above: float) -> void:
		mouse_filter = Control.MOUSE_FILTER_IGNORE
		custom_minimum_size = Vector2(Mini.WIDTH, 92)
		set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_LEFT)
		position += Vector2(14, -above)

	func _draw() -> void:
		var font: Font = get_theme_font("font", "SceneLabel")
		var middle: Vector2 = Vector2(30, 46)
		var north: Vector2 = Vector2(2, -1).normalized()
		var side: Vector2 = north.orthogonal() * 7
		# Vẽ thẳng lên biển như nét mực hải đồ, viền sẫm để vẫn đọc được khi nằm trên đảo.
		draw_colored_polygon([middle + north * 23, middle + side * 1.5, middle - north * 23, middle - side * 1.5], Palette.WOOD_DARK)
		draw_colored_polygon([middle + north * 18, middle + side, middle - side], Palette.DANGER.lightened(0.25))
		draw_colored_polygon([middle - north * 18, middle + side, middle - side], Palette.PANEL)
		_write(font, middle + north * 29 + Vector2(-8, 4), I18n.t("ui.world.north"), HORIZONTAL_ALIGNMENT_CENTER, 16, 17)
		# Thước chạy theo trục đông của lưới, đúng tỉ lệ bản đồ.
		var from: Vector2 = Vector2(57, 12)
		var to: Vector2 = from + Vector2(WorldMap.TILE / 2, WorldMap.TILE / 4) * TILES
		var tip: Vector2 = (to - from).normalized() * 2
		draw_line(from - tip, to + tip, Palette.WOOD_DARK, 8.0, true)
		draw_line(from, to, Palette.PANEL, 4.0, true)
		var time: String = I18n.duration(roundi(TILES * ExpeditionRules.seconds_per_tile(Session.state)))
		_write(font, Vector2(98, 22), I18n.t("ui.world.scale", {"n": str(TILES), "t": time}), HORIZONTAL_ALIGNMENT_LEFT, size.x - 102, 16)

	func _write(font: Font, at: Vector2, text: String, side: HorizontalAlignment, width: float, height: int) -> void:
		draw_string_outline(font, at, text, side, width, height, 6, Palette.WOOD_DARK)
		draw_string(font, at, text, side, width, height, Palette.TEXT_SCENE)


## Bản đồ nhỏ: chấm các điểm và khung đang xem. Chạm để nhảy tới.
class Mini extends Control:
	const WIDTH: float = 210.0
	var _map: WorldMap
	var _plate: StyleBoxFlat = StyleBoxFlat.new()

	func _init(map: WorldMap) -> void:
		_map = map
		var whole: Vector2 = WorldMap.sheet_size()
		custom_minimum_size = Vector2(WIDTH, WIDTH * whole.y / whole.x)
		set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_LEFT)
		position += Vector2(14, -14)
		accessibility_name = I18n.t("ui.world.overview")
		_plate.bg_color = IsleChart.LAGOON.darkened(0.15)
		_plate.border_color = Palette.WOOD_DARK
		_plate.set_border_width_all(3)
		_plate.set_corner_radius_all(12)
		add_to_group(UiKit.KEEPS_DRAGS)

	func _ready() -> void:
		_map._scroll.get_h_scroll_bar().value_changed.connect(func(_value: float) -> void: queue_redraw())
		_map._scroll.get_v_scroll_bar().value_changed.connect(func(_value: float) -> void: queue_redraw())

	func _gui_input(event: InputEvent) -> void:
		if event is InputEventMouseButton and (event as InputEventMouseButton).pressed or event is InputEventMouseMotion and (event as InputEventMouseMotion).button_mask != 0:
			_map.look_at_point((event as InputEventMouse).position / _scale())
			accept_event()

	func _draw() -> void:
		var scale_by: float = _scale()
		draw_style_box(_plate, Rect2(Vector2.ZERO, size))
		for poi: WorldCatalog.Poi in WorldCatalog.p2().pois:
			var known: bool = _map._sheet._known.has(poi.id)
			draw_circle(WorldMap.place(poi.cell) * scale_by, 4.5 if known else 3.5, Palette.HONEY if known else Palette.FOG, true, -1.0, true)
		draw_rect(Rect2(_map.view().position * scale_by, _map.view().size * scale_by), Palette.TEXT_SCENE, false, 2.5)

	func _scale() -> float:
		return size.x / WorldMap.sheet_size().x
