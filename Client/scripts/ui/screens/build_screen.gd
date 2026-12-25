class_name BuildScreen
extends GameWindow

signal chosen(def: Catalog.Building)
signal roads_wanted
signal decoration_chosen(kind: Catalog.DecorKind)

const BUILDINGS: String = "buildings"
const DECOR: String = "decor"

var _tab: String = BUILDINGS
## Công trình vừa mở khóa từ lần xem trước.
var _fresh: Dictionary[String, bool] = {}


func _init() -> void:
	super("ui.catalog.title")


func _ready() -> void:
	if Session.state != null:
		_fresh = SeenItems.first_look("buildings", Session.state, BuildRules.unlocked(Session.state))
	super()


func _chip_text() -> String:
	return I18n.t("ui.catalog.builders", {"free": str(Session.state.free_builders()), "total": str(Session.state.account.builders_owned)})


func _spends() -> Array[String]:
	return ["gold", "wood", "stone"]


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	if DecorRules.is_open(state):
		var captions: PackedStringArray = [I18n.t("ui.catalog.tab.buildings"), I18n.t("ui.catalog.tab.decor")]
		var line: HBoxContainer = UiKit.tabs([BUILDINGS, DECOR] as Array[String], captions, _tab, _set_tab, 200)
		body.add_child(line)
		_add_layouts(line, state)
		if _tab == DECOR:
			body.add_child(keep_scroll(DECOR, _decorations(state)))
			return
	elif LayoutRules.is_open(state):
		var line: HBoxContainer = UiKit.row()
		body.add_child(line)
		_add_layouts(line, state)
	var grid: GridContainer = _grid(3)
	# Xây được lên trước, rồi thiếu điều kiện tạm thời, cuối cùng là khóa hoặc đủ số.
	var groups: Array[Array] = [[], [], []]
	for def: Catalog.Building in Catalog.p1().buildings:
		if def.prebuilt or not BuildRules.is_open(def, state):
			continue
		var error: String = BuildRules.build_error(def, state)
		if BuildRules.can_queue_new(def, state):
			error = ""
		groups[0 if error.is_empty() else 2 if error == "HQ_LOCKED" or error == "MAX_OWNED" else 1].append(_card(def, error, state))
	if RoadRules.is_open(state):
		groups[1].append(_road_card(state))
	for group: Array in groups:
		for card: Control in group:
			grid.add_child(card)
	body.add_child(keep_scroll("buildings", grid))


## Lối vào bố cục đảo, ở cuối hàng tab.
func _add_layouts(line: HBoxContainer, state: IslandState) -> void:
	if not LayoutRules.is_open(state):
		return
	var gap: Control = Control.new()
	gap.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	line.add_child(gap)
	line.add_child(UiKit.button(I18n.t("ui.layout.title"), Router.open.bind("layouts")))


func _set_tab(id: String) -> void:
	_tab = id
	_render(Session.state)


func _grid(columns: int) -> GridContainer:
	var grid: GridContainer = GridContainer.new()
	grid.columns = UiKit.columns(columns)
	grid.add_theme_constant_override("h_separation", 12)
	grid.add_theme_constant_override("v_separation", 12)
	return grid


## Mỗi bộ sáu món trên một hàng; cả ô là nút. Tên bộ đã ở đầu hàng nên ô chỉ ghi loại.
func _decorations(state: IslandState) -> Control:
	var list: VBoxContainer = UiKit.column()
	var all: Array[Catalog.DecorKind] = Catalog.p1().decorations
	for at: int in DecorRules.SETS.size():
		list.add_child(UiKit.section(I18n.t("ui.decor.set." + DecorRules.SETS[at])))
		var grid: GridContainer = _grid(DecorRules.PER_SET)
		for kind: Catalog.DecorKind in all.slice(at * DecorRules.PER_SET, (at + 1) * DecorRules.PER_SET):
			grid.add_child(_piece(kind, state))
		list.add_child(grid)
	return list


