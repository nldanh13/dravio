class_name CraftScreen
extends GameWindow
## Công thức bên trái, nguyên liệu và số lượng bên phải. Tham số tùy chọn: `recipe` chọn sẵn.

const FILTERS: Array[String] = ["all", "gear", "item", "can"]
const NEEDS_SHOWN: int = 2

var _picked: String = ""
var _filter: String = "all"
var _quantity: int = 1
var _dialog_valid: Callable


func _init() -> void:
	super("ui.craft.title")


func _ready() -> void:
	_picked = args.get("recipe", "")
	super()


func _spends() -> Array[String]:
	return ["gold"]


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
	var gift: ForgeRules.Gift = ForgeRules.shown_gift(state)
	if gift != null:
		left.add_child(_gift(gift))
	# Lưới, thẻ chi tiết và hộp xác nhận cùng dùng danh sách sau khi lọc.
	var recipes: Array[Catalog.Recipe] = CraftRules.ordered(state).filter(_shown.bind(state))
	if not recipes.has(Catalog.p1().recipe(_picked)):
		close_dialog()
		_quantity = 1
		_picked = recipes[0].id if not recipes.is_empty() else ""
	elif _dialog != null and _dialog_valid.is_valid() and not _dialog_valid.call():
		# Công thức vẫn hiện nhưng số lượng đã hỏi hoặc món định mặc có thể đã hết.
		close_dialog()
	if recipes.is_empty():
		left.add_child(UiKit.label(I18n.t("ui.craft.empty"), "SoftLabel"))
		left.add_child(UiKit.spacer())
		return
	var grid: GridContainer = GridContainer.new()
	grid.columns = UiKit.columns(2)
	grid.add_theme_constant_override("h_separation", 10)
	grid.add_theme_constant_override("v_separation", 10)
	for recipe: Catalog.Recipe in recipes:
		grid.add_child(_card(recipe, state))
	left.add_child(keep_scroll("recipes_" + _filter, grid))
	var right: VBoxContainer = UiKit.column(10)
	columns.add_child(UiKit.share(UiKit.panel("CardPanel", right), 40))
	_detail(right, state, Catalog.p1().recipe(_picked))


## Quà chế tạo: hình, việc cần làm và nút khi đã đủ.
static func _gift(gift: ForgeRules.Gift) -> Control:
	var line: HBoxContainer = UiKit.row(10)
	line.add_child(UiKit.item(Catalog.p1().item(gift.item), 44))
	line.add_child(UiKit.caption(gift.title, UiKit.paragraph(gift.note, "SoftLabel", 60)))
	if not gift.endpoint.is_empty():
		var button: Button = UiKit.button(I18n.t("ui.forge.use" if gift.endpoint == ForgeRules.UNLOCK else "ui.forge.claim"), Session.send.bind(gift.endpoint, gift.target))
		button.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		line.add_child(button)
	var card: PanelContainer = UiKit.panel("CardPanel", line)
	return card


func _shown(recipe: Catalog.Recipe, state: IslandState) -> bool:
	match _filter:
		"gear": return not recipe.gear.is_empty()
		"item": return recipe.gear.is_empty()
		"can": return CraftRules.block(recipe, state).is_empty()
		_: return true


static func _picture(recipe: Catalog.Recipe, side: float) -> Control:
	if recipe.gear.is_empty():
		return UiKit.item(Catalog.p1().item(recipe.item), side)
	var def: Catalog.Gear = Catalog.p1().gear(recipe.gear)
	return UiKit.gear(def, side)


func _card(recipe: Catalog.Recipe, state: IslandState) -> Control:
	var line: HBoxContainer = UiKit.row(10)
	line.add_child(_picture(recipe, 56))
	var block: String = CraftRules.block(recipe, state)
	var note: Control
	if block.is_empty():
		var ready: Label = UiKit.label(I18n.t("ui.craft.can_make", {"n": I18n.number(CraftRules.craftable(recipe, state))}), "NumberLabel")
		ready.add_theme_color_override("font_color", Contrast.ink(Palette.SUCCESS_TEXT))
		note = UiKit.trimmed(ready)
	elif CraftRules.is_open(recipe, state):
		note = _needs(recipe, state)
	else:
		note = UiKit.trimmed(UiKit.label(block, "SoftLabel"))
	line.add_child(UiKit.caption(CraftRules.output_name(recipe), note))
	var node: Button = UiKit.cell(line, _pick.bind(recipe.id), recipe.id == _picked, 10)
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return node


