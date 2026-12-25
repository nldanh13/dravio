class_name LayoutEditScreen
extends GameWindow
## Sửa một bố cục đang cất (D03-Detail §3): dời công trình, vuốt để vẽ đường, chạm để đặt trang trí đã có. Mỗi lần sửa được lưu ngay;
## hòn đảo đang chơi không đổi cho tới khi bấm Dùng. Tham số: `slot`.

const MAP_SIDE: float = 500.0
const STEPS: Dictionary[String, Vector2i] = {"back": Vector2i.LEFT, "up": Vector2i.UP, "down": Vector2i.DOWN, "next": Vector2i.RIGHT}

const TABS: Array[String] = ["buildings", "roads", "decor"]

var _tab: String = TABS[0]
var _chosen: String = ""
## Loại trang trí sẽ đặt khi chạm đất.
var _piece: String = ""
var _error: String = ""
var _map: LayoutMap


func _init() -> void:
	super("ui.layout.edit")


func _ready() -> void:
	Session.command_rejected.connect(_on_rejected)
	super()


func _title_text() -> String:
	return I18n.t("ui.layout.edit_title", {"name": LayoutScreen._name(_slot())})


## Màn này thay chỗ danh sách bố cục trên ngăn xếp hai lớp, nên lùi là mở lại danh sách đó.
func on_back() -> bool:
	if not super():
		Router.open("layouts")
	return true


func _slot() -> int:
	return args.get("slot", 0)


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var plan: LayoutRules.Plan = state.layout_plans.get(_slot())
	if plan == null or _slot() == state.layout_active:
		Router.back.call_deferred()
		return
	var columns: HBoxContainer = UiKit.row(20)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	# Bản đồ lấy trọn chiều cao còn lại và luôn vuông.
	var square: AspectRatioContainer = AspectRatioContainer.new()
	square.size_flags_vertical = Control.SIZE_EXPAND_FILL
	square.custom_minimum_size.x = MAP_SIDE
	_map = LayoutMap.new(plan, state, 0.0).editable(state, _chosen)
	_map.size_flags_vertical = Control.SIZE_FILL
	_map.accessibility_name = I18n.t(title_key)
	_map.brush = _tab == "roads"
	_map.tapped.connect(_on_tap)
	_map.stroked.connect(_on_stroke)
	square.add_child(_map)
	columns.add_child(square)
	var side: VBoxContainer = UiKit.column(12)
	side.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	columns.add_child(side)
	var line: HBoxContainer = UiKit.row(8)
	for tab: String in TABS:
		if tab != "decor" or not _owned_decor(plan, state).is_empty():
			line.add_child(UiKit.flexible(UiKit.tab(I18n.t("ui.layout.tab." + tab), tab == _tab, _set_tab.bind(tab), 90), 90))
	side.add_child(line)
	var content: VBoxContainer = UiKit.column(12)
	match _tab:
		"roads": content.add_child(UiKit.paragraph(I18n.t("ui.layout.edit_road", {"n": str(LayoutRules.roads_left(plan, state))}), "NumberLabel"))
		"decor": _draw_decor(content, plan, state)
		_: _draw_buildings(content, plan, state)
	if not _error.is_empty():
		content.add_child(UiKit.paragraph(_error, "ErrorLabel"))
	content.add_child(UiKit.paragraph(I18n.t("ui.layout.edit_note"), "SoftLabel"))
	side.add_child(keep_scroll("edit_" + _tab, content))


func _draw_buildings(content: VBoxContainer, plan: LayoutRules.Plan, state: IslandState) -> void:
	var chosen: BuildingState = state.building(_chosen) if not _chosen.is_empty() else null
	if chosen == null:
		content.add_child(UiKit.paragraph(I18n.t("ui.layout.edit_pick"), "NumberLabel"))
	else:
		content.add_child(UiKit.label(_building_name(chosen), "HeadingLabel"))
		content.add_child(UiKit.paragraph(I18n.t("ui.layout.edit_put"), "NumberLabel"))
		if plan.buildings.has(chosen.id):
			content.add_child(_steps(plan, chosen, state))
	var missing: Array[BuildingState] = state.buildings.filter(func(building: BuildingState) -> bool: return not plan.buildings.has(building.id))
	if not missing.is_empty():
		content.add_child(UiKit.paragraph(I18n.t("ui.layout.edit_missing"), "SoftLabel"))
		for building: BuildingState in missing:
			content.add_child(UiKit.tab(_building_name(building), building.id == _chosen, _choose.bind(building.id), 0))


## Những món người chơi có, kể cả món đang bày trên đảo, vì bản vẽ dùng chung tài sản.
static func _owned_decor(plan: LayoutRules.Plan, state: IslandState) -> Array[String]:
	return Catalog.p1().decorations.map(func(kind: Catalog.DecorKind) -> String: return kind.id).filter(func(id: String) -> bool:
		return LayoutRules.decor_left(plan, id, state) > 0 or plan.decor.values().has(id)) as Array[String]


