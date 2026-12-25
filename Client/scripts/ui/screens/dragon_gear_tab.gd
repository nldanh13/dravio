class_name DragonGearTab
extends RefCounted
## Tab Trang bị của hồ sơ rồng: ba ô, ba bộ đã lưu, các món hợp ô đang chọn và cường hóa.

var _window: DragonScreen
var _slot: String = GearRules.SLOTS[0]
var _picked: String = ""
## Hai món dùng thêm và món đầu ra đang chọn trong hộp nâng độ hiếm.
var _used: Array[String] = []
var _output: String = ""
## Món trong hộp cường hóa như lần vẽ trước, để biết lần thử vừa rồi được hay trượt.
var _tried: String = ""
var _tried_level: int = 0
var _tried_fails: int = 0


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
		var button: Button = WriteLock.guard(UiKit.tab(I18n.t("ui.gear.preset", {"n": str(i + 1)}), i == dragon.active_preset, _apply_preset.bind(dragon.id, i), 0))
		button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		button.disabled = GearRules.is_fixed(dragon)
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
	content.add_child(UiKit.centred(caption, "NumberLabel"))
	var node: Button = UiKit.cell(content, _pick_slot.bind(slot), slot == _slot, 8)
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return node


func _card(dragon: DragonState, state: IslandState, item: GearState, chosen: bool) -> Control:
	var def: Catalog.Gear = Catalog.p1().gear(item.def_id)
	var line: HBoxContainer = UiKit.row(10)
	line.add_child(UiKit.gear(def, 44))
	var title: Label = UiKit.trimmed(UiKit.label("%s +%d" % [I18n.name_of(def.name), item.enhance], "NumberLabel"), 120)
	title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	if ForgeRules.make_of(state, item.id) != null:
		# Hai món cùng tên khác nhau ở chỉ số phụ nên phải nói ngay trên thẻ.
		line.add_child(UiKit.caption(title.text, UiKit.paragraph(_lines(state, item), "SoftLabel", 120)))
		title.free()
	else:
		line.add_child(title)
	var note: String = stat_text(def, item.enhance)
	if item.dragon_id == dragon.id:
		note = I18n.t("ui.gear.worn_here")
	elif not item.dragon_id.is_empty():
		note = Lineage.name_of(state, item.dragon_id)
	if ForgeRules.make_of(state, item.id) == null or not item.dragon_id.is_empty():
		var info: Label = UiKit.label(note, "SoftLabel")
		# Tên rồng do người chơi đặt có thể rất dài.
		line.add_child(info if item.dragon_id.is_empty() or item.dragon_id == dragon.id else UiKit.trimmed(info, 110))
	var node: Button = UiKit.cell(line, _pick.bind(item.id), chosen, 10)
	node.accessibility_name = "%s +%d, %s" % [I18n.name_of(def.name), item.enhance, note]
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return node