## Nguyên liệu thành hình và "có/cần", số thiếu hiện đỏ và đứng trước. Thẻ chỉ đủ chỗ cho [constant NEEDS_SHOWN] món, phần chi tiết ghi đủ.
static func _needs(recipe: Catalog.Recipe, state: IslandState) -> HBoxContainer:
	var line: HBoxContainer = UiKit.row(12)
	var ids: Array[String] = recipe.inputs.keys()
	var short: Array[String] = ids.filter(func(id: String) -> bool: return state.item_count(id) < recipe.inputs[id])
	ids = short + ids.filter(func(id: String) -> bool: return not short.has(id))
	for id: String in ids.slice(0, NEEDS_SHOWN):
		var pair: HBoxContainer = UiKit.row(4)
		pair.add_child(UiKit.item(Catalog.p1().item(id), 24))
		var have: int = state.item_count(id)
		pair.add_child(UiKit.label("%s/%d" % [I18n.compact(have), recipe.inputs[id]], "SoftLabel" if have >= recipe.inputs[id] else "ErrorLabel"))
		line.add_child(pair)
	if ids.size() > NEEDS_SHOWN:
		line.add_child(UiKit.label("+%d" % (ids.size() - NEEDS_SHOWN), "SoftLabel"))
	return line


## Nơi kiếm món đang thiếu đầu tiên và nút dẫn tới đó.
static func _where(recipe: Catalog.Recipe, state: IslandState) -> Control:
	for id: String in recipe.inputs:
		if state.item_count(id) >= recipe.inputs[id]:
			continue
		for source: Catalog.ItemSource in BagRules.sources(Catalog.p1().item(id), state):
			var place: BagRules.Place = BagRules.place(source, Catalog.p1().item(id), state)
			if place != null and place.screen != "craft":
				return BagScreen.source_row(source, Catalog.p1().item(id), state)
	return null