func _piece(kind: Catalog.DecorKind, state: IslandState) -> Control:
	var error: String = DecorRules.error(kind, state)
	var locked: bool = error == "HQ_LOCKED" or error == "FEATURE_LOCKED"
	var content: VBoxContainer = UiKit.column(4)
	var picture: TextureRect = UiKit.image(DecorModel.icon(kind.id), 112)
	picture.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	picture.modulate = Color(0.75, 0.72, 0.68, 0.8) if locked else Color.WHITE
	content.add_child(picture)
	var title: Label = UiKit.trimmed(UiKit.label(DecorRules.kind_name(kind.id), "", HORIZONTAL_ALIGNMENT_CENTER))
	content.add_child(title)
	if state.decor_kept.has(kind.id):
		content.add_child(UiKit.label(I18n.t("ui.decor.kept", {"n": str(state.decor_kept[kind.id])}), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
	elif error == "HQ_LOCKED":
		content.add_child(UiKit.label(I18n.t("ui.catalog.locked", {"n": str(kind.hq)}), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
	else:
		var cost: HBoxContainer = UiKit.amounts({"gold": kind.gold}, state)
		cost.alignment = BoxContainer.ALIGNMENT_CENTER
		content.add_child(cost)
	var node: Button
	if error == "INSUFFICIENT":
		node = UiKit.cell(content, Router.open.bind("shortage", {"cost": {"gold": kind.gold} as Dictionary[String, int]}))
	else:
		node = UiKit.cell(content, decoration_chosen.emit.bind(kind))
		node.disabled = not error.is_empty()
	node.accessibility_name = DecorRules.name_of(kind.id)
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return node


func _card(def: Catalog.Building, error: String, state: IslandState) -> Control:
	var owned: int = state.count_of_type(def.id)
	var locked: bool = error == "HQ_LOCKED" or error == "MAX_OWNED"
	var content: HBoxContainer = UiKit.row(12)
	var art: TextureRect = UiKit.image(Art.building(def.id), 112)
	art.modulate = Color(0.75, 0.72, 0.68, 0.8) if locked else Color.WHITE
	content.add_child(art)
	var info: VBoxContainer = UiKit.column(6)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	var title: Label = UiKit.label(I18n.name_of(def.name), "HeadingLabel")
	title.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	title.custom_minimum_size.x = 150
	info.add_child(title)
	var action: Button = UiKit.button(I18n.t("ui.catalog.build"), chosen.emit.bind(def))
	action.disabled = not error.is_empty()
	if error == "INSUFFICIENT":
		action.free()
		action = ShortageView.button(def.build_cost(owned))
	elif BuildRules.can_queue_new(def, state):
		action.text = I18n.t("ui.queue.add")
	match error:
		"MAX_OWNED":
			info.add_child(UiKit.label(I18n.t("ui.catalog.built", {"a": str(owned), "b": str(def.max_instances)}), "SoftLabel"))
			action.text = I18n.t("ui.catalog.full")
		"HQ_LOCKED":
			var need: int = def.unlock_hq if owned == 0 else def.second_hq
			action.text = I18n.t("ui.catalog.locked", {"n": str(need)})
		_:
			var cost: Dictionary[String, int] = def.build_cost(owned)
			info.add_child(UiKit.label(I18n.t("ui.catalog.free"), "NumberLabel") if cost.is_empty() else _costs(cost, state))
			info.add_child(UiKit.label(BuildRules.time_text(def, state), "SoftLabel"))
			if error == "NO_BUILDER":
				info.add_child(UiKit.paragraph(I18n.error_text(error), "ErrorLabel"))
	var card: PanelContainer = _finish(content, info, action)
	if _fresh.has(def.id) and owned == 0:
		# Khung tự kéo con ra hết cỡ, nên nhãn đứng trong một lớp trống phủ lên thẻ.
		var layer: Control = Control.new()
		layer.mouse_filter = Control.MOUSE_FILTER_IGNORE
		layer.add_child(UiKit.new_mark())
		card.add_child(layer)
	return card


## Giá ba thứ dài hơn ô thì xuống dòng, không đẩy cả cửa sổ rộng ra.
static func _costs(cost: Dictionary[String, int], state: IslandState) -> HFlowContainer:
	var flow: HFlowContainer = HFlowContainer.new()
	flow.add_theme_constant_override("h_separation", 12)
	var line: HBoxContainer = UiKit.amounts(cost, state)
	for pair: Node in line.get_children():
		line.remove_child(pair)
		flow.add_child(pair)
	line.free()
	return flow


## Đường lát theo ô nên mở chế độ vẽ thay vì đặt một vật (S24 §1.2).
func _road_card(state: IslandState) -> Control:
	var era: int = ResearchRules.era(state)
	var content: HBoxContainer = UiKit.row(12)
	content.add_child(Glyph.new("road", Color("ad976f"), 112))
	var info: VBoxContainer = UiKit.column(6)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	info.add_child(UiKit.label(RoadRules.name_of(era), "HeadingLabel"))
	var cost: HBoxContainer = UiKit.amounts({"gold": Catalog.p1().road_prices[era - 1]}, state)
	cost.add_child(UiKit.label(I18n.t("ui.road.each"), "SoftLabel"))
	info.add_child(cost)
	return _finish(content, info, UiKit.button(I18n.t("ui.road.lay"), roads_wanted.emit))


func _finish(content: HBoxContainer, info: VBoxContainer, action: Button) -> PanelContainer:
	info.add_child(UiKit.flexible(action))
	content.add_child(info)
	var card: PanelContainer = UiKit.panel("CardPanel", content)
	card.custom_minimum_size.y = 172
	card.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return card
