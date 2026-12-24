class_name LayoutEditScreen
extends GameWindow
## Sửa một bố cục đang cất (D03-Detail §3): chạm công trình rồi chạm chỗ mới, hoặc nhích từng ô. Mỗi lần dời được lưu ngay;
## hòn đảo đang chơi không đổi cho tới khi bấm Dùng. Tham số: `slot`.

const MAP_SIDE: float = 500.0
const STEPS: Dictionary[String, Vector2i] = {"back": Vector2i.LEFT, "up": Vector2i.UP, "down": Vector2i.DOWN, "next": Vector2i.RIGHT}

var _chosen: String = ""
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
	_map.tapped.connect(_on_tap)
	square.add_child(_map)
	columns.add_child(square)
	var side: VBoxContainer = UiKit.column(12)
	side.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	columns.add_child(side)
	var chosen: BuildingState = state.building(_chosen) if not _chosen.is_empty() else null
	var content: VBoxContainer = UiKit.column(12)
	if chosen == null:
		content.add_child(UiKit.paragraph(I18n.t("ui.layout.edit_pick"), "NumberLabel"))
	else:
		content.add_child(UiKit.label(_building_name(chosen), "HeadingLabel"))
		content.add_child(UiKit.paragraph(I18n.t("ui.layout.edit_put"), "NumberLabel"))
		if plan.buildings.has(chosen.id):
			content.add_child(_steps(plan, chosen, state))
	if not _error.is_empty():
		content.add_child(UiKit.paragraph(_error, "ErrorLabel"))
	var missing: Array[BuildingState] = state.buildings.filter(func(building: BuildingState) -> bool: return not plan.buildings.has(building.id))
	if not missing.is_empty():
		content.add_child(UiKit.paragraph(I18n.t("ui.layout.edit_missing"), "SoftLabel"))
		for building: BuildingState in missing:
			content.add_child(UiKit.tab(_building_name(building), building.id == _chosen, _choose.bind(building.id), 0))
	content.add_child(UiKit.paragraph(I18n.t("ui.layout.edit_note"), "SoftLabel"))
	side.add_child(keep_scroll("edit", content))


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


func _choose(id: String) -> void:
	_chosen = id
	_error = ""
	render()


## Chạm một công trình là chọn nó; đang chọn mà chạm đất thì dời tâm nó tới đó.
func _on_tap(cell: Vector2i) -> void:
	var state: IslandState = Session.state
	var plan: LayoutRules.Plan = state.layout_plans.get(_slot())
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