func _detail(side: VBoxContainer, state: IslandState, recipe: Catalog.Recipe) -> void:
	var most: int = CraftRules.max_quantity(recipe, state)
	_quantity = clampi(_quantity, 1, most)
	var info: VBoxContainer = UiKit.column(6)
	info.add_child(_picture(recipe, 76))
	info.add_child(UiKit.label("%s ×%d" % [CraftRules.output_name(recipe), recipe.qty * _quantity], "HeadingLabel", HORIZONTAL_ALIGNMENT_CENTER))
	if not recipe.gear.is_empty():
		info.add_child(UiKit.label(DragonGearTab.stat_text(Catalog.p1().gear(recipe.gear), 0), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var made: Catalog.Gear = Catalog.p1().gear(recipe.gear)
	if made != null and made.lines > 0:
		var extras: PackedStringArray = [I18n.t("ui.forge.lines", {"n": str(made.lines)})]
		if made.sockets > 0:
			extras.append(I18n.t("ui.forge.sockets", {"n": str(made.sockets)}))
		info.add_child(UiKit.centred(" · ".join(extras), "NumberLabel"))
	for id: String in recipe.inputs:
		var need: int = recipe.inputs[id] * _quantity
		var have: int = state.item_count(id)
		var line: HBoxContainer = UiKit.row(8)
		line.add_child(UiKit.item(Catalog.p1().item(id), 34))
		var name: Label = UiKit.paragraph(I18n.name_of(Catalog.p1().item_name(id)), "SoftLabel")
		line.add_child(name)
		line.add_child(UiKit.label("%s / %s" % [I18n.number(have), I18n.number(need)], "NumberLabel" if have >= need else "ErrorLabel"))
		info.add_child(line)
	if recipe.gold > 0:
		var gold: Dictionary[String, int] = {"gold": recipe.gold * _quantity}
		var cost: HBoxContainer = UiKit.amounts(gold, state)
		cost.alignment = BoxContainer.ALIGNMENT_CENTER
		info.add_child(cost)
	var where: Control = _where(recipe, state) if CraftRules.is_open(recipe, state) else null
	if where != null:
		info.add_child(where)
	var about: String = "ui.gear.about." + (Catalog.p1().gear(recipe.gear).stat if not recipe.gear.is_empty() else "")
	if I18n.has_key(about):
		info.add_child(UiKit.centred(I18n.t(about), "SoftLabel"))
	if made != null and made.lines > 0:
		info.add_child(UiKit.centred(ForgeRules.pool_text(made), "SoftLabel"))
		info.add_child(UiKit.centred(ForgeRules.odds_text(), "SoftLabel"))
	side.add_child(keep_scroll("recipe", info))
	var block: String = CraftRules.block(recipe, state)
	if block.is_empty():
		side.add_child(UiKit.stepper(_quantity, most, _set_quantity))
	else:
		side.add_child(UiKit.centred(block, "ErrorLabel"))
	var craft: Button = UiKit.button(I18n.t("ui.craft.confirm"), _ask.bind(recipe), "PrimaryButton")
	craft.disabled = not block.is_empty()
	var spare: GearState = GearRules.spare(state, recipe.gear) if made != null else null
	if spare == null:
		side.add_child(craft)
		return
	var actions: HBoxContainer = UiKit.row(8)
	actions.add_child(UiKit.flexible(UiKit.button(I18n.t("ui.craft.wear"), _dress.bind(spare.id, made)), 120))
	actions.add_child(UiKit.flexible(craft, 120))
	side.add_child(actions)


## Món vừa làm mặc được ngay, không phải tìm lại trong hồ sơ rồng.
func _dress(gear_id: String, def: Catalog.Gear) -> void:
	_dialog_valid = _is_spare.bind(gear_id, def)
	pick_dragon(I18n.t("ui.craft.wear_title", {"item": I18n.name_of(def.name)}), GearRules.wearers(Session.state, def),
		func(dragon: DragonState) -> String: return GearRules.equip_block(dragon, def),
		_equip.bind(gear_id, def))


func _is_spare(gear_id: String, def: Catalog.Gear) -> bool:
	var gear: GearState = Session.state.gear_by_id(gear_id)
	return gear != null and gear.def_id == def.id and gear.dragon_id.is_empty()


func _equip(chosen: DragonState, gear_id: String, def: Catalog.Gear) -> bool:
	var dragon: DragonState = Session.state.dragon(chosen.id)
	if not _is_spare(gear_id, def) or dragon == null or not GearRules.equip_block(dragon, def).is_empty():
		return true # Đóng mà không gửi nếu đảo đổi trong lúc nhấn.
	return Session.send(GearRules.EQUIP, "", GearRules.equip_payload(dragon, Session.state.gear_by_id(gear_id), def))


func _ask(recipe: Catalog.Recipe) -> void:
	var quantity: int = _quantity
	_dialog_valid = _can_confirm.bind(recipe, quantity)
	confirm(I18n.t("ui.craft.confirm_title"), func(column: VBoxContainer) -> void:
		var spend: PackedStringArray = []
		for id: String in recipe.inputs:
			spend.append("%s ×%s" % [I18n.name_of(Catalog.p1().item_name(id)), I18n.number(recipe.inputs[id] * quantity)])
		if recipe.gold > 0:
			spend.append("%s %s" % [I18n.number(recipe.gold * quantity), I18n.t("res.gold")])
		column.add_child(UiKit.paragraph(I18n.t("ui.craft.confirm_body", {"spend": ", ".join(spend), "out": "%s ×%d" % [CraftRules.output_name(recipe), recipe.qty * quantity]}), "NumberLabel")),
		I18n.t("ui.craft.confirm"), _make.bind(recipe, quantity))


func _can_confirm(recipe: Catalog.Recipe, quantity: int) -> bool:
	return _picked == recipe.id and _quantity == quantity and CraftRules.block(recipe, Session.state).is_empty() and quantity <= CraftRules.max_quantity(recipe, Session.state)


func _make(recipe: Catalog.Recipe, quantity: int) -> bool:
	if not _can_confirm(recipe, quantity):
		return true
	return Session.send(CraftRules.CONFIRM, "", CraftRules.payload(recipe, quantity))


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