func _detail(side: VBoxContainer, dragon: DragonState, state: IslandState, item: GearState) -> void:
	var def: Catalog.Gear = Catalog.p1().gear(item.def_id)
	var info: VBoxContainer = UiKit.column(8)
	if ForgeRules.make_of(state, item.id) != null:
		# Chỉ số phụ và ô ngọc cần chỗ nên hình nằm cạnh tên.
		var head: HBoxContainer = UiKit.row(10)
		head.add_child(UiKit.gear(def, 64))
		head.add_child(UiKit.caption("%s +%d" % [I18n.name_of(def.name), item.enhance], UiKit.rarity(def.rarity)))
		info.add_child(head)
	else:
		info.add_child(UiKit.gear(def, 64))
		info.add_child(UiKit.label("%s +%d" % [I18n.name_of(def.name), item.enhance], "HeadingLabel", HORIZONTAL_ALIGNMENT_CENTER))
		var rarity: Label = UiKit.rarity(def.rarity)
		rarity.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		info.add_child(rarity)
	var worn: GearState = GearRules.worn(state, dragon.id, def.slot)
	info.add_child(UiKit.label(stat_text(def, item.enhance), "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER))
	if I18n.has_key("ui.gear.about." + def.stat):
		info.add_child(UiKit.centred(I18n.t("ui.gear.about." + def.stat), "SoftLabel"))
	_draw_make(info, dragon, state, item)
	var gain: float = GearRules.gain(state, dragon.id, item)
	var after: int = StatRules.after(state, dragon, item)
	if item != worn and after >= 0:
		var before: int = StatRules.total(dragon.stats, def.stat)
		var sign: String = " ▲" if after > before else " ▼" if after < before else ""
		info.add_child(UiKit.label("%s %s → %s%s%s" % [I18n.t("ui.stat." + def.stat), I18n.number(before), "" if StatRules.is_exact(dragon, def.stat) else "≈ ", I18n.number(after), sign],
			"ErrorLabel" if after < before else "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER))
	elif gain != 0.0 and worn != null:
		var key: String = "ui.gear.stronger" if gain > 0.0 else "ui.gear.weaker"
		info.add_child(UiKit.label(I18n.t(key, {"n": I18n.decimal(absf(gain)) + ("%" if def.percent else "")}), "NumberLabel" if gain > 0.0 else "ErrorLabel", HORIZONTAL_ALIGNMENT_CENTER))
	if worn != null and worn != item:
		var other: Catalog.Gear = Catalog.p1().gear(worn.def_id)
		info.add_child(UiKit.label("%s: %s" % [I18n.t("ui.gear.worn_here"), stat_text(other, worn.enhance)], "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
	elif not item.dragon_id.is_empty() and item.dragon_id != dragon.id:
		info.add_child(UiKit.centred(I18n.t("ui.gear.worn_by", {"name": Lineage.name_of(state, item.dragon_id)}), "SoftLabel"))
	side.add_child(_window.keep_scroll("gear_detail", info))
	var here: bool = item.dragon_id == dragon.id
	# Món đang ở trên người con rồng bận thì không tháo, cường hóa hay khảm được.
	var fixed: bool = GearRules.is_fixed(state.dragon(item.dragon_id))
	var block: String = "" if here else GearRules.equip_block(dragon, def)
	if block.is_empty() and fixed:
		block = I18n.error_text("DRAGON_BUSY")
	if not block.is_empty():
		side.add_child(UiKit.paragraph(block, "ErrorLabel"))
	var wear: Button
	if here:
		wear = UiKit.button(I18n.t("ui.gear.unequip"), Session.send.bind(GearRules.UNEQUIP, "", GearRules.unequip_payload(dragon, def.slot)))
		wear.disabled = fixed
	else:
		wear = UiKit.button(I18n.t("ui.gear.equip"), _equip.bind(dragon.id, item.id), "PrimaryButton")
		wear.disabled = not block.is_empty()
	side.add_child(wear)
	var merge: Button = null
	if state.forge_enabled and not def.upgrades.is_empty():
		merge = UiKit.button(I18n.t("ui.forge.merge.open"), _open_merge.bind(item.id))
		merge.disabled = fixed
	if item.enhance >= GearRules.max_enhance():
		side.add_child(UiKit.label(I18n.t("ui.gear.enh_max"), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
		if merge != null:
			side.add_child(merge)
	elif merge != null:
		var pair: HBoxContainer = UiKit.row(10)
		for button: Button in [UiKit.button(I18n.t("ui.gear.enhance"), _open_enhance.bind(item.id), "PrimaryButton" if here else ""), merge]:
			button.disabled = fixed
			pair.add_child(UiKit.flexible(button, 100))
		side.add_child(pair)
	else:
		var enhance: Button = UiKit.button(I18n.t("ui.gear.enhance"), _open_enhance.bind(item.id), "PrimaryButton" if here else "")
		enhance.disabled = fixed
		side.add_child(enhance)


## Chỉ số phụ và các ô ngọc của món bậc cao.
func _draw_make(info: VBoxContainer, dragon: DragonState, state: IslandState, item: GearState) -> void:
	var make: ForgeRules.Make = ForgeRules.make_of(state, item.id)
	if make == null:
		return
	for stat: String in make.lines:
		info.add_child(UiKit.centred(ForgeRules.line_text(stat, make.lines[stat]), "SoftLabel"))
	if make.gems.is_empty():
		return
	var line: HBoxContainer = UiKit.row(10)
	line.alignment = BoxContainer.ALIGNMENT_CENTER
	for i: int in make.gems.size():
		var gem: Catalog.Item = Catalog.p1().item(make.gems[i])
		var content: VBoxContainer = UiKit.column(0)
		var closed: bool = i >= ForgeRules.open_sockets(dragon)
		content.add_child(UiKit.item(gem, 40) if gem != null else Glyph.new("lock" if closed else "plus", Palette.PLANK if closed else Palette.WOOD, 40))
		content.add_child(UiKit.label("+%d%%" % gem.percent if gem != null else I18n.t("ui.forge.gem.add"), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
		var node: Button = UiKit.cell(content, _window.open_dialog.bind(_draw_gem.bind(item.id, i, closed)), false, 6)
		node.custom_minimum_size.x = 84
		node.disabled = GearRules.is_fixed(state.dragon(item.dragon_id))
		node.accessibility_name = I18n.name_of(gem.name) if gem != null else I18n.t("ui.forge.gem.add")
		line.add_child(node)
	info.add_child(line)


func _draw_gem(column: VBoxContainer, gear_id: String, at: int, closed: bool) -> void:
	var state: IslandState = Session.state
	var make: ForgeRules.Make = ForgeRules.make_of(state, gear_id)
	if make == null or at >= make.gems.size():
		_window.close_dialog.call_deferred()
		return
	column.add_child(UiKit.label(I18n.t("ui.forge.gem.title"), "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var gem: Catalog.Item = Catalog.p1().item(make.gems[at])
	if gem != null:
		column.add_child(UiKit.item(gem, 72))
		column.add_child(UiKit.centred("%s · %s" % [I18n.name_of(gem.name), ForgeRules.line_text(gem.stat, gem.percent)], "NumberLabel"))
		if closed:
			column.add_child(UiKit.centred(I18n.t("ui.forge.gem.locked"), "ErrorLabel"))
		column.add_child(UiKit.centred(I18n.t("ui.forge.gem.free"), "SoftLabel"))
		column.add_child(_window.dialog_actions(I18n.t("ui.forge.gem.remove", {"gem": I18n.name_of(gem.name)}), Session.send.bind(ForgeRules.UNSOCKET, gear_id, ForgeRules.socket_payload(gear_id, at))))
		return
	var gems: Array[Catalog.Item] = ForgeRules.gems(state)
	if closed:
		column.add_child(UiKit.centred(I18n.t("ui.forge.gem.locked"), "ErrorLabel"))
	elif gems.is_empty():
		column.add_child(UiKit.centred(I18n.t("ui.forge.gem.none"), "SoftLabel"))
	else:
		for item: Catalog.Item in gems:
			var line: HBoxContainer = UiKit.row(12)
			line.add_child(UiKit.item(item, 48))
			line.add_child(UiKit.caption(I18n.name_of(item.name), UiKit.label(ForgeRules.line_text(item.stat, item.percent), "SoftLabel")))
			line.add_child(UiKit.label("×" + I18n.compact(state.item_count(item.id)), "NumberLabel"))
			var pick: Button = UiKit.cell(line, func() -> void:
				if Session.send(ForgeRules.SOCKET, gear_id, ForgeRules.socket_payload(gear_id, at, item.id)):
					_window.close_dialog(), false, 8)
			pick.accessibility_name = I18n.name_of(item.name)
			column.add_child(WriteLock.guard(pick))
		column.add_child(UiKit.centred(I18n.t("ui.forge.gem.free"), "SoftLabel"))
	var cancel: Button = UiKit.button(I18n.t("ui.btn.close"), _window.close_dialog)
	cancel.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	column.add_child(cancel)


# ── Nâng độ hiếm ────────────────────────────────────────────────────────────

func _open_merge(gear_id: String) -> void:
	var item: GearState = Session.state.gear_by_id(gear_id)
	_used.clear()
	for other: GearState in ForgeRules.spare(Session.state, item).slice(0, 2):
		_used.append(other.id)
	_output = Catalog.p1().gear(item.def_id).upgrades[0]
	_window.open_dialog(_draw_merge.bind(gear_id, item.def_id))


func _draw_merge(column: VBoxContainer, gear_id: String, def_id: String) -> void:
	var state: IslandState = Session.state
	var item: GearState = state.gear_by_id(gear_id)
	if item == null or item.def_id != def_id:
		_window.close_dialog.call_deferred()
		return
	var def: Catalog.Gear = Catalog.p1().gear(def_id)
	var next: String = Catalog.p1().gear(def.upgrades[0]).rarity
	column.add_child(UiKit.label(I18n.t("ui.forge.merge.title", {"name": I18n.name_of(def.name), "rarity": I18n.t("rarity." + next)}), "HeadingLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var spare: Array[GearState] = ForgeRules.spare(state, item)
	var reason: String = ""
	if not item.dragon_id.is_empty():
		reason = I18n.t("ui.forge.merge.worn")
	elif spare.size() < 2:
		reason = I18n.t("ui.forge.merge.none")
	if not reason.is_empty():
		column.add_child(UiKit.centred(reason, "ErrorLabel"))
		var close: Button = UiKit.button(I18n.t("ui.btn.close"), _window.close_dialog)
		close.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
		column.add_child(close)
		return
	var choices: VBoxContainer = UiKit.column(10)
	choices.add_child(UiKit.label(I18n.t("ui.forge.merge.output"), "NumberLabel"))
	choices.add_child(_grid(def.upgrades.size(), func(i: int) -> Control:
		var made: Catalog.Gear = Catalog.p1().gear(def.upgrades[i])
		return _choice(made, I18n.name_of(made.name), stat_text(made, 0), made.id == _output, _pick_output.bind(made.id))))
	choices.add_child(UiKit.label(I18n.t("ui.forge.merge.pick", {"n": str(_used.size())}), "NumberLabel"))
	choices.add_child(_grid(spare.size(), func(i: int) -> Control:
		var other: Catalog.Gear = Catalog.p1().gear(spare[i].def_id)
		return _choice(other, "%s +%d" % [I18n.name_of(other.name), spare[i].enhance], _lines(state, spare[i]), _used.has(spare[i].id), _toggle.bind(spare[i].id))))
	var scroll: ScrollContainer = _window.keep_scroll("merge", choices)
	var rows: int = (def.upgrades.size() + 1) / 2 + (spare.size() + 1) / 2
	scroll.custom_minimum_size.y = minf(100.0 + rows * 88.0, _window.size.y * 0.58)
	column.add_child(scroll)
	var best: int = item.enhance
	for id: String in _used:
		var other: GearState = state.gear_by_id(id)
		best = maxi(best, other.enhance if other != null else 0)
	column.add_child(UiKit.centred(I18n.t("ui.forge.merge.note", {"n": str(best)}), "SoftLabel"))
	column.add_child(_window.dialog_actions(I18n.t("ui.forge.merge.open"), Session.send.bind(ForgeRules.UPGRADE, gear_id, ForgeRules.upgrade_payload(gear_id, _used, _output)), _used.size() != 2))


static func _grid(count: int, build: Callable) -> GridContainer:
	var grid: GridContainer = GridContainer.new()
	grid.columns = UiKit.columns(2)
	grid.add_theme_constant_override("h_separation", 8)
	grid.add_theme_constant_override("v_separation", 8)
	for i: int in count:
		grid.add_child(build.call(i) as Control)
	return grid


static func _choice(def: Catalog.Gear, title: String, note: String, chosen: bool, action: Callable) -> Button:
	var line: HBoxContainer = UiKit.row(8)
	line.add_child(UiKit.gear(def, 48))
	line.add_child(UiKit.caption(title, UiKit.trimmed(UiKit.label(note, "SoftLabel"))))
	var node: Button = UiKit.cell(line, action, chosen, 8)
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return node


## Chỉ số phụ gộp một dòng, hoặc chỉ số chính nếu món chưa có dòng phụ.
static func _lines(state: IslandState, item: GearState) -> String:
	var make: ForgeRules.Make = ForgeRules.make_of(state, item.id)
	if make == null:
		return stat_text(Catalog.p1().gear(item.def_id), item.enhance)
	var parts: PackedStringArray = []
	for stat: String in make.lines:
		parts.append(ForgeRules.line_text(stat, make.lines[stat]))
	return ", ".join(parts)


func _pick_output(id: String) -> void:
	_output = id
	_window.render()


func _toggle(id: String) -> void:
	if _used.has(id):
		_used.erase(id)
	else:
		if _used.size() == 2:
			_used.pop_front()
		_used.append(id)
	_window.render()


func _open_enhance(gear_id: String) -> void:
	_tried = ""
	_window.open_dialog(_draw_enhance.bind(gear_id))


func _draw_enhance(column: VBoxContainer, gear_id: String) -> void:
	var state: IslandState = Session.state
	var item: GearState = state.gear_by_id(gear_id)
	if item == null or item.enhance >= GearRules.max_enhance():
		_window.close_dialog.call_deferred()
		return
	var def: Catalog.Gear = Catalog.p1().gear(item.def_id)
	var target: int = item.enhance + 1
	var won: bool = _tried == item.id and item.enhance > _tried_level
	var lost: bool = _tried == item.id and item.fails > _tried_fails
	_tried = item.id
	_tried_level = item.enhance
	_tried_fails = item.fails
	column.add_child(UiKit.label(I18n.t("ui.gear.enh_title", {"name": I18n.name_of(def.name), "a": str(item.enhance), "b": str(target)}), "HeadingLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var now: HBoxContainer = UiKit.fact(I18n.t("ui.gear.enh_now"), stat_text(def, item.enhance))
	column.add_child(now)
	if won or lost:
		var result: Label = UiKit.label(I18n.t("ui.gear.enh_won" if won else "ui.gear.enh_lost", {"n": str(item.enhance)}), "HeadingLabel" if won else "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER)
		column.add_child(result)
		column.move_child(result, 1)
		if won:
			result.add_theme_color_override("font_color", Contrast.ink(Palette.SUCCESS_TEXT))
			Juice.bump(result)
			Juice.bump(now.get_child(-1) as Control)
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
	var short: bool = have < stones or state.balance("gold") < gold["gold"]
	if not short:
		column.add_child(UiKit.centred(I18n.t("ui.gear.enh_after", {"gold": I18n.number(state.balance("gold") - gold["gold"]), "stones": I18n.number(have - stones)}), "SoftLabel"))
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
	if short:
		var line: HBoxContainer = UiKit.row(20)
		line.alignment = BoxContainer.ALIGNMENT_CENTER
		line.add_child(UiKit.button(I18n.t("ui.btn.cancel"), _window.close_dialog))
		line.add_child(ShortageView.button(gold, _window, {GearRules.stone_id(): stones}))
		column.add_child(line)
		return
	column.add_child(_window.dialog_actions(I18n.t("ui.gear.enhance"), send))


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