func _draw_decor(content: VBoxContainer, plan: LayoutRules.Plan, state: IslandState) -> void:
	content.add_child(UiKit.paragraph(I18n.t("ui.layout.edit_decor"), "NumberLabel"))
	var flow: HFlowContainer = HFlowContainer.new()
	flow.add_theme_constant_override("h_separation", 8)
	flow.add_theme_constant_override("v_separation", 8)
	for id: String in _owned_decor(plan, state):
		var left: int = LayoutRules.decor_left(plan, id, state)
		var cell: VBoxContainer = UiKit.column(0)
		var picture: TextureRect = UiKit.image(DecorModel.icon(id), 64)
		picture.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
		cell.add_child(picture)
		cell.add_child(UiKit.label("×%d" % left, "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER))
		var node: Button = UiKit.cell(cell, _choose_piece.bind(id), id == _piece, 6)
		node.accessibility_name = "%s ×%d" % [DecorRules.name_of(id), left]
		node.disabled = left <= 0
		flow.add_child(node)
	content.add_child(flow)


## Bốn nút nhích một ô, cho ngón tay to và chỗ chật.
func _steps(plan: LayoutRules.Plan, building: BuildingState, state: IslandState) -> Control:
	var line: HBoxContainer = UiKit.row(8)
	for way: String in STEPS:
		var to: Vector2i = plan.buildings[building.id] + STEPS[way]
		var step: Button = UiKit.glyph_button(way, "ui.layout.step." + way, _put.bind(to))
		step.custom_minimum_size.x = 64
		step.disabled = not LayoutRules.can_put(plan, building, to, state)
		line.add_child(step)
	return line


static func _building_name(building: BuildingState) -> String:
	return I18n.name_of(Catalog.p1().building(building.type_id).name)


func _set_tab(tab: String) -> void:
	_tab = tab
	_error = ""
	render()


func _choose_piece(id: String) -> void:
	_piece = "" if id == _piece else id
	_error = ""
	render()


func _on_stroke(stroke: Array[Vector2i]) -> void:
	var plan: LayoutRules.Plan = Session.state.layout_plans.get(_slot())
	var cells: Array[Vector2i] = LayoutRules.road_cells(plan, stroke, Session.state)
	if not cells.is_empty():
		_error = ""
		Session.send(LayoutRules.EDIT, str(_slot()), LayoutRules.road_payload(cells, not plan.roads.has(cells[0])))
		return
	_error = I18n.t("ui.layout.edit_no_road") if LayoutRules.roads_left(plan, Session.state) <= 0 else I18n.error_text("CELL_OCCUPIED")
	render()


## Chạm một món là gỡ nó khỏi bản vẽ; đang chọn một loại mà chạm đất thì đặt loại đó.
func _tap_decor(plan: LayoutRules.Plan, cell: Vector2i) -> void:
	var here: Vector2i = LayoutRules.decor_at(plan, cell)
	if here.x >= 0:
		_error = ""
		Session.send(LayoutRules.EDIT, str(_slot()), LayoutRules.decor_payload("", here))
	elif not _piece.is_empty():
		if LayoutRules.can_decorate(plan, _piece, cell, Session.state):
			_error = ""
			Session.send(LayoutRules.EDIT, str(_slot()), LayoutRules.decor_payload(_piece, cell))
			return
		_error = I18n.error_text("CELL_OCCUPIED")
		render()


func _choose(id: String) -> void:
	_chosen = id
	_error = ""
	render()


## Chạm một công trình là chọn nó; đang chọn mà chạm đất thì dời tâm nó tới đó.
func _on_tap(cell: Vector2i) -> void:
	var state: IslandState = Session.state
	var plan: LayoutRules.Plan = state.layout_plans.get(_slot())
	if _tab == "decor":
		_tap_decor(plan, cell)
		return
	var here: BuildingState = LayoutRules.building_at(plan, cell, state)
	if _chosen.is_empty() or here != null and here.id != _chosen and LayoutRules.area(here, plan.buildings[here.id]).has_point(cell):
		_choose(here.id if here != null else "")
		return
	_put(cell - Vector2i.ONE * (Catalog.p1().building(state.building(_chosen).type_id).footprint / 2))


func _put(cell: Vector2i) -> void:
	var state: IslandState = Session.state
	var building: BuildingState = state.building(_chosen)
	var plan: LayoutRules.Plan = state.layout_plans.get(_slot())
	if plan.buildings.get(_chosen, Vector2i(-1, -1)) == cell:
		return
	_error = "" if LayoutRules.can_put(plan, building, cell, state) else I18n.error_text("CELL_OCCUPIED")
	if _error.is_empty():
		Session.send(LayoutRules.EDIT, str(_slot()), LayoutRules.edit_payload(_chosen, cell))
	else:
		render()


func _on_rejected(code: String) -> void:
	_error = I18n.error_text(code)
	render()
