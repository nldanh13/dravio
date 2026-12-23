class_name CraftScreen
extends GameWindow
## Công thức bên trái, nguyên liệu và số lượng bên phải. Tham số tùy chọn: `recipe` chọn sẵn.

const FILTERS: Array[String] = ["all", "gear", "item", "can"]

var _picked: String = ""
var _filter: String = "all"
var _quantity: int = 1


func _init() -> void:
	super("ui.craft.title")


func _ready() -> void:
	_picked = args.get("recipe", Catalog.p1().recipes[0].id)
	super()


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var columns: HBoxContainer = UiKit.row(20)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	var left: VBoxContainer = UiKit.column()
	columns.add_child(UiKit.share(left, 60))
	var captions: PackedStringArray = []
	for filter: String in FILTERS:
		captions.append(I18n.t("ui.craft.filter." + filter))
	var filters: HBoxContainer = UiKit.tabs(FILTERS, captions, _filter, _set_filter)
	for button: Button in filters.get_children():
		UiKit.flexible(button, 110)
	left.add_child(filters)
	var grid: GridContainer = GridContainer.new()
	grid.columns = 2
	grid.add_theme_constant_override("h_separation", 10)
	grid.add_theme_constant_override("v_separation", 10)
	for recipe: Catalog.Recipe in Catalog.p1().recipes:
		if _shown(recipe, state):
			grid.add_child(_card(recipe, state))
	if grid.get_child_count() == 0:
		grid.free()
		left.add_child(UiKit.label(I18n.t("ui.craft.empty"), "SoftLabel"))
		left.add_child(UiKit.spacer())
	else:
		left.add_child(keep_scroll("recipes_" + _filter, grid))
	var right: VBoxContainer = UiKit.column(10)
	columns.add_child(UiKit.share(UiKit.panel("CardPanel", right), 40))
	_detail(right, state, Catalog.p1().recipe(_picked))


func _shown(recipe: Catalog.Recipe, state: IslandState) -> bool:
	match _filter:
		"gear": return not recipe.gear.is_empty()
		"item": return recipe.gear.is_empty()
		"can": return CraftRules.block(recipe, state).is_empty()
		_: return true


static func _glyph(recipe: Catalog.Recipe, side: float) -> Glyph:
	if recipe.gear.is_empty():
		return Glyph.of_item(Catalog.p1().item(recipe.item), side)
	var def: Catalog.Gear = Catalog.p1().gear(recipe.gear)
	return Glyph.of_gear(def.slot, def.rarity, side)


func _card(recipe: Catalog.Recipe, state: IslandState) -> Control:
	var line: HBoxContainer = UiKit.row(10)
	line.add_child(_glyph(recipe, 56))
	var block: String = CraftRules.block(recipe, state)
	var note: String = block if not block.is_empty() else I18n.t("ui.craft.can_make", {"n": I18n.number(CraftRules.craftable(recipe, state))})
	line.add_child(UiKit.caption(CraftRules.output_name(recipe), UiKit.label(note, "SoftLabel")))
	var node: Button = UiKit.cell(line, _pick.bind(recipe.id), recipe.id == _picked, 10)
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return node


func _detail(side: VBoxContainer, state: IslandState, recipe: Catalog.Recipe) -> void:
	var most: int = CraftRules.max_quantity(recipe, state)
	_quantity = clampi(_quantity, 1, most)
	var info: VBoxContainer = UiKit.column(8)
	info.add_child(_glyph(recipe, 96))
	info.add_child(UiKit.label("%s ×%d" % [CraftRules.output_name(recipe), recipe.qty * _quantity], "HeadingLabel", HORIZONTAL_ALIGNMENT_CENTER))
	if not recipe.gear.is_empty():
		info.add_child(UiKit.label(DragonGearTab.stat_text(Catalog.p1().gear(recipe.gear), 0), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
	info.add_child(UiKit.label(I18n.t("ui.craft.inputs"), "HeadingLabel"))
	for id: String in recipe.inputs:
		var need: int = recipe.inputs[id] * _quantity
		var have: int = state.item_count(id)
		var line: HBoxContainer = UiKit.row(8)
		line.add_child(Glyph.of_item(Catalog.p1().item(id), 34))
		var name: Label = UiKit.paragraph(I18n.name_of(Catalog.p1().item_name(id)), "SoftLabel")
		line.add_child(name)
		line.add_child(UiKit.label("%s / %s" % [I18n.number(have), I18n.number(need)], "NumberLabel" if have >= need else "ErrorLabel"))
		info.add_child(line)
	if recipe.gold > 0:
		var gold: Dictionary[String, int] = {"gold": recipe.gold * _quantity}
		info.add_child(UiKit.amounts(gold, state))
	side.add_child(keep_scroll("recipe", info))
	var block: String = CraftRules.block(recipe, state)
	if block.is_empty():
		side.add_child(UiKit.stepper(_quantity, most, _set_quantity))
	else:
		side.add_child(UiKit.paragraph(block, "ErrorLabel"))
	var craft: Button = UiKit.button(I18n.t("ui.craft.confirm"), _ask.bind(recipe), "PrimaryButton")
	craft.disabled = not block.is_empty()
	side.add_child(craft)


func _ask(recipe: Catalog.Recipe) -> void:
	var quantity: int = _quantity
	confirm(I18n.t("ui.craft.confirm_title"), func(column: VBoxContainer) -> void:
		var spend: PackedStringArray = []
		for id: String in recipe.inputs:
			spend.append("%s ×%s" % [I18n.name_of(Catalog.p1().item_name(id)), I18n.number(recipe.inputs[id] * quantity)])
		if recipe.gold > 0:
			spend.append("%s %s" % [I18n.number(recipe.gold * quantity), I18n.t("res.gold")])
		column.add_child(UiKit.paragraph(I18n.t("ui.craft.confirm_body", {"spend": ", ".join(spend), "out": "%s ×%d" % [CraftRules.output_name(recipe), recipe.qty * quantity]}), "NumberLabel")),
		I18n.t("ui.craft.confirm"), Session.send.bind(CraftRules.CONFIRM, "", CraftRules.payload(recipe, quantity)))


func _set_quantity(value: int) -> void:
	_quantity = value
	render()


func _set_filter(filter: String) -> void:
	_filter = filter
	render()


func _pick(id: String) -> void:
	_picked = id
	_quantity = 1
	render()
