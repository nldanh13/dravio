class_name DragonGearTab
extends RefCounted
## Tab Trang bị của hồ sơ rồng: ba ô, ba bộ đã lưu, các món hợp ô đang chọn và cường hóa.

var _window: DragonScreen
var _slot: String = GearRules.SLOTS[0]
var _picked: String = ""


func _init(window: DragonScreen) -> void:
	_window = window


func draw(side: VBoxContainer, main: VBoxContainer, dragon: DragonState, state: IslandState) -> void:
	var picked: GearState = state.gear_by_id(_picked)
	if picked == null:
		picked = GearRules.worn(state, dragon.id, _slot)
	if picked == null:
		_window.draw_portrait(side, dragon)
		side.add_child(UiKit.label(I18n.t("ui.gear.pick"), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
	else:
		_detail(side, dragon, state, picked)
	var slots: HBoxContainer = UiKit.row(10)
	for slot: String in GearRules.SLOTS:
		slots.add_child(_slot_cell(dragon, state, slot))
	main.add_child(slots)
	var sets: HBoxContainer = UiKit.row(10)
	for i: int in mini(GearRules.presets(), dragon.gear_presets.size()):
		var button: Button = UiKit.tab(I18n.t("ui.gear.preset", {"n": str(i + 1)}), i == dragon.active_preset, _apply_preset.bind(dragon.id, i), 0)
		button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		button.disabled = dragon.evolving
		sets.add_child(button)
	main.add_child(sets)
	main.add_child(UiKit.label(I18n.t("ui.gear.list_title", {"slot": I18n.t("ui.gear.slot." + _slot)}), "HeadingLabel"))
	var items: Array[GearState] = GearRules.items_for(state, dragon.id, _slot)
	if items.is_empty():
		var go: Button = null
		if state.account.hq_level >= TodoRules.PVE_HQ:
			go = UiKit.button(I18n.t("ui.gear.go_pve"), Router.open.bind("pve"))
		main.add_child(UiKit.empty(Glyph.of_slot(_slot, 96), I18n.t("ui.gear.empty") if state.gear.is_empty() else I18n.t("ui.gear.empty_list"), go))
		return
	var list: VBoxContainer = UiKit.column(8)
	for item: GearState in items:
		list.add_child(_card(dragon, state, item, item == picked))
	main.add_child(_window.keep_scroll("gear_" + _slot, list))


static func stat_text(def: Catalog.Gear, enhance: int) -> String:
	var names: Dictionary[String, String] = {"speed": "ui.stat.spd", "build_pct": "ui.gear.stat.build_pct", "production_pct": "ui.gear.stat.production_pct"}
	return "%s +%s%s" % [I18n.t(names.get(def.stat, "ui.stat." + def.stat) as String), I18n.decimal(GearRules.value(def, enhance)), "%" if def.percent else ""]


func _slot_cell(dragon: DragonState, state: IslandState, slot: String) -> Control:
	var content: VBoxContainer = UiKit.column(2)
	var level: int = GearRules.slot_level(GearRules.SLOTS.find(slot))
	var worn: GearState = GearRules.worn(state, dragon.id, slot)
	content.add_child(UiKit.label(I18n.t("ui.gear.slot." + slot), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var caption: String = I18n.t("ui.gear.empty_slot")
	if dragon.level < level:
		content.add_child(Glyph.new("lock", Palette.PLANK, 44))
		caption = I18n.t("ui.gear.slot_locked", {"n": str(level)})
	elif worn != null:
		var def: Catalog.Gear = Catalog.p1().gear(worn.def_id)
		content.add_child(UiKit.gear(def, 44))
		caption = "+%d" % worn.enhance
	else:
		content.add_child(Glyph.new("plus", Palette.WOOD, 44))
	content.add_child(UiKit.label(caption, "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var node: Button = UiKit.cell(content, _pick_slot.bind(slot), slot == _slot, 8)
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return node


func _card(dragon: DragonState, state: IslandState, item: GearState, chosen: bool) -> Control:
	var def: Catalog.Gear = Catalog.p1().gear(item.def_id)
	var line: HBoxContainer = UiKit.row(10)
	line.add_child(UiKit.gear(def, 44))
	var title: Label = UiKit.trimmed(UiKit.label("%s +%d" % [I18n.name_of(def.name), item.enhance], "NumberLabel"), 120)
	title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	line.add_child(title)
	var note: String = stat_text(def, item.enhance)
	if item.dragon_id == dragon.id:
		note = I18n.t("ui.gear.worn_here")
	elif not item.dragon_id.is_empty():
		note = Lineage.name_of(state, item.dragon_id)
	line.add_child(UiKit.label(note, "SoftLabel"))
	var node: Button = UiKit.cell(line, _pick.bind(item.id), chosen, 10)
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return node


func _detail(side: VBoxContainer, dragon: DragonState, state: IslandState, item: GearState) -> void:
	var def: Catalog.Gear = Catalog.p1().gear(item.def_id)
	var info: VBoxContainer = UiKit.column(8)
	info.add_child(UiKit.gear(def, 64))
	info.add_child(UiKit.label("%s +%d" % [I18n.name_of(def.name), item.enhance], "HeadingLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var rarity: Label = UiKit.rarity(def.rarity)
	rarity.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	info.add_child(rarity)
	var worn: GearState = GearRules.worn(state, dragon.id, def.slot)
	info.add_child(UiKit.label(stat_text(def, item.enhance), "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER))
	if I18n.has_key("ui.gear.about." + def.stat):
		info.add_child(UiKit.centred(I18n.t("ui.gear.about." + def.stat), "SoftLabel"))
	var gain: float = GearRules.gain(state, dragon.id, item)
	if gain != 0.0 and worn != null:
		var key: String = "ui.gear.stronger" if gain > 0.0 else "ui.gear.weaker"
		info.add_child(UiKit.label(I18n.t(key, {"n": I18n.decimal(absf(gain)) + ("%" if def.percent else "")}), "NumberLabel" if gain > 0.0 else "ErrorLabel", HORIZONTAL_ALIGNMENT_CENTER))
	if worn != null and worn != item:
		var other: Catalog.Gear = Catalog.p1().gear(worn.def_id)
		info.add_child(UiKit.label("%s: %s" % [I18n.t("ui.gear.worn_here"), stat_text(other, worn.enhance)], "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
	elif not item.dragon_id.is_empty() and item.dragon_id != dragon.id:
		info.add_child(UiKit.label(I18n.t("ui.gear.worn_by", {"name": Lineage.name_of(state, item.dragon_id)}), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
	side.add_child(_window.keep_scroll("gear_detail", info))
	var here: bool = item.dragon_id == dragon.id
	var block: String = "" if here else GearRules.equip_block(dragon, def)
	if not block.is_empty():
		side.add_child(UiKit.paragraph(block, "ErrorLabel"))
	var wear: Button
	if here:
		wear = UiKit.button(I18n.t("ui.gear.unequip"), Session.send.bind(GearRules.UNEQUIP, "", GearRules.unequip_payload(dragon, def.slot)))
		wear.disabled = dragon.evolving
	else:
		wear = UiKit.button(I18n.t("ui.gear.equip"), _equip.bind(dragon.id, item.id), "PrimaryButton")
		wear.disabled = not block.is_empty()
	side.add_child(wear)
	if item.enhance >= GearRules.max_enhance():
		side.add_child(UiKit.label(I18n.t("ui.gear.enh_max"), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
	else:
		side.add_child(UiKit.button(I18n.t("ui.gear.enhance"), _window.open_dialog.bind(_draw_enhance.bind(item.id)), "PrimaryButton" if here else ""))


func _draw_enhance(column: VBoxContainer, gear_id: String) -> void:
	var state: IslandState = Session.state
	var item: GearState = state.gear_by_id(gear_id)
	if item == null or item.enhance >= GearRules.max_enhance():
		_window.close_dialog.call_deferred()
		return
	var def: Catalog.Gear = Catalog.p1().gear(item.def_id)
	var target: int = item.enhance + 1
	column.add_child(UiKit.label(I18n.t("ui.gear.enh_title", {"name": I18n.name_of(def.name), "a": str(item.enhance), "b": str(target)}), "HeadingLabel", HORIZONTAL_ALIGNMENT_CENTER))
	column.add_child(UiKit.fact(I18n.t("ui.gear.enh_now"), stat_text(def, item.enhance)))
	column.add_child(UiKit.fact(I18n.t("ui.gear.enh_next"), stat_text(def, target)))
	var gold: Dictionary[String, int] = {"gold": GearRules.gold_cost(target)}
	var cost: HBoxContainer = UiKit.row(14)
	cost.alignment = BoxContainer.ALIGNMENT_CENTER
	cost.add_child(UiKit.amounts(gold, state))
	var stones: int = GearRules.stone_cost(target)
	var have: int = state.item_count(GearRules.stone_id())
	cost.add_child(UiKit.item(Catalog.p1().item(GearRules.stone_id()), 32))
	cost.add_child(UiKit.label(I18n.number(stones), "NumberLabel" if have >= stones else "ErrorLabel"))
	column.add_child(cost)
	var chance: int = GearRules.chance(target, item.fails)
	column.add_child(UiKit.label(I18n.t("ui.gear.enh_chance", {"p": str(chance)}), "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	if chance < 100:
		column.add_child(UiKit.paragraph(I18n.t("ui.gear.enh_note"), "SoftLabel"))
	if item.fails > 0 and chance < 100:
		column.add_child(UiKit.paragraph(I18n.t("ui.gear.enh_pity", {"k": str(item.fails), "m": str(GearRules.pity(target) - item.fails)}), "SoftLabel"))
	# Hộp thoại ở lại sau mỗi lần để thử tiếp; kết quả hiện ở dòng báo.
	var send: Callable = func() -> bool:
		Session.send(GearRules.ENHANCE, item.id, GearRules.enhance_payload(item))
		return false
	column.add_child(_window.dialog_actions(I18n.t("ui.gear.enhance"), send, have < stones or state.balance("gold") < gold["gold"]))


func _equip(dragon_id: String, gear_id: String) -> void:
	var state: IslandState = Session.state
	var item: GearState = state.gear_by_id(gear_id)
	var dragon: DragonState = state.dragon(dragon_id)
	var send: Callable = Session.send.bind(GearRules.EQUIP, "", GearRules.equip_payload(dragon, item, Catalog.p1().gear(item.def_id)))
	if item.dragon_id.is_empty():
		send.call()
		return
	var from: String = Lineage.name_of(state, item.dragon_id)
	_window.confirm(I18n.t("ui.gear.move_title"), func(column: VBoxContainer) -> void:
		column.add_child(UiKit.paragraph(I18n.t("ui.gear.move_confirm", {"from": from, "to": dragon.display_name(I18n.locale)}), "NumberLabel")),
		I18n.t("ui.gear.equip"), send)


func _apply_preset(dragon_id: String, index: int) -> void:
	var dragon: DragonState = Session.state.dragon(dragon_id)
	Session.send(GearRules.PRESET, "", GearRules.preset_payload(Session.state, dragon, index))


func _pick(id: String) -> void:
	_picked = id
	_window.render()


func _pick_slot(slot: String) -> void:
	_slot = slot
	_picked = ""
	_window.render()
